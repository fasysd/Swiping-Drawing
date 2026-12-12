using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Swiping.UI.Encyclopedia
{
    public class NestedScrollRect : ScrollRect
    {
        [Header("Nested Scroll Settings")]
        [SerializeField] private ScrollRect _parentScrollRect;

        private bool _routeToParent;

        public void SetParentScrollRect(ScrollRect parentScrollRect)
        {
            // Bước 1: Gán ScrollRect cha từ bên ngoài để chuyển tiếp thao tác cuộn khác trục
            _parentScrollRect = parentScrollRect;
        }

        public override void OnInitializePotentialDrag(PointerEventData eventData)
        {
            // Bước 1: Thông báo đồng thời cho ScrollRect cha và bản thân khi bắt đầu nhấn giữ kéo
            if (_parentScrollRect != null)
            {
                _parentScrollRect.OnInitializePotentialDrag(eventData);
            }

            base.OnInitializePotentialDrag(eventData);
        }

        public override void OnBeginDrag(PointerEventData eventData)
        {
            // Bước 1: Xác định hướng kéo chính để quyết định cuộn hàng ngang này hay chuyển lên trang dọc cha
            if (!horizontal && Mathf.Abs(eventData.delta.x) > Mathf.Abs(eventData.delta.y))
            {
                _routeToParent = true;
            }
            else if (!vertical && Mathf.Abs(eventData.delta.y) > Mathf.Abs(eventData.delta.x))
            {
                _routeToParent = true;
            }
            else
            {
                _routeToParent = false;
            }

            // Bước 2: Chuyển tiếp sự kiện OnBeginDrag cho đúng đối tượng xử lý
            if (_routeToParent && _parentScrollRect != null)
            {
                _parentScrollRect.OnBeginDrag(eventData);
            }
            else
            {
                base.OnBeginDrag(eventData);
            }
        }

        public override void OnDrag(PointerEventData eventData)
        {
            // Bước 1: Chuyển tiếp thao tác kéo theo trục đã khóa ở OnBeginDrag
            if (_routeToParent && _parentScrollRect != null)
            {
                _parentScrollRect.OnDrag(eventData);
            }
            else
            {
                base.OnDrag(eventData);
            }
        }

        public override void OnEndDrag(PointerEventData eventData)
        {
            // Bước 1: Kết thúc kéo trên đúng đối tượng và đặt lại cờ điều hướng
            if (_routeToParent && _parentScrollRect != null)
            {
                _parentScrollRect.OnEndDrag(eventData);
            }
            else
            {
                base.OnEndDrag(eventData);
            }

            _routeToParent = false;
        }

        public override void OnScroll(PointerEventData data)
        {
            // Bước 1: Khi cuộn con lăn chuột dọc trên hàng cuộn ngang, chuyển tiếp lên trang dọc cha
            if (!vertical && _parentScrollRect != null && Mathf.Abs(data.scrollDelta.y) > Mathf.Abs(data.scrollDelta.x))
            {
                _parentScrollRect.OnScroll(data);
                return;
            }

            base.OnScroll(data);
        }
    }
}
