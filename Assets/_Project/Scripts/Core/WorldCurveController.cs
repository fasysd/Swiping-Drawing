using System;
using Swiping.WorldCurve;
using UnityEngine;
using UnityEngine.Rendering;

namespace Swiping.Core
{
    [ExecuteAlways]
    public class WorldCurveController : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private Camera _targetCamera;

        [Header("Curve Profile (Package Preset)")]
        [Tooltip("Bật để dùng WorldCurveProfileSO dùng chung; tắt để chỉnh trực tiếp thông số 2 trục bên dưới.")]
        [SerializeField] private bool _useProfile = true;
        [SerializeField] private WorldCurveProfileSO _profile;

        [Header("Inline Axis Settings (Used when Use Profile is OFF)")]
        [SerializeField] private WorldCurveAxisSettings _inlineForwardAxis = WorldCurveAxisSettings.CreateOneSidedPositive(60f, 5f, 88.8f);
        [SerializeField] private WorldCurveAxisSettings _inlineLateralAxis = WorldCurveAxisSettings.CreateDisabled();

        [Header("Camera Alignment & Focus")]
        [SerializeField] private bool _curveEnabled = true;
        [Tooltip("CameraAligned: trục ngang/dọc tự xoay theo hướng nhìn Camera. CustomYaw: khóa theo góc độ la bàn cố định.")]
        [SerializeField] private WorldCurveAxisAlignment _axisAlignment = WorldCurveAxisAlignment.CameraAligned;
        [SerializeField] private float _customYawDegrees = 0f;

        [Space(4)]
        [SerializeField] private WorldCurveFocusMode _focusMode = WorldCurveFocusMode.CameraRayGroundIntersection;
        [Tooltip("Dùng khi Focus Mode = CameraOffset (x = lệch ngang Right, y = lệch tiến Forward so với Camera).")]
        [SerializeField] private Vector2 _manualCameraOffset = new Vector2(0f, 15f);
        [Tooltip("Dùng khi Focus Mode = WorldPoint (tâm cong cố định trên mặt phẳng XZ).")]
        [SerializeField] private Vector2 _fixedWorldOriginXZ = Vector2.zero;
        [Tooltip("Tinh chỉnh vị trí tâm cong theo hệ trục cục bộ (x = sang phải, y = tiến lên trước).")]
        [SerializeField] private Vector2 _originFocusBias = Vector2.zero;

        [Header("Editor & Debug")]
        [SerializeField] private bool _applyInSceneView = false;
        [SerializeField] private bool _drawGizmos = true;

        private static readonly int WorldCurveEnabledId = Shader.PropertyToID("_WorldCurveEnabled");
        private static readonly int WorldCurveBasis0Id = Shader.PropertyToID("_WorldCurveBasis0");
        private static readonly int WorldCurveBasis1Id = Shader.PropertyToID("_WorldCurveBasis1");
        private static readonly int WorldCurveForwardParamsId = Shader.PropertyToID("_WorldCurveForwardParams");
        private static readonly int WorldCurveLateralParamsId = Shader.PropertyToID("_WorldCurveLateralParams");

        public static WorldCurveState CurrentState { get; private set; } = WorldCurveState.Disabled;
        public static bool IsActiveCurve => CurrentState.HasAnyActiveAxis;
        public static event Action<WorldCurveState> OnCurveStateChanged;

        public WorldCurveProfileSO ActiveProfile => _profile;
        public bool IsCurveEnabled => _curveEnabled;

        private void Awake()
        {
            // Bước 1: Kiểm tra tham chiếu Camera bắt buộc từ Inspector
            if (_targetCamera == null)
            {
                Debug.LogError($"[{nameof(WorldCurveController)}] Thiếu _targetCamera trên {gameObject.name}. Hãy gán Camera trong Inspector.", this);
                enabled = false;
                return;
            }

            // Bước 2: Kiểm tra Profile khi chạy game với chế độ dùng ProfileSO
            if (Application.isPlaying && _useProfile && _profile == null)
            {
                Debug.LogError($"[{nameof(WorldCurveController)}] Đang bật Use Profile nhưng chưa gán _profile (WorldCurveProfileSO) trên {gameObject.name}. Hãy gán asset hoặc tắt Use Profile trong Inspector.", this);
                CurrentState = WorldCurveState.Disabled;
                PushShaderState(CurrentState, false);
                enabled = false;
            }
        }

        private void OnEnable()
        {
            // Bước 1: Đăng ký callback render URP để bật/tắt đường cong tách biệt giữa Game Camera và Scene View
            RenderPipelineManager.beginCameraRendering += HandleBeginCameraRendering;
            RenderPipelineManager.endCameraRendering += HandleEndCameraRendering;
            SyncActiveCurveState();
        }

        private void OnDisable()
        {
            // Bước 1: Hủy đăng ký render callback và khôi phục thế giới phẳng khi tắt component
            RenderPipelineManager.beginCameraRendering -= HandleBeginCameraRendering;
            RenderPipelineManager.endCameraRendering -= HandleEndCameraRendering;
            CurrentState = WorldCurveState.Disabled;
            PushShaderState(CurrentState, false);
            OnCurveStateChanged?.Invoke(CurrentState);
        }

        private void OnValidate()
        {
            // Bước 1: Chuẩn hóa thông số nội bộ và cập nhật ngay khi chỉnh sửa trong Inspector
            _inlineForwardAxis.Sanitize();
            _inlineLateralAxis.Sanitize();
            SyncActiveCurveState();
        }

        private void LateUpdate()
        {
            // Bước 1: Đồng bộ tâm cong và trục tọa độ Camera mới nhất sau khi Cinemachine di chuyển Camera
            SyncActiveCurveState();
        }

        public void SetProfile(WorldCurveProfileSO profile)
        {
            // Bước 1: Gán profile mới lúc runtime (ví dụ đổi phong cách cong theo Biome) và đồng bộ ngay
            _profile = profile;
            _useProfile = true;
            SyncActiveCurveState();
        }

        public void SetCurveEnabled(bool isEnabled)
        {
            // Bước 1: Bật/tắt toàn bộ hiệu ứng cong lúc runtime
            _curveEnabled = isEnabled;
            SyncActiveCurveState();
        }

        public void SetInlineAxes(WorldCurveAxisSettings forwardAxis, WorldCurveAxisSettings lateralAxis)
        {
            // Bước 1: Chuyển sang dùng cấu hình trục trực tiếp và đồng bộ ngay
            _useProfile = false;
            _inlineForwardAxis = forwardAxis;
            _inlineLateralAxis = lateralAxis;
            _inlineForwardAxis.Sanitize();
            _inlineLateralAxis.Sanitize();
            SyncActiveCurveState();
        }

        public void SetFocusMode(WorldCurveFocusMode focusMode)
        {
            // Bước 1: Thay đổi cách xác định tâm uốn cong lúc runtime
            _focusMode = focusMode;
            SyncActiveCurveState();
        }

        public void SetAxisAlignment(WorldCurveAxisAlignment alignment, float customYawDegrees = 0f)
        {
            // Bước 1: Thay đổi chế độ bám hướng xoay Camera hoặc hướng Yaw cố định
            _axisAlignment = alignment;
            _customYawDegrees = customYawDegrees;
            SyncActiveCurveState();
        }

        private void SyncActiveCurveState()
        {
            if (_targetCamera == null || !_curveEnabled)
            {
                CurrentState = WorldCurveState.Disabled;
                PushShaderState(CurrentState, false);
                OnCurveStateChanged?.Invoke(CurrentState);
                return;
            }

            // Bước 1: Lấy cấu hình 2 trục từ ProfileSO hoặc Inline tùy theo lựa chọn trong Inspector
            if (_useProfile && _profile == null)
            {
                CurrentState = WorldCurveState.Disabled;
                PushShaderState(CurrentState, false);
                OnCurveStateChanged?.Invoke(CurrentState);
                return;
            }

            WorldCurveAxisSettings forwardAxis = _useProfile ? _profile.ForwardAxis : _inlineForwardAxis;
            WorldCurveAxisSettings lateralAxis = _useProfile ? _profile.LateralAxis : _inlineLateralAxis;

            if (!forwardAxis.IsActive && !lateralAxis.IsActive)
            {
                CurrentState = WorldCurveState.Disabled;
                PushShaderState(CurrentState, false);
                OnCurveStateChanged?.Invoke(CurrentState);
                return;
            }

            // Bước 2: Tính hệ trục ngang/dọc theo hướng Camera (hoặc góc Yaw tùy chọn)
            ComputeActiveBasis(out Vector2 forwardXZ, out Vector2 rightXZ);

            // Bước 3: Tính tọa độ tâm uốn cong OriginXZ trên mặt phẳng y = 0
            Vector2 originXZ = ComputeFocusOriginXZ(forwardXZ, rightXZ);

            // Bước 4: Cập nhật trạng thái toàn cục và đẩy uniform sang GPU
            CurrentState = new WorldCurveState(true, originXZ, forwardXZ, forwardAxis, lateralAxis);
            PushShaderState(CurrentState, CurrentState.HasAnyActiveAxis);
            OnCurveStateChanged?.Invoke(CurrentState);
        }

        private void ComputeActiveBasis(out Vector2 forwardXZ, out Vector2 rightXZ)
        {
            if (_axisAlignment == WorldCurveAxisAlignment.CustomYaw)
            {
                float yawRad = _customYawDegrees * Mathf.Deg2Rad;
                forwardXZ = new Vector2(Mathf.Sin(yawRad), Mathf.Cos(yawRad)).normalized;
                rightXZ = new Vector2(forwardXZ.y, -forwardXZ.x);
                return;
            }

            WorldCurveMath.ComputeCameraHorizontalBasis(_targetCamera.transform, out forwardXZ, out rightXZ);
        }

        private Vector2 ComputeFocusOriginXZ(Vector2 forwardXZ, Vector2 rightXZ)
        {
            Transform camTf = _targetCamera.transform;
            Vector3 camPos = camTf.position;
            Vector2 baseOrigin;

            if (_focusMode == WorldCurveFocusMode.WorldPoint)
            {
                baseOrigin = _fixedWorldOriginXZ;
            }
            else if (_focusMode == WorldCurveFocusMode.CameraRayGroundIntersection)
            {
                Vector3 fwd = camTf.forward;
                if (fwd.y < -0.05f && camPos.y > 0.01f)
                {
                    float t = -camPos.y / fwd.y;
                    baseOrigin = new Vector2(camPos.x + fwd.x * t, camPos.z + fwd.z * t);
                }
                else
                {
                    baseOrigin = new Vector2(camPos.x, camPos.z)
                        + forwardXZ * _manualCameraOffset.y
                        + rightXZ * _manualCameraOffset.x;
                }
            }
            else
            {
                baseOrigin = new Vector2(camPos.x, camPos.z)
                    + forwardXZ * _manualCameraOffset.y
                    + rightXZ * _manualCameraOffset.x;
            }

            // Cộng phần tinh chỉnh lệch tâm theo hệ trục cục bộ (Right, Forward)
            return baseOrigin + rightXZ * _originFocusBias.x + forwardXZ * _originFocusBias.y;
        }

        private void HandleBeginCameraRendering(ScriptableRenderContext context, Camera renderingCamera)
        {
            // Bước 1: Áp dụng shader cong cho Target Camera (hoặc Scene View nếu bật _applyInSceneView)
            bool shouldApply = CurrentState.HasAnyActiveAxis &&
                               (renderingCamera == _targetCamera ||
                                (_applyInSceneView && renderingCamera.cameraType == CameraType.SceneView));

            PushShaderState(CurrentState, shouldApply);
        }

        private void HandleEndCameraRendering(ScriptableRenderContext context, Camera renderingCamera)
        {
            // Bước 1: Khôi phục trạng thái active để các phép tính/chọn điểm ngoài lúc render luôn nhất quán
            PushShaderState(CurrentState, CurrentState.HasAnyActiveAxis);
        }

        private static void PushShaderState(in WorldCurveState state, bool shaderEnabled)
        {
            Shader.SetGlobalFloat(WorldCurveEnabledId, shaderEnabled && state.HasAnyActiveAxis ? 1f : 0f);
            Shader.SetGlobalVector(
                WorldCurveBasis0Id,
                new Vector4(state.OriginXZ.x, state.OriginXZ.y, state.ForwardXZ.x, state.ForwardXZ.y));
            Shader.SetGlobalVector(
                WorldCurveBasis1Id,
                new Vector4(state.RightXZ.x, state.RightXZ.y, 0f, 0f));
            Shader.SetGlobalVector(WorldCurveForwardParamsId, state.ForwardAxis.ToShaderVector());
            Shader.SetGlobalVector(WorldCurveLateralParamsId, state.LateralAxis.ToShaderVector());
        }

        private void OnDrawGizmosSelected()
        {
            if (!_drawGizmos || !CurrentState.HasAnyActiveAxis)
            {
                return;
            }

            WorldCurveState state = CurrentState;
            Vector3 origin = new Vector3(state.OriginXZ.x, 0.05f, state.OriginXZ.y);
            Vector3 fwd3 = new Vector3(state.ForwardXZ.x, 0f, state.ForwardXZ.y);
            Vector3 right3 = new Vector3(state.RightXZ.x, 0f, state.RightXZ.y);

            // Bước 1: Vẽ tâm OriginXZ và cặp trục định hướng theo Camera
            Gizmos.color = Color.cyan;
            Gizmos.DrawSphere(origin, 0.35f);

            Gizmos.color = Color.blue;
            Gizmos.DrawRay(origin, fwd3 * 4f);

            Gizmos.color = Color.red;
            Gizmos.DrawRay(origin, right3 * 4f);

            // Bước 2: Vẽ đường cong mẫu dọc theo trục tiến/lùi (Forward)
            Gizmos.color = new Color(0.2f, 0.85f, 1f, 0.9f);
            DrawCurveGizmoLine(state, true, -35f, 35f, 36);

            // Bước 3: Vẽ đường cong mẫu dọc theo trục trái/phải (Lateral)
            Gizmos.color = new Color(1f, 0.65f, 0.2f, 0.9f);
            DrawCurveGizmoLine(state, false, -35f, 35f, 36);
        }

        private static void DrawCurveGizmoLine(in WorldCurveState state, bool alongForward, float minCoord, float maxCoord, int segments)
        {
            Vector3 prevPoint = Vector3.zero;
            for (int i = 0; i <= segments; i++)
            {
                float t = (float)i / segments;
                float coord = Mathf.Lerp(minCoord, maxCoord, t);
                Vector2 flatXZ = alongForward
                    ? state.OriginXZ + state.ForwardXZ * coord
                    : state.OriginXZ + state.RightXZ * coord;

                Vector3 curvedPoint = WorldCurveMath.ApplyCurve(new Vector3(flatXZ.x, 0.05f, flatXZ.y), in state);
                if (i > 0)
                {
                    Gizmos.DrawLine(prevPoint, curvedPoint);
                }

                prevPoint = curvedPoint;
            }
        }
    }
}
