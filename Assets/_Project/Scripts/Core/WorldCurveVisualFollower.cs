using UnityEngine;
using UnityEngine.Rendering;

namespace Swiping.Core
{
    public class WorldCurveVisualFollower : MonoBehaviour
    {
        private Vector3 _baseLocalPosition;
        private Quaternion _baseLocalRotation;
        private bool _hasCachedBase;

        private void Awake()
        {
            // Bước 1: Lưu vị trí và góc xoay cục bộ ban đầu của WorldCanvas so với đối tượng cha
            CacheBaseTransform();
        }

        private void OnEnable()
        {
            // Bước 1: Đăng ký đồng bộ vị trí ngay trước khi Camera Game render để không bị trễ 1 frame
            CacheBaseTransform();
            RenderPipelineManager.beginCameraRendering += HandleBeginCameraRendering;
        }

        private void OnDisable()
        {
            // Bước 1: Hủy đăng ký và khôi phục vị trí cục bộ gốc khi tắt component
            RenderPipelineManager.beginCameraRendering -= HandleBeginCameraRendering;
            if (_hasCachedBase && transform.parent != null)
            {
                transform.localPosition = _baseLocalPosition;
                transform.localRotation = _baseLocalRotation;
            }
        }

        private void LateUpdate()
        {
            // Bước 1: Cập nhật vị trí hiển thị theo đường cong hiện tại của WorldCurveController
            UpdateCurvedTransform();
        }

        private void HandleBeginCameraRendering(ScriptableRenderContext context, Camera renderingCamera)
        {
            // Bước 1: Chỉ cập nhật cho Game Camera (tránh bị lệch khi render Scene View không bật cong)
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

        private void UpdateCurvedTransform()
        {
            if (!_hasCachedBase || transform.parent == null)
            {
                return;
            }

            // Bước 1: Nếu hiệu ứng cong đang tắt thì giữ nguyên vị trí cục bộ gốc
            if (!WorldCurveController.IsActiveCurve || WorldCurveController.ActiveRadius <= 0.01f)
            {
                transform.localPosition = _baseLocalPosition;
                transform.localRotation = _baseLocalRotation;
                return;
            }

            // Bước 2: Tính tọa độ World Space phẳng của điểm neo thanh máu trên đầu quái
            Vector3 flatWorldPos = transform.parent.TransformPoint(_baseLocalPosition);
            float radius = WorldCurveController.ActiveRadius;
            float originZ = WorldCurveController.ActiveOriginZ;
            float dz = flatWorldPos.z - originZ;

            // Bước 3: Phần phía sau đỉnh cong (dz <= 0) giữ phẳng hoàn toàn theo đúng WorldCurve.hlsl
            if (dz <= 0f)
            {
                transform.localPosition = _baseLocalPosition;
                transform.localRotation = _baseLocalRotation;
                return;
            }

            // Bước 4: Áp dụng đúng công thức uốn hình trụ cho phần phía trước (dz > 0)
            float angleRad = Mathf.Clamp(dz / radius, 0f, 1.55f);
            float r = radius + flatWorldPos.y;
            float sinA = Mathf.Sin(angleRad);
            float cosA = Mathf.Cos(angleRad);

            transform.position = new Vector3(
                flatWorldPos.x,
                r * cosA - radius,
                originZ + r * sinA);
        }
    }
}
