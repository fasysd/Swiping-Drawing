using System;
using Swiping.Buffs;
using UnityEngine;
using UnityEngine.UI;

namespace Swiping.UI
{
    public class BuffCardItemView : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private Button _selectButton;
        [SerializeField] private Image _categoryHeaderImage;
        [SerializeField] private Text _categoryBadgeText;
        [SerializeField] private Text _titleText;
        [SerializeField] private Text _descriptionText;
        [SerializeField] private Text _detailText;

        [Header("Category Colors")]
        [SerializeField] private Color _statColor = new Color(0.22f, 0.55f, 0.85f, 1f);
        [SerializeField] private Color _skillColor = new Color(0.75f, 0.35f, 0.85f, 1f);
        [SerializeField] private Color _utilityColor = new Color(0.25f, 0.72f, 0.45f, 1f);

        private int _slotIndex;
        private Action<int> _onSelectedCallback;

        private void Awake()
        {
            // Bước 1: Kiểm tra đầy đủ tham chiếu UI của thẻ buff từ Inspector
            if (_selectButton == null || _categoryHeaderImage == null || _categoryBadgeText == null || _titleText == null || _descriptionText == null || _detailText == null)
            {
                Debug.LogError($"[{nameof(BuffCardItemView)}] Thiếu tham chiếu UI trên {gameObject.name}. Hãy gán đầy đủ trong Inspector.", this);
                enabled = false;
                return;
            }
        }

        private void OnEnable()
        {
            _selectButton.onClick.AddListener(HandleButtonClick);
        }

        private void OnDisable()
        {
            if (_selectButton != null)
            {
                _selectButton.onClick.RemoveListener(HandleButtonClick);
            }
        }

        public void Bind(int slotIndex, BuffCardSO card, BuffContext context, Action<int> onSelected)
        {
            // Bước 1: Gán dữ liệu thẻ, màu phân loại và callback khi người chơi bấm chọn
            _slotIndex = slotIndex;
            _onSelectedCallback = onSelected;

            _titleText.text = card.Title;
            _descriptionText.text = card.Description;
            _detailText.text = card.GetRuntimeDetailText(context);

            switch (card.Category)
            {
                case BuffCardCategory.Stat:
                    _categoryBadgeText.text = "CHỈ SỐ (75%)";
                    _categoryHeaderImage.color = _statColor;
                    break;
                case BuffCardCategory.Skill:
                    _categoryBadgeText.text = "KỸ NĂNG (20%)";
                    _categoryHeaderImage.color = _skillColor;
                    break;
                case BuffCardCategory.Utility:
                    _categoryBadgeText.text = "TIỆN ÍCH (5%)";
                    _categoryHeaderImage.color = _utilityColor;
                    break;
            }
        }

        private void HandleButtonClick()
        {
            _onSelectedCallback?.Invoke(_slotIndex);
        }
    }
}
