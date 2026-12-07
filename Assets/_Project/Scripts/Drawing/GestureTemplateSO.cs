using System.Collections.Generic;
using UnityEngine;

namespace Swiping.Drawing
{
    [CreateAssetMenu(fileName = "GestureTemplate", menuName = "Swiping/Drawing/Gesture Template")]
    public class GestureTemplateSO : ScriptableObject
    {
        [Header("Thông tin Mẫu hình")]
        [SerializeField] private string _templateName = "Circle";
        [SerializeField] private bool _requireClosedShape = true;
        [SerializeField] [Range(0.05f, 0.8f)] private float _maxClosedGapRatio = 0.35f;
        [SerializeField] private List<Vector2> _rawPoints = new List<Vector2>();

        private List<Vector2> _cachedNormalizedPoints;

        public string TemplateName => _templateName;
        public bool RequireClosedShape => _requireClosedShape;
        public float MaxClosedGapRatio => _maxClosedGapRatio;
        public IReadOnlyList<Vector2> RawPoints => _rawPoints;

        private void OnValidate()
        {
            // Bước 1: Xóa cache chuẩn hóa khi người dùng chỉnh sửa điểm trong Inspector
            _cachedNormalizedPoints = null;
        }

        public IReadOnlyList<Vector2> GetNormalizedPoints()
        {
            // Bước 1: Trả về bộ điểm chuẩn hóa 64 điểm của thuật toán $1 (tính 1 lần và cache lại)
            if (_cachedNormalizedPoints == null && _rawPoints != null && _rawPoints.Count >= 2)
            {
                _cachedNormalizedPoints = DollarOneRecognizer.Normalize(_rawPoints);
            }

            return _cachedNormalizedPoints;
        }

        public void SetTemplateData(string templateName, bool requireClosedShape, float maxClosedGapRatio, List<Vector2> rawPoints)
        {
            // Bước 1: Gán dữ liệu mẫu từ Editor tool và xóa cache cũ
            _templateName = templateName;
            _requireClosedShape = requireClosedShape;
            _maxClosedGapRatio = maxClosedGapRatio;
            _rawPoints = rawPoints != null ? new List<Vector2>(rawPoints) : new List<Vector2>();
            _cachedNormalizedPoints = null;
        }
    }
}
