using System.Collections.Generic;
using Swiping.Buffs;
using Swiping.Core.Localization;
using UnityEngine;
using UnityEngine.UI;

namespace Swiping.UI.Encyclopedia
{
    public class EncyclopediaCardsTabView : MonoBehaviour
    {
        [Header("Scroll & Content")]
        [SerializeField] private ScrollRect _verticalScrollRect;
        [SerializeField] private RectTransform _contentRoot;

        [Header("Section Containers")]
        [SerializeField] private RectTransform _statCardsGridContainer;
        [SerializeField] private RectTransform _slashSkillRowsContainer;
        [SerializeField] private RectTransform _drawSkillRowsContainer;
        [SerializeField] private RectTransform _utilityCardsGridContainer;

        [Header("Prefabs")]
        [SerializeField] private CardDisplayView _cardPrefab;
        [SerializeField] private EncyclopediaSkillRowView _skillRowPrefab;

        private readonly List<CardDisplayView> _spawnedStaticCards = new List<CardDisplayView>();
        private readonly List<EncyclopediaSkillRowView> _spawnedSkillRows = new List<EncyclopediaSkillRowView>();
        private bool _isBuilt;
        private GameLanguage _builtLanguage;

        private void Awake()
        {
            // Bước 1: Kiểm tra đầy đủ tham chiếu UI và Prefab từ Inspector
            if (_verticalScrollRect == null || _contentRoot == null
                || _statCardsGridContainer == null || _slashSkillRowsContainer == null
                || _drawSkillRowsContainer == null || _utilityCardsGridContainer == null
                || _cardPrefab == null || _skillRowPrefab == null)
            {
                Debug.LogError($"[{nameof(EncyclopediaCardsTabView)}] Thiếu tham chiếu UI hoặc Prefab trên {gameObject.name}. Hãy gán đầy đủ trong Inspector.", this);
                enabled = false;
                return;
            }
        }

        public void BuildIfNeeded(EncyclopediaDatabaseSO database)
        {
            // Bước 1: Nếu đã dựng nhưng ngôn ngữ đã thay đổi thì xóa thẻ cũ để dựng lại theo ngôn ngữ mới
            if (_isBuilt && _builtLanguage == LocalizationService.CurrentLanguage)
            {
                return;
            }

            if (database == null || database.BuffCardTheme == null)
            {
                return;
            }

            ClearSpawned();
            _isBuilt = true;
            _builtLanguage = LocalizationService.CurrentLanguage;
            IReadOnlyList<BuffCardSO> allCards = database.BuffCards;
            BuffCardThemeSO theme = database.BuffCardTheme;

            // Bước 2: Phân loại toàn bộ thẻ vào đúng 4 nhóm (Chỉ số, Chém, Vẽ, Tiện ích)
            for (int i = 0; i < allCards.Count; i++)
            {
                BuffCardSO card = allCards[i];
                if (card == null)
                {
                    continue;
                }

                switch (card.VisualType)
                {
                    case BuffCardVisualType.Stat:
                        SpawnStaticCard(card, theme, _statCardsGridContainer);
                        break;

                    case BuffCardVisualType.SlashSkill:
                        SpawnSkillRow(card, theme, _slashSkillRowsContainer);
                        break;

                    case BuffCardVisualType.DrawSkill:
                        SpawnSkillRow(card, theme, _drawSkillRowsContainer);
                        break;

                    case BuffCardVisualType.Utility:
                        SpawnStaticCard(card, theme, _utilityCardsGridContainer);
                        break;
                }
            }

            // Bước 3: Tính lại toàn bộ bố cục dọc sau khi hoàn tất sinh thẻ
            RefreshLayoutAndResetScroll();
        }

        public void RefreshLayoutAndResetScroll()
        {
            // Bước 1: Cập nhật kích thước bố cục từ trong ra ngoài rồi đưa thanh cuộn về đầu trang
            LayoutRebuilder.ForceRebuildLayoutImmediate(_statCardsGridContainer);
            LayoutRebuilder.ForceRebuildLayoutImmediate(_slashSkillRowsContainer);
            LayoutRebuilder.ForceRebuildLayoutImmediate(_drawSkillRowsContainer);
            LayoutRebuilder.ForceRebuildLayoutImmediate(_utilityCardsGridContainer);
            LayoutRebuilder.ForceRebuildLayoutImmediate(_contentRoot);

            _verticalScrollRect.verticalNormalizedPosition = 1f;
            for (int i = 0; i < _spawnedSkillRows.Count; i++)
            {
                if (_spawnedSkillRows[i] != null)
                {
                    _spawnedSkillRows[i].ResetScrollPosition();
                }
            }
        }

        private void SpawnStaticCard(BuffCardSO card, BuffCardThemeSO theme, RectTransform container)
        {
            // Bước 1: Tạo 1 thẻ hiển thị tĩnh (chỉ số hoặc tiện ích) trong lưới tương ứng
            CardDisplayView cardView = Instantiate(_cardPrefab, container);
            cardView.BindBuffCard(card, theme, displayLevel: 0);
            cardView.SetClickCallback(null);
            cardView.SetSelectedHighlight(false);
            _spawnedStaticCards.Add(cardView);
        }

        private void ClearSpawned()
        {
            for (int i = 0; i < _spawnedStaticCards.Count; i++)
            {
                if (_spawnedStaticCards[i] != null)
                {
                    Destroy(_spawnedStaticCards[i].gameObject);
                }
            }

            _spawnedStaticCards.Clear();

            for (int i = 0; i < _spawnedSkillRows.Count; i++)
            {
                if (_spawnedSkillRows[i] != null)
                {
                    Destroy(_spawnedSkillRows[i].gameObject);
                }
            }

            _spawnedSkillRows.Clear();
        }

        private void SpawnSkillRow(BuffCardSO card, BuffCardThemeSO theme, RectTransform container)
        {
            // Bước 1: Tạo 1 hàng riêng biệt chứa 5 cấp độ Lv.1 -> Lv.5 có thanh cuộn ngang
            EncyclopediaSkillRowView rowView = Instantiate(_skillRowPrefab, container);
            rowView.Bind(card, theme, _cardPrefab, _verticalScrollRect);
            _spawnedSkillRows.Add(rowView);
        }
    }
}
