using UnityEngine;

namespace Swiping.WorldCurve
{
    [CreateAssetMenu(fileName = "WorldCurveProfile", menuName = "Swiping/World Curve/Curve Profile")]
    public class WorldCurveProfileSO : ScriptableObject
    {
        [Header("Horizontal Screen Axis (Forward / Back Curve)")]
        [Tooltip("Cong theo chiều tiến/lùi của Camera (cuộn quanh trục ngang màn hình để tạo đường chân trời trước mặt hoặc cong đối xứng trước-sau).")]
        [SerializeField] private WorldCurveAxisSettings _forwardAxis = WorldCurveAxisSettings.CreateOneSidedPositive(60f, 5f, 88.8f);

        [Header("Vertical Screen Axis (Left / Right Lateral Curve)")]
        [Tooltip("Cong theo chiều trái/phải của Camera (cuộn quanh trục dọc màn hình để hai mép trái/phải của thế giới cong xuống).")]
        [SerializeField] private WorldCurveAxisSettings _lateralAxis = WorldCurveAxisSettings.CreateDisabled();

        public WorldCurveAxisSettings ForwardAxis => _forwardAxis;
        public WorldCurveAxisSettings LateralAxis => _lateralAxis;

        public void Configure(WorldCurveAxisSettings forwardAxis, WorldCurveAxisSettings lateralAxis)
        {
            // Bước 1: Gán cấu hình mới cho cả hai trục và chuẩn hóa giá trị an toàn
            _forwardAxis = forwardAxis;
            _lateralAxis = lateralAxis;
            Sanitize();
        }

        public void SetForwardAxis(WorldCurveAxisSettings forwardAxis)
        {
            // Bước 1: Cập nhật cấu hình trục cong trước/sau
            _forwardAxis = forwardAxis;
            _forwardAxis.Sanitize();
        }

        public void SetLateralAxis(WorldCurveAxisSettings lateralAxis)
        {
            // Bước 1: Cập nhật cấu hình trục cong trái/phải
            _lateralAxis = lateralAxis;
            _lateralAxis.Sanitize();
        }

        private void OnValidate()
        {
            // Bước 1: Tự động chuẩn hóa thông số ngay khi chỉnh sửa asset trong Inspector
            Sanitize();
        }

        private void Sanitize()
        {
            _forwardAxis.Sanitize();
            _lateralAxis.Sanitize();
        }
    }
}
