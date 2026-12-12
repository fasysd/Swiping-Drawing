using System.Collections.Generic;
using Swiping.Buffs;
using UnityEngine;
using UnityEngine.UI;

namespace Swiping.UI.Encyclopedia
{
    public class EncyclopediaSkillRowView : MonoBehaviour
    {
        [Header("UI References")]
        [SerializeField] private Text _rowTitleText;
        [SerializeField] private NestedScrollRect _horizontalScrollRect;
        [SerializeField] private RectTransform _cardsContainer;

        private readonly List<CardDisplayView> _spawnedCards = new List<CardDisplayView>();

        private void Awake()
        {
            // Bước 1: Kiểm tra các tham chiếu UI bắt buộc từ Inspector
            if (_rowTitleText == null || _horizontalScrollRect == null || _cardsContainer == null)
            {
                Debug.LogError($"[{nameof(EncyclopediaSkillRowView)}] Thiếu tham chiếu UI trên {gameObject.name}. Hãy gán đầy đủ trong Inspector.", this);
                enabled = false;
                return;
            }
        }

        public void Bind(BuffCardSO skillCard, BuffCardThemeSO theme, CardDisplayView cardPrefab, ScrollRect parentVerticalScroll)
        {
            // Bước 1: Kiểm tra dữ liệu đầu vào hợp lệ trước khi dựng dòng 5 cấp độ
            if (skillCard == null || theme == null || cardPrefab == null)
            {
                return;
            }

            // Bước 2: Gán ScrollRect dọc của cha để thao tác kéo dọc/lăn chuột không bị chặn bởi hàng ngang
            _horizontalScrollRect.SetParentScrollRect(parentVerticalScroll);

            // Bước 3: Hiển thị tên kỹ năng cho tiêu đề dòng và dọn các thẻ cũ nếu có
            _rowTitleText.text = skillCard.Title;
            ClearSpawnedCards();

            // Bước 4: Sinh đúng số cấp độ của thẻ (mặc định 5 thẻ Lv.1 -> Lv.5) trên cùng 1 hàng ngang
            int levelCount = Mathf.Max(1, skillCard.MaxDisplayLevels);
            for (int level = 1; level <= levelCount; level++)
            {
                CardDisplayView cardView = Instantiate(cardPrefab, _cardsContainer);
                cardView.BindBuffCard(skillCard, theme, displayLevel: level);
                cardView.SetClickCallback(null);
                cardView.SetSelectedHighlight(false);
                _spawnedCards.Add(cardView);
            }

            // Bước 5: Cập nhật kích thước hàng ngang và đưa thanh cuộn ngang về đầu bên trái
            LayoutRebuilder.ForceRebuildLayoutImmediate(_cardsContainer);
            _horizontalScrollRect.horizontalNormalizedPosition = 0f;
        }

        public void ResetScrollPosition()
        {
            // Bước 1: Đưa thanh cuộn ngang của dòng kỹ năng về vị trí thẻ Lv.1
            if (_horizontalScrollRect != null)
            {
                _horizontalScrollRect.horizontalNormalizedPosition = 0f;
            }
        }

        private void ClearSpawnedCards()
        {
            // Bước 1: Hủy các thẻ đã tạo trước đó nếu hàm Bind được gọi lại
            for (int i = 0; i < _spawnedCards.Count; i++)
            {
                if (_spawnedCards[i] != null)
                {
                    Destroy(_spawnedCards[i].gameObject);
                }
            }

            _spawnedCards.Clear();
        }
    }
}
