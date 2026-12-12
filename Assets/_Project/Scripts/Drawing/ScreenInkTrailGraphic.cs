using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Swiping.Drawing
{
    public class ScreenInkTrailGraphic : MaskableGraphic
    {
        [Header("References")]
        [SerializeField] private Canvas _parentCanvas;

        [Header("Trail Visual Settings")]
        [SerializeField] private float _lineThickness = 10f;

        private readonly List<Vector2> _localPoints = new List<Vector2>();

        protected override void Awake()
        {
            base.Awake();

            // Bước 1: Kiểm tra tham chiếu Canvas cha bắt buộc từ Inspector khi chạy Play Mode
            if (Application.isPlaying && _parentCanvas == null)
            {
                Debug.LogError($"[{nameof(ScreenInkTrailGraphic)}] Thiếu _parentCanvas trên {gameObject.name}. Hãy gán Canvas chứa đối tượng này trong Inspector.", this);
                enabled = false;
                return;
            }

            if (Application.isPlaying && raycastTarget)
            {
                Debug.LogWarning($"[{nameof(ScreenInkTrailGraphic)}] Nên tắt Raycast Target trên {gameObject.name} để không chặn thao tác chuột lên UI.", this);
            }
        }

        public void SetScreenPoints(IReadOnlyList<Vector2> screenPoints)
        {
            // Bước 1: Chuyển đổi danh sách tọa độ màn hình sang tọa độ cục bộ của RectTransform
            _localPoints.Clear();
            if (screenPoints != null && _parentCanvas != null)
            {
                Camera uiCamera = _parentCanvas.renderMode == RenderMode.ScreenSpaceOverlay
                    ? null
                    : _parentCanvas.worldCamera;

                RectTransform rect = rectTransform;
                for (int i = 0; i < screenPoints.Count; i++)
                {
                    if (RectTransformUtility.ScreenPointToLocalPointInRectangle(rect, screenPoints[i], uiCamera, out Vector2 localPoint))
                    {
                        _localPoints.Add(localPoint);
                    }
                }
            }

            // Bước 2: Yêu cầu UGUI dựng lại mesh nét vẽ
            SetVerticesDirty();
        }

        public void Clear()
        {
            // Bước 1: Xóa toàn bộ điểm vẽ và làm mới mesh trống
            if (_localPoints.Count == 0)
            {
                return;
            }

            _localPoints.Clear();
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();

            // Bước 1: Bỏ qua nếu chưa đủ điểm hoặc độ dày không hợp lệ
            if (_localPoints.Count == 0 || _lineThickness <= 0f)
            {
                return;
            }

            float halfThickness = _lineThickness * 0.5f;
            Color32 vertColor = color;

            // Bước 2: Nếu chỉ có 1 điểm, vẽ một chấm tròn/vuông nhỏ tại điểm bắt đầu
            if (_localPoints.Count == 1)
            {
                AddJointCap(vh, _localPoints[0], halfThickness, vertColor);
                return;
            }

            // Bước 3: Dựng các đoạn thẳng nối tiếp nhau và bo khớp nối để nét vẽ liền mạch
            for (int i = 0; i < _localPoints.Count - 1; i++)
            {
                Vector2 p0 = _localPoints[i];
                Vector2 p1 = _localPoints[i + 1];
                Vector2 delta = p1 - p0;
                if (delta.sqrMagnitude < 0.0001f)
                {
                    continue;
                }

                Vector2 dir = delta.normalized;
                Vector2 normal = new Vector2(-dir.y, dir.x) * halfThickness;

                int baseIndex = vh.currentVertCount;
                vh.AddVert(p0 - normal, vertColor, Vector2.zero);
                vh.AddVert(p0 + normal, vertColor, Vector2.up);
                vh.AddVert(p1 + normal, vertColor, Vector2.one);
                vh.AddVert(p1 - normal, vertColor, Vector2.right);

                vh.AddTriangle(baseIndex, baseIndex + 1, baseIndex + 2);
                vh.AddTriangle(baseIndex, baseIndex + 2, baseIndex + 3);

                AddJointCap(vh, p1, halfThickness, vertColor);
            }

            AddJointCap(vh, _localPoints[0], halfThickness, vertColor);
        }

        private static void AddJointCap(VertexHelper vh, Vector2 center, float radius, Color32 vertColor)
        {
            // Bước 1: Dựng hình bát giác nhỏ tại đầu/khớp nối để tránh hở góc khi bẻ hướng gắt
            const int segments = 8;
            int centerIndex = vh.currentVertCount;
            vh.AddVert(center, vertColor, new Vector2(0.5f, 0.5f));

            float angleStep = Mathf.PI * 2f / segments;
            for (int i = 0; i < segments; i++)
            {
                float angle = i * angleStep;
                Vector2 offset = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius;
                vh.AddVert(center + offset, vertColor, Vector2.zero);
            }

            for (int i = 0; i < segments; i++)
            {
                int current = centerIndex + 1 + i;
                int next = centerIndex + 1 + ((i + 1) % segments);
                vh.AddTriangle(centerIndex, next, current);
            }
        }
    }
}
