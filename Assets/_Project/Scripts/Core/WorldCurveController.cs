using UnityEngine;
using UnityEngine.Rendering;

namespace Swiping.Core
{
    [ExecuteAlways]
    public class WorldCurveController : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private Camera _targetCamera;

        [Header("Cylindrical Curve Settings (Axis // X)")]
        [SerializeField] private bool _curveEnabled = true;
        [SerializeField] [Min(5f)] private float _curveRadius = 45f;
        [SerializeField] private bool _autoComputeFocusFromCamera = true;
        [SerializeField] private float _manualFocusZOffset = 15f;
        [SerializeField] private float _curveStartZBias = 0f;
        [SerializeField] private bool _applyInSceneView = false;

        private static readonly int WorldCurveEnabledId = Shader.PropertyToID("_WorldCurveEnabled");
        private static readonly int WorldCurveOriginZId = Shader.PropertyToID("_WorldCurveOriginZ");
        private static readonly int WorldCurveRadiusId = Shader.PropertyToID("_WorldCurveRadius");

        // Trạng thái đường cong hiện hành của Camera để XZPlanePointerUtility giải giao điểm tia-hình trụ
        public static bool IsActiveCurve { get; private set; }
        public static float ActiveOriginZ { get; private set; }
        public static float ActiveRadius { get; private set; }

        private void Awake()
        {
            // Bước 1: Kiểm tra tham chiếu Camera bắt buộc từ Inspector
            if (_targetCamera == null)
            {
                Debug.LogError($"[{nameof(WorldCurveController)}] Thiếu _targetCamera trên {gameObject.name}. Hãy gán trong Inspector.", this);
                enabled = false;
                return;
            }
        }

        private void OnEnable()
        {
            // Bước 1: Đăng ký callback render URP để áp dụng đường cong theo từng Camera (Game vs Scene View)
            RenderPipelineManager.beginCameraRendering += HandleBeginCameraRendering;
            RenderPipelineManager.endCameraRendering += HandleEndCameraRendering;
            SyncActiveCurveState();
        }

        private void OnDisable()
        {
            // Bước 1: Hủy đăng ký và khôi phục thế giới phẳng khi tắt component
            RenderPipelineManager.beginCameraRendering -= HandleBeginCameraRendering;
            RenderPipelineManager.endCameraRendering -= HandleEndCameraRendering;
            IsActiveCurve = false;
            PushShaderGlobals(false, 0f, _curveRadius);
        }

        private void OnValidate()
        {
            // Bước 1: Đồng bộ ngay khi chỉnh sửa thông số trong Inspector hoặc qua SerializedObject
            SyncActiveCurveState();
        }

        private void LateUpdate()
        {
            // Bước 1: Đồng bộ tâm cuộn Z0 mới nhất sau khi Cinemachine cập nhật vị trí Camera
            SyncActiveCurveState();
        }

        private void SyncActiveCurveState()
        {
            if (_targetCamera == null || !_curveEnabled || _curveRadius <= 0.01f)
            {
                IsActiveCurve = false;
                ActiveOriginZ = 0f;
                ActiveRadius = _curveRadius;
                return;
            }

            IsActiveCurve = true;
            ActiveOriginZ = ComputeFocusZ();
            ActiveRadius = _curveRadius;
            PushShaderGlobals(true, ActiveOriginZ, ActiveRadius);
        }

        private float ComputeFocusZ()
        {
            // Bước 1: Tính tọa độ Z tâm hình trụ dựa trên hướng nhìn của Camera xuống mặt phẳng y = 0
            Transform camTf = _targetCamera.transform;
            if (_autoComputeFocusFromCamera)
            {
                Vector3 fwd = camTf.forward;
                Vector3 pos = camTf.position;
                if (fwd.y < -0.05f && pos.y > 0.01f)
                {
                    float t = -pos.y / fwd.y;
                    return pos.z + fwd.z * t + _curveStartZBias;
                }
            }

            return camTf.position.z + _manualFocusZOffset + _curveStartZBias;
        }

        private void HandleBeginCameraRendering(ScriptableRenderContext context, Camera renderingCamera)
        {
            // Bước 1: Chỉ bật đường cong cho Game Camera (hoặc cả Scene View nếu bật _applyInSceneView)
            bool shouldApply = _curveEnabled && _curveRadius > 0.01f &&
                               (renderingCamera == _targetCamera || (_applyInSceneView && renderingCamera.cameraType == CameraType.SceneView));

            PushShaderGlobals(shouldApply, ActiveOriginZ, _curveRadius);
        }

        private void HandleEndCameraRendering(ScriptableRenderContext context, Camera renderingCamera)
        {
            // Bước 1: Khôi phục trạng thái active để các phép đo/chọn ngoài camera luôn đồng bộ
            PushShaderGlobals(IsActiveCurve, ActiveOriginZ, ActiveRadius);
        }

        private static void PushShaderGlobals(bool enabled, float originZ, float radius)
        {
            Shader.SetGlobalFloat(WorldCurveEnabledId, enabled ? 1f : 0f);
            Shader.SetGlobalFloat(WorldCurveOriginZId, originZ);
            Shader.SetGlobalFloat(WorldCurveRadiusId, Mathf.Max(0.01f, radius));
        }
    }
}
