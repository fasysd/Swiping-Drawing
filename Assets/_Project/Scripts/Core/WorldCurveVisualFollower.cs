using Swiping.WorldCurve;
using UnityEngine;
using UnityEngine.Rendering;

namespace Swiping.Core
{
    public class WorldCurveVisualFollower : MonoBehaviour
    {
        [Header("Visual Alignment Settings")]
        [Tooltip("Nếu bật, đối tượng sẽ nghiêng góc theo bề mặt cong (hữu ích cho vật thể 3D không dùng shader cong; tắt để giữ thanh máu phẳng hướng về Camera).")]
        [SerializeField] private bool _alignRotationWithSurface = false;

        private Vector3 _baseLocalPosition;
        private Quaternion _baseLocalRotation;
        private bool _hasCachedBase;

        private void Awake()
        {
            // Bước 1: Kiểm tra đối tượng bắt buộc phải là GameObject con (không gắn lên root của prefab/entity)
            if (Application.isPlaying && transform.parent == null)
            {
                Debug.LogError($"[{nameof(WorldCurveVisualFollower)}] {gameObject.name} phải là GameObject con (ví dụ WorldCanvas) để bám theo tọa độ gốc của cha. Hãy gỡ component khỏi root.", this);
                enabled = false;
                return;
            }

            // Bước 2: Lưu vị trí và góc xoay cục bộ ban đầu so với đối tượng cha
            CacheBaseTransform();
        }

        private void OnEnable()
        {
            // Bước 1: Đăng ký đồng bộ vị trí ngay trước khi Game Camera render để không bị trễ 1 frame
            CacheBaseTransform();
            RenderPipelineManager.beginCameraRendering += HandleBeginCameraRendering;
        }

        private void OnDisable()
        {
            // Bước 1: Hủy đăng ký render callback và khôi phục vị trí cục bộ gốc
            RenderPipelineManager.beginCameraRendering -= HandleBeginCameraRendering;
            RestoreBaseTransform();
        }

        private void LateUpdate()
        {
            // Bước 1: Cập nhật vị trí hiển thị theo trạng thái đường cong hiện hành
            UpdateCurvedTransform();
        }

        private void HandleBeginCameraRendering(ScriptableRenderContext context, Camera renderingCamera)
        {
            // Bước 1: Chỉ uốn vị trí khi Game Camera render (giữ nguyên vị trí gốc ở Scene View khi tắt _applyInSceneView)
            if (renderingCamera != null && renderingCamera.cameraType == CameraType.Game)
            {
                UpdateCurvedTransform();
            }
        }

        private void CacheBaseTransform()
        {
            if (_hasCachedBase)
            {
                return;
            }

            _baseLocalPosition = transform.localPosition;
            _baseLocalRotation = transform.localRotation;
            _hasCachedBase = true;
        }

        private void RestoreBaseTransform()
        {
            if (_hasCachedBase && transform.parent != null)
            {
                transform.localPosition = _baseLocalPosition;
                transform.localRotation = _baseLocalRotation;
            }
        }

        private void UpdateCurvedTransform()
        {
            if (!_hasCachedBase || transform.parent == null)
            {
                return;
            }

            WorldCurveState state = WorldCurveController.CurrentState;
            if (!state.HasAnyActiveAxis)
            {
                RestoreBaseTransform();
                return;
            }

            // Bước 1: Tính tọa độ World Space phẳng của điểm neo dựa trên vị trí hiện tại của đối tượng cha
            Vector3 flatWorldPos = transform.parent.TransformPoint(_baseLocalPosition);

            // Bước 2: Áp dụng đúng công thức uốn cong 1 phía / 2 phía / 2 trục dùng chung với Shader
            Vector3 curvedWorldPos = WorldCurveMath.ApplyCurve(
                flatWorldPos,
                in state,
                out float forwardAngleRad,
                out float lateralAngleRad);

            if (Mathf.Abs(forwardAngleRad) <= 1e-5f && Mathf.Abs(lateralAngleRad) <= 1e-5f)
            {
                RestoreBaseTransform();
                return;
            }

            transform.position = curvedWorldPos;

            // Bước 3: Xoay theo pháp tuyến bề mặt cong nếu tùy chọn _alignRotationWithSurface được bật
            if (_alignRotationWithSurface)
            {
                Vector3 curvedUp = WorldCurveMath.RotateNormal(Vector3.up, in state, forwardAngleRad, lateralAngleRad);
                Quaternion surfaceTilt = Quaternion.FromToRotation(Vector3.up, curvedUp);
                transform.rotation = surfaceTilt * (transform.parent.rotation * _baseLocalRotation);
            }
            else
            {
                transform.localRotation = _baseLocalRotation;
            }
        }
    }
}
