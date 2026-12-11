using System;
using Swiping.Buffs;
using UnityEngine;
using UnityEngine.UI;

namespace Swiping.UI
{
    public class BuffCardItemView : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private BuffCardAnimator _cardAnimator;
        [SerializeField] private Button _selectButton;
        [SerializeField] private Image _backFaceImage;
        [SerializeField] private Image _frontFaceImage;
        [SerializeField] private Image _artworkImage;
        [SerializeField] private Text _titleText;
        [SerializeField] private Text _descriptionText;
        [SerializeField] private ScrollRect _descriptionScrollRect;

        [Header("Theme")]
        [SerializeField] private BuffCardThemeSO _cardTheme;

        private int _slotIndex;
        private Action<int> _onSelectedCallback;

        public BuffCardAnimator CardAnimator => _cardAnimator;

        private void Awake()
        {
            // Bước 1: Kiểm tra đầy đủ tham chiếu UI và Theme của thẻ buff từ Inspector
            if (_cardAnimator == null || _selectButton == null || _backFaceImage == null
                || _frontFaceImage == null || _artworkImage == null || _titleText == null
                || _descriptionText == null || _descriptionScrollRect == null || _cardTheme == null)
            {
                Debug.LogError($"[{nameof(BuffCardItemView)}] Thiếu tham chiếu UI hoặc BuffCardThemeSO trên {gameObject.name}. Hãy gán đầy đủ trong Inspector.", this);
                enabled = false;
                return;
            }
        }

        private void OnEnable()
        {
            // Bước 1: Đăng ký sự kiện bấm chọn thẻ
            if (_selectButton != null)
            {
                _selectButton.onClick.AddListener(HandleButtonClick);
            }
        }

        private void OnDisable()
        {
            // Bước 1: Hủy đăng ký sự kiện bấm chọn thẻ khi tắt object
            if (_selectButton != null)
            {
                _selectButton.onClick.RemoveListener(HandleButtonClick);
            }
        }

        public void Bind(int slotIndex, BuffCardSO card, BuffContext context, Action<int> onSelected)
        {
            // Bước 1: Lưu vị trí slot và callback khi người chơi xác nhận chọn thẻ
            _slotIndex = slotIndex;
            _onSelectedCallback = onSelected;

            // Bước 2: Gán sprite mặt lưng dùng chung và sprite mặt trước tương ứng với loại thẻ buff
            _backFaceImage.sprite = _cardTheme.CardBackSprite;
            _frontFaceImage.sprite = _cardTheme.GetFrontSprite(card.VisualType);

            // Bước 3: Gán ảnh mô tả từ BuffCardSO; nếu chưa cấu hình thì hiển thị một ảnh trắng
            if (card.Icon != null)
            {
                _artworkImage.sprite = card.Icon;
                _artworkImage.color = Color.white;
                _artworkImage.preserveAspect = true;
            }
            else
            {
                _artworkImage.sprite = null;
                _artworkImage.color = Color.white;
                _artworkImage.preserveAspect = false;
            }

            // Bước 4: Gán tên thẻ và nội dung mô tả theo cấp độ sau khi chọn (kèm thông tin cấp độ động nếu có)
            _titleText.text = card.Title;

            string cardDescription = card.GetDescription(context);
            string runtimeDetail = card.GetRuntimeDetailText(context);
            _descriptionText.text = string.IsNullOrEmpty(runtimeDetail)
                ? cardDescription
                : $"{cardDescription}\n\n<color=#FFE07D>{runtimeDetail}</color>";

            // Bước 5: Cập nhật kích thước nội dung và cuộn khung mô tả về đầu
            if (_descriptionScrollRect.content != null)
            {
                LayoutRebuilder.ForceRebuildLayoutImmediate(_descriptionScrollRect.content);
            }

            _descriptionScrollRect.verticalNormalizedPosition = 1f;
        }

        public void SetInteractable(bool interactable)
        {
            // Bước 1: Bật/tắt khả năng bấm chọn thẻ trong lúc đang chạy animation
            if (_selectButton != null)
            {
                _selectButton.interactable = interactable;
            }
        }

        private void HandleButtonClick()
        {
            // Bước 1: Chuyển tiếp sự kiện chọn thẻ về BuffSelectionUI
            _onSelectedCallback?.Invoke(_slotIndex);
        }
    }
}
