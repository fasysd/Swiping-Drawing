using System;
using System.Collections.Generic;
using Swiping.Buffs;
using Swiping.Core.Localization;
using Swiping.UI.Encyclopedia;
using UnityEngine;
using UnityEngine.UI;

namespace Swiping.UI.MainMenu
{
    public class StartingSkillPickerUI : MonoBehaviour
    {
        [Header("Data")]
        [SerializeField] private EncyclopediaDatabaseSO _database;

        [Header("UI References")]
        [SerializeField] private GameObject _panelRoot;
        [SerializeField] private Text _headerTitleText;
        [SerializeField] private RectTransform _cardsGridContainer;
        [SerializeField] private ScrollRect _cardsScrollRect;
        [SerializeField] private CardDisplayView _cardPrefab;
        [SerializeField] private Button _abandonButton;
        [SerializeField] private Button _closeButton;

        private readonly List<CardDisplayView> _spawnedCards = new List<CardDisplayView>();
        private Action _onAbandonAction;

        public bool IsOpen => _panelRoot != null && _panelRoot.activeSelf;

        private void Awake()
        {
            // Bước 1: Kiểm tra đầy đủ tham chiếu dữ liệu và UI từ Inspector
            if (_database == null || _panelRoot == null || _headerTitleText == null
                || _cardsGridContainer == null || _cardsScrollRect == null
                || _cardPrefab == null || _abandonButton == null || _closeButton == null)
            {
                Debug.LogError($"[{nameof(StartingSkillPickerUI)}] Thiếu tham chiếu bắt buộc trên {gameObject.name}. Hãy gán đầy đủ trong Inspector.", this);
                enabled = false;
                return;
            }

            // Bước 2: Ẩn popup chọn thẻ khởi đầu khi mới vào MainMenu
            _panelRoot.SetActive(false);
        }

        private void OnEnable()
        {
            // Bước 1: Đăng ký sự kiện bấm nút Từ bỏ và nút Đóng
            if (_abandonButton != null)
            {
                _abandonButton.onClick.AddListener(HandleAbandonClicked);
            }

            if (_closeButton != null)
            {
                _closeButton.onClick.AddListener(Close);
            }
        }

        private void OnDisable()
        {
            // Bước 1: Hủy đăng ký sự kiện khi tắt component
            if (_abandonButton != null)
            {
                _abandonButton.onClick.RemoveListener(HandleAbandonClicked);
            }

            if (_closeButton != null)
            {
                _closeButton.onClick.RemoveListener(Close);
            }
        }

        public void OpenForSlash(SlashSkillBuffCardSO currentSelected, Action<SlashSkillBuffCardSO> onPicked)
        {
            // Bước 1: Lấy danh sách thẻ Kỹ năng Chém từ cơ sở dữ liệu
            List<SlashSkillBuffCardSO> slashCards = _database.GetSlashSkillCards();
            _headerTitleText.text = LocalizationService.Get("SELECT STARTING SLASH CARD", "CHỌN THẺ KỸ NĂNG CHÉM KHỞI ĐẦU");
            _onAbandonAction = () =>
            {
                onPicked?.Invoke(null);
                Close();
            };

            // Bước 2: Sinh danh sách thẻ Chém cấp 1 để người chơi chọn
            PopulateCards(slashCards, currentSelected, chosenCard =>
            {
                onPicked?.Invoke(chosenCard as SlashSkillBuffCardSO);
                Close();
            });
        }

        public void OpenForDraw(SkillBuffCardSO currentSelected, Action<SkillBuffCardSO> onPicked)
        {
            // Bước 1: Lấy danh sách thẻ Kỹ năng Vẽ từ cơ sở dữ liệu
            List<SkillBuffCardSO> drawCards = _database.GetDrawSkillCards();
            _headerTitleText.text = LocalizationService.Get("SELECT STARTING DRAW CARD", "CHỌN THẺ KỸ NĂNG VẼ KHỞI ĐẦU");
            _onAbandonAction = () =>
            {
                onPicked?.Invoke(null);
                Close();
            };

            // Bước 2: Sinh danh sách thẻ Vẽ cấp 1 để người chơi chọn
            PopulateCards(drawCards, currentSelected, chosenCard =>
            {
                onPicked?.Invoke(chosenCard as SkillBuffCardSO);
                Close();
            });
        }

        public void Close()
        {
            // Bước 1: Đóng popup và xóa callback tạm
            _onAbandonAction = null;
            if (_panelRoot != null)
            {
                _panelRoot.SetActive(false);
            }
        }

        private void PopulateCards<TCard>(IReadOnlyList<TCard> cards, BuffCardSO currentSelected, Action<BuffCardSO> onCardClicked)
            where TCard : BuffCardSO
        {
            // Bước 1: Hiển thị popup và xóa danh sách thẻ cũ
            _panelRoot.SetActive(true);
            ClearSpawnedCards();

            BuffCardThemeSO theme = _database.BuffCardTheme;
            if (theme == null)
            {
                Debug.LogError($"[{nameof(StartingSkillPickerUI)}] EncyclopediaDatabaseSO chưa gán BuffCardThemeSO.", this);
                return;
            }

            // Bước 2: Tạo từng thẻ ở Cấp 1, đánh dấu viền nổi bật nếu đang là thẻ được chọn
            for (int i = 0; i < cards.Count; i++)
            {
                BuffCardSO card = cards[i];
                if (card == null)
                {
                    continue;
                }

                bool isSelected = card == currentSelected;
                CardDisplayView view = Instantiate(_cardPrefab, _cardsGridContainer);
                view.BindBuffCard(
                    card,
                    theme,
                    displayLevel: 1,
                    footerHint: isSelected
                        ? LocalizationService.Get("Currently selected", "Đang được chọn")
                        : LocalizationService.Get("Click to select as starting card", "Bấm để chọn làm thẻ khởi đầu"));
                view.SetSelectedHighlight(isSelected);
                view.SetClickCallback(() => onCardClicked?.Invoke(card));
                _spawnedCards.Add(view);
            }

            // Bước 3: Tính lại bố cục và cuộn về đầu
            LayoutRebuilder.ForceRebuildLayoutImmediate(_cardsGridContainer);
            _cardsScrollRect.verticalNormalizedPosition = 1f;
            _cardsScrollRect.horizontalNormalizedPosition = 0f;
        }

        private void ClearSpawnedCards()
        {
            // Bước 1: Hủy các thẻ đã sinh ở lần mở trước
            for (int i = 0; i < _spawnedCards.Count; i++)
            {
                if (_spawnedCards[i] != null)
                {
                    Destroy(_spawnedCards[i].gameObject);
                }
            }

            _spawnedCards.Clear();
        }

        private void HandleAbandonClicked()
        {
            // Bước 1: Thực thi hành động từ bỏ thẻ khởi đầu của loại đang mở
            _onAbandonAction?.Invoke();
        }
    }
}
