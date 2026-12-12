using System;
using Swiping.Buffs;
using Swiping.Core.Localization;
using Swiping.Enemies;
using UnityEngine;
using UnityEngine.UI;

namespace Swiping.UI.Encyclopedia
{
    public class CardDisplayView : MonoBehaviour
    {
        [Header("UI References")]
        [SerializeField] private Image _frameImage;
        [SerializeField] private Image _artworkImage;
        [SerializeField] private Text _titleText;
        [SerializeField] private Text _descriptionText;
        [SerializeField] private ScrollRect _descriptionScrollRect;
        [SerializeField] private Button _clickButton;
        [SerializeField] private GameObject _selectedHighlightObject;

        private Action _onClickCallback;

        private void Awake()
        {
            // Bước 1: Kiểm tra đầy đủ các tham chiếu UI bắt buộc từ Inspector
            if (_frameImage == null || _artworkImage == null || _titleText == null
                || _descriptionText == null || _descriptionScrollRect == null)
            {
                Debug.LogError($"[{nameof(CardDisplayView)}] Thiếu tham chiếu UI bắt buộc trên {gameObject.name}. Hãy gán đầy đủ trong Inspector.", this);
                enabled = false;
                return;
            }

            // Bước 2: Mặc định ẩn khung viền đang chọn khi mới khởi tạo
            SetSelectedHighlight(false);
        }

        private void OnEnable()
        {
            // Bước 1: Đăng ký sự kiện click nếu có gắn Button tương tác
            if (_clickButton != null)
            {
                _clickButton.onClick.AddListener(HandleClicked);
            }
        }

        private void OnDisable()
        {
            // Bước 1: Hủy đăng ký sự kiện click khi tắt object
            if (_clickButton != null)
            {
                _clickButton.onClick.RemoveListener(HandleClicked);
            }
        }

        public void BindBuffCard(BuffCardSO card, BuffCardThemeSO theme, int displayLevel = 0, string footerHint = null)
        {
            // Bước 1: Bỏ qua nếu thiếu dữ liệu thẻ hoặc bộ giao diện thẻ
            if (card == null || theme == null)
            {
                return;
            }

            // Bước 2: Gán khung mặt trước tương ứng với loại thẻ buff
            _frameImage.sprite = theme.GetFrontSprite(card.VisualType);
            _frameImage.color = Color.white;

            // Bước 3: Gán ảnh biểu tượng của thẻ (nếu chưa có thì để trắng gọn gàng)
            ApplyArtwork(card.Icon);

            // Bước 4: Gán tên thẻ (kèm cấp độ nếu đang hiển thị theo cấp cụ thể) và mô tả chi tiết
            _titleText.text = displayLevel > 0 ? $"{card.Title} (Lv.{displayLevel})" : card.Title;
            string description = displayLevel > 0 ? card.GetDescriptionForLevel(displayLevel) : card.Description;
            _descriptionText.text = string.IsNullOrEmpty(footerHint)
                ? description
                : $"{description}\n\n<color=#FFE07D>{footerHint}</color>";

            // Bước 5: Cập nhật lại bố cục và cuộn khung mô tả về đầu
            ResetDescriptionScroll();
        }

        public void BindOwnedBuffCard(BuffCardSO card, BuffCardThemeSO theme, int ownedCount)
        {
            // Bước 1: Bỏ qua nếu thiếu dữ liệu thẻ hoặc bộ giao diện thẻ
            if (card == null || theme == null)
            {
                return;
            }

            // Bước 2: Gán khung mặt trước tương ứng với loại thẻ buff và ảnh biểu tượng
            _frameImage.sprite = theme.GetFrontSprite(card.VisualType);
            _frameImage.color = Color.white;
            ApplyArtwork(card.Icon);

            // Bước 3: Hiển thị tên thẻ kèm số lượng sở hữu (x1, x2, ...) và mô tả đúng cấp độ (nếu là thẻ kỹ năng)
            _titleText.text = $"{card.Title} x{ownedCount}";
            _descriptionText.text = card.MaxDisplayLevels > 1
                ? card.GetDescriptionForLevel(ownedCount)
                : card.Description;

            // Bước 4: Cập nhật lại bố cục và cuộn khung mô tả về đầu
            ResetDescriptionScroll();
        }

        public void BindEnemyCard(EnemyBaseStatsSO enemy, Sprite frameSprite)
        {
            // Bước 1: Bỏ qua nếu thiếu dữ liệu kẻ địch
            if (enemy == null)
            {
                return;
            }

            // Bước 2: Gán khung thẻ (Card_1 cho quái thường, Card_2 cho Boss) và Faceset
            _frameImage.sprite = frameSprite;
            _frameImage.color = Color.white;
            ApplyArtwork(enemy.Faceset);

            // Bước 3: Gán tên kẻ địch và mô tả cơ chế chiến đấu
            _titleText.text = enemy.EnemyName;
            _descriptionText.text = string.IsNullOrWhiteSpace(enemy.CombatMechanicDescription)
                ? LocalizationService.Get("No combat mechanic description.", "Chưa có mô tả cơ chế chiến đấu.")
                : enemy.CombatMechanicDescription;

            // Bước 4: Cập nhật lại bố cục và cuộn khung mô tả về đầu
            ResetDescriptionScroll();
        }

        public void BindEmptySlot(Sprite frameSprite, string title, string description)
        {
            // Bước 1: Hiển thị trạng thái ô thẻ trống (khi người chơi chọn Từ bỏ thẻ khởi đầu)
            _frameImage.sprite = frameSprite;
            _frameImage.color = new Color(0.85f, 0.85f, 0.85f, 1f);

            _artworkImage.sprite = null;
            _artworkImage.color = new Color(0f, 0f, 0f, 0.25f);
            _artworkImage.preserveAspect = false;

            _titleText.text = title;
            _descriptionText.text = description;

            // Bước 2: Cập nhật bố cục khung mô tả
            ResetDescriptionScroll();
        }

        public void SetClickCallback(Action onClick)
        {
            // Bước 1: Gán callback tương tác và bật/tắt khả năng bấm trên Button nếu có
            _onClickCallback = onClick;
            if (_clickButton != null)
            {
                bool clickable = onClick != null;
                _clickButton.interactable = clickable;
                _clickButton.enabled = clickable;
            }
        }

        public void SetSelectedHighlight(bool isSelected)
        {
            // Bước 1: Bật/tắt khung viền nổi bật khi thẻ đang được chọn
            if (_selectedHighlightObject != null)
            {
                _selectedHighlightObject.SetActive(isSelected);
            }
        }

        private void ApplyArtwork(Sprite sprite)
        {
            // Bước 1: Áp dụng sprite hình minh họa và giữ đúng tỉ lệ khung hình
            if (sprite != null)
            {
                _artworkImage.sprite = sprite;
                _artworkImage.color = Color.white;
                _artworkImage.preserveAspect = true;
            }
            else
            {
                _artworkImage.sprite = null;
                _artworkImage.color = new Color(1f, 1f, 1f, 0.15f);
                _artworkImage.preserveAspect = false;
            }
        }

        private void ResetDescriptionScroll()
        {
            // Bước 1: Tính lại kích thước Content của khung mô tả rồi đưa thanh cuộn về đầu
            if (_descriptionScrollRect != null && _descriptionScrollRect.content != null)
            {
                LayoutRebuilder.ForceRebuildLayoutImmediate(_descriptionScrollRect.content);
                _descriptionScrollRect.verticalNormalizedPosition = 1f;
            }
        }

        private void HandleClicked()
        {
            // Bước 1: Kích hoạt callback khi người chơi bấm vào thẻ
            _onClickCallback?.Invoke();
        }
    }
}
