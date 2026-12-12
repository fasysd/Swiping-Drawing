using UnityEngine;
using UnityEngine.UI;

namespace Swiping.UI.Encyclopedia
{
    public enum EncyclopediaTabType
    {
        Cards = 0,
        Enemies = 1
    }

    public class EncyclopediaUI : MonoBehaviour
    {
        [Header("Data")]
        [SerializeField] private EncyclopediaDatabaseSO _database;

        [Header("Root & Controls")]
        [SerializeField] private GameObject _panelRoot;
        [SerializeField] private Button _closeButton;

        [Header("Tab Buttons & Visuals")]
        [SerializeField] private Button _cardsTabButton;
        [SerializeField] private Image _cardsTabBackground;
        [SerializeField] private Button _enemiesTabButton;
        [SerializeField] private Image _enemiesTabBackground;
        [SerializeField] private Sprite _tabSelectedSprite;
        [SerializeField] private Sprite _tabUnselectedSprite;

        [Header("Tab Views")]
        [SerializeField] private EncyclopediaCardsTabView _cardsTabView;
        [SerializeField] private EncyclopediaEnemiesTabView _enemiesTabView;

        private EncyclopediaTabType _currentTab = EncyclopediaTabType.Cards;

        public bool IsOpen => _panelRoot != null && _panelRoot.activeSelf;

        private void Awake()
        {
            // Bước 1: Kiểm tra đầy đủ tham chiếu bắt buộc từ Inspector
            if (_database == null || _panelRoot == null || _closeButton == null
                || _cardsTabButton == null || _cardsTabBackground == null
                || _enemiesTabButton == null || _enemiesTabBackground == null
                || _cardsTabView == null || _enemiesTabView == null)
            {
                Debug.LogError($"[{nameof(EncyclopediaUI)}] Thiếu tham chiếu bắt buộc trên {gameObject.name}. Hãy gán đầy đủ trong Inspector.", this);
                enabled = false;
                return;
            }

            // Bước 2: Ẩn giao diện Tra cứu khi mới khởi chạy MainMenu
            _panelRoot.SetActive(false);
        }

        private void OnEnable()
        {
            // Bước 1: Đăng ký sự kiện bấm chuyển Tab và nút Đóng
            if (_closeButton != null)
            {
                _closeButton.onClick.AddListener(Close);
            }

            if (_cardsTabButton != null)
            {
                _cardsTabButton.onClick.AddListener(HandleCardsTabClicked);
            }

            if (_enemiesTabButton != null)
            {
                _enemiesTabButton.onClick.AddListener(HandleEnemiesTabClicked);
            }
        }

        private void OnDisable()
        {
            // Bước 1: Hủy đăng ký sự kiện khi tắt component
            if (_closeButton != null)
            {
                _closeButton.onClick.RemoveListener(Close);
            }

            if (_cardsTabButton != null)
            {
                _cardsTabButton.onClick.RemoveListener(HandleCardsTabClicked);
            }

            if (_enemiesTabButton != null)
            {
                _enemiesTabButton.onClick.RemoveListener(HandleEnemiesTabClicked);
            }
        }

        public void Open(EncyclopediaTabType initialTab = EncyclopediaTabType.Cards)
        {
            // Bước 1: Hiển thị panel Tra cứu và dựng dữ liệu nếu chưa dựng
            _panelRoot.SetActive(true);
            _cardsTabView.BuildIfNeeded(_database);
            _enemiesTabView.BuildIfNeeded(_database);

            // Bước 2: Chuyển sang Tab mong muốn (mặc định Tab "Thẻ")
            SelectTab(initialTab);
        }

        public void Close()
        {
            // Bước 1: Đóng giao diện Tra cứu
            if (_panelRoot != null)
            {
                _panelRoot.SetActive(false);
            }
        }

        public void SelectTab(EncyclopediaTabType tabType)
        {
            // Bước 1: Bật/tắt đúng nội dung Tab tương ứng
            _currentTab = tabType;
            bool showCards = _currentTab == EncyclopediaTabType.Cards;
            _cardsTabView.gameObject.SetActive(showCards);
            _enemiesTabView.gameObject.SetActive(!showCards);

            // Bước 2: Cập nhật sprite trạng thái chọn / chưa chọn cho 2 nút Tab
            if (_tabSelectedSprite != null && _tabUnselectedSprite != null)
            {
                _cardsTabBackground.sprite = showCards ? _tabSelectedSprite : _tabUnselectedSprite;
                _enemiesTabBackground.sprite = showCards ? _tabUnselectedSprite : _tabSelectedSprite;
            }

            // Bước 3: Làm mới bố cục và cuộn về đầu cho Tab vừa mở
            if (showCards)
            {
                _cardsTabView.RefreshLayoutAndResetScroll();
            }
            else
            {
                _enemiesTabView.RefreshLayoutAndResetScroll();
            }
        }

        private void HandleCardsTabClicked()
        {
            SelectTab(EncyclopediaTabType.Cards);
        }

        private void HandleEnemiesTabClicked()
        {
            SelectTab(EncyclopediaTabType.Enemies);
        }
    }
}
