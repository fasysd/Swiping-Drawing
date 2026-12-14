using UnityEngine;

namespace Swiping.Core
{
    public class FixedAspectCamera : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private Camera _targetCamera;
        [SerializeField] private Camera _letterboxClearCamera;

        [Header("Target Aspect Ratio")]
        [SerializeField] private float _targetAspectWidth = 1920f;
        [SerializeField] private float _targetAspectHeight = 1080f;

        private int _lastScreenWidth = -1;
        private int _lastScreenHeight = -1;

        private void Awake()
        {
            // Bước 1: Kiểm tra tham chiếu Camera chính và Camera xóa viền đen từ Inspector
            if (_targetCamera == null)
            {
                Debug.LogError($"[{nameof(FixedAspectCamera)}] Thiếu tham chiếu _targetCamera trên {gameObject.name}. Hãy gán trong Inspector.", this);
                enabled = false;
                return;
            }

            if (_letterboxClearCamera == null)
            {
                Debug.LogWarning($"[{nameof(FixedAspectCamera)}] Chưa gán _letterboxClearCamera trên {gameObject.name}; phần viền ngoài khung 16:9 có thể không được xóa đen mỗi khung hình.", this);
            }

            // Bước 2: Áp dụng khung tỉ lệ cố định ngay lúc khởi tạo
            ApplyAspect();
        }

        private void Update()
        {
            // Bước 1: Chỉ tính lại Viewport Rect khi kích thước màn hình/cửa sổ thay đổi
            if (Screen.width != _lastScreenWidth || Screen.height != _lastScreenHeight)
            {
                ApplyAspect();
            }
        }

        private void ApplyAspect()
        {
            _lastScreenWidth = Screen.width;
            _lastScreenHeight = Screen.height;

            if (_targetAspectWidth <= 0f || _targetAspectHeight <= 0f || Screen.height <= 0)
            {
                return;
            }

            // Bước 1: Tính tỉ lệ giữa khung hình hiện tại và tỉ lệ chuẩn 1920/1080
            float targetAspect = _targetAspectWidth / _targetAspectHeight;
            float windowAspect = (float)Screen.width / Screen.height;
            float scaleHeight = windowAspect / targetAspect;

            // Bước 2: Thu hẹp chiều cao (Letterbox trên/dưới) hoặc chiều rộng (Pillarbox trái/phải) để giữ đúng tỉ lệ 16:9
            Rect rect;
            if (scaleHeight < 1f)
            {
                rect = new Rect(0f, (1f - scaleHeight) * 0.5f, 1f, scaleHeight);
            }
            else
            {
                float scaleWidth = 1f / scaleHeight;
                rect = new Rect((1f - scaleWidth) * 0.5f, 0f, scaleWidth, 1f);
            }

            _targetCamera.rect = rect;
        }
    }
}
