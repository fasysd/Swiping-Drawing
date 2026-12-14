using Swiping.Buffs;
using Swiping.Core.Localization;
using Swiping.Player;
using Swiping.UI.Encyclopedia;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Swiping.UI.MainMenu
{
    public class MainMenuController : MonoBehaviour
    {
        [Header("Data")]
        [SerializeField] private StartingLoadoutSO _startingLoadout;
        [SerializeField] private EncyclopediaDatabaseSO _encyclopediaDatabase;
        [SerializeField] private string _gameplaySceneName = "GameplayScene";

        [Header("Buttons")]
        [SerializeField] private Button _startButton;
        [SerializeField] private Button _quitButton;
        [SerializeField] private Button _encyclopediaButton;
        [SerializeField] private Button _guideButton;
        [SerializeField] private Button _languageButton;
        [SerializeField] private Text _languageButtonText;

        [Header("Starting Skill Slots")]
        [SerializeField] private CardDisplayView _startingSlashSlotView;
        [SerializeField] private CardDisplayView _startingDrawSlotView;

        [Header("Popups")]
        [SerializeField] private StartingSkillPickerUI _startingSkillPickerUI;
        [SerializeField] private EncyclopediaUI _encyclopediaUI;
        [SerializeField] private GuidePopupUI _guidePopupUI;

        private void Awake()
        {
            // Bước 1: Kiểm tra đầy đủ tham chiếu dữ liệu, nút bấm và popup từ Inspector
            if (_startingLoadout == null || _encyclopediaDatabase == null
                || _startButton == null || _quitButton == null || _encyclopediaButton == null || _guideButton == null
                || _languageButton == null || _languageButtonText == null
                || _startingSlashSlotView == null || _startingDrawSlotView == null
                || _startingSkillPickerUI == null || _encyclopediaUI == null || _guidePopupUI == null)
            {
                Debug.LogError($"[{nameof(MainMenuController)}] Thiếu tham chiếu bắt buộc trên {gameObject.name}. Hãy gán đầy đủ trong Inspector.", this);
                enabled = false;
                return;
            }

            // Bước 2: Đảm bảo Time.timeScale bình thường khi vào MainMenu
            Time.timeScale = 1f;

#if UNITY_WEBGL && !UNITY_EDITOR
            // Bước 3: Ẩn nút Thoát trên bản WebGL vì trình duyệt không cho đóng tab bằng Application.Quit()
            _quitButton.gameObject.SetActive(false);
#endif
        }

        private void OnEnable()
        {
            // Bước 1: Đăng ký sự kiện bấm cho các nút chính của MainMenu
            _startButton.onClick.AddListener(HandleStartClicked);
            _quitButton.onClick.AddListener(HandleQuitClicked);
            _encyclopediaButton.onClick.AddListener(HandleEncyclopediaClicked);
            _guideButton.onClick.AddListener(HandleGuideClicked);
            _languageButton.onClick.AddListener(HandleLanguageClicked);
            LocalizationService.OnLanguageChanged += HandleLanguageChanged;

            // Bước 2: Gán sự kiện click lên 2 ô thẻ khởi đầu để mở popup chọn thẻ
            _startingSlashSlotView.SetClickCallback(HandleSlashSlotClicked);
            _startingDrawSlotView.SetClickCallback(HandleDrawSlotClicked);

            // Bước 3: Cập nhật hiển thị nút ngôn ngữ và 2 ô thẻ khởi đầu ngay khi kích hoạt MainMenu
            RefreshLanguageButtonLabel();
            RefreshStartingSkillSlots();
        }

        private void OnDisable()
        {
            // Bước 1: Hủy đăng ký sự kiện khi tắt component
            if (_startButton != null)
            {
                _startButton.onClick.RemoveListener(HandleStartClicked);
            }

            if (_quitButton != null)
            {
                _quitButton.onClick.RemoveListener(HandleQuitClicked);
            }

            if (_encyclopediaButton != null)
            {
                _encyclopediaButton.onClick.RemoveListener(HandleEncyclopediaClicked);
            }

            if (_guideButton != null)
            {
                _guideButton.onClick.RemoveListener(HandleGuideClicked);
            }

            if (_languageButton != null)
            {
                _languageButton.onClick.RemoveListener(HandleLanguageClicked);
            }

            LocalizationService.OnLanguageChanged -= HandleLanguageChanged;

            if (_startingSlashSlotView != null)
            {
                _startingSlashSlotView.SetClickCallback(null);
            }

            if (_startingDrawSlotView != null)
            {
                _startingDrawSlotView.SetClickCallback(null);
            }
        }

        private void RefreshStartingSkillSlots()
        {
            // Bước 1: Lấy bộ giao diện thẻ dùng chung từ EncyclopediaDatabaseSO
            BuffCardThemeSO theme = _encyclopediaDatabase.BuffCardTheme;
            if (theme == null)
            {
                Debug.LogError($"[{nameof(MainMenuController)}] EncyclopediaDatabaseSO chưa gán BuffCardThemeSO.", this);
                return;
            }

            // Bước 2: Cập nhật hiển thị ô Thẻ Kỹ năng Chém khởi đầu
            string changeOrAbandonHint = LocalizationService.Get("Click to change or abandon", "Bấm để đổi hoặc từ bỏ");
            SlashSkillBuffCardSO selectedSlash = _startingLoadout.SelectedSlashCard;
            if (selectedSlash != null)
            {
                _startingSlashSlotView.BindBuffCard(
                    selectedSlash,
                    theme,
                    displayLevel: 1,
                    footerHint: changeOrAbandonHint);
            }
            else
            {
                _startingSlashSlotView.BindEmptySlot(
                    theme.CardBackSprite,
                    LocalizationService.Get("No Slash Card", "Chưa chọn thẻ Chém"),
                    LocalizationService.Get(
                        "No starting Slash skill equipped.\n\n<color=#FFE07D>Click here to select a card</color>",
                        "Không mang thẻ kỹ năng Chém khi bắt đầu.\n\n<color=#FFE07D>Bấm vào đây để chọn thẻ</color>"));
            }

            // Bước 3: Cập nhật hiển thị ô Thẻ Kỹ năng Vẽ khởi đầu
            SkillBuffCardSO selectedDraw = _startingLoadout.SelectedDrawCard;
            if (selectedDraw != null)
            {
                _startingDrawSlotView.BindBuffCard(
                    selectedDraw,
                    theme,
                    displayLevel: 1,
                    footerHint: changeOrAbandonHint);
            }
            else
            {
                _startingDrawSlotView.BindEmptySlot(
                    theme.CardBackSprite,
                    LocalizationService.Get("No Draw Card", "Chưa chọn thẻ Vẽ"),
                    LocalizationService.Get(
                        "No starting Draw skill equipped.\n\n<color=#FFE07D>Click here to select a card</color>",
                        "Không mang thẻ kỹ năng Vẽ khi bắt đầu.\n\n<color=#FFE07D>Bấm vào đây để chọn thẻ</color>"));
            }
        }

        private void RefreshLanguageButtonLabel()
        {
            // Bước 1: Hiển thị nhãn ngôn ngữ hiện tại trên nút chuyển ngôn ngữ
            _languageButtonText.text = LocalizationService.Get("LANGUAGE: EN", "NGÔN NGỮ: VI");
        }

        private void HandleLanguageClicked()
        {
            // Bước 1: Chuyển luân phiên Tiếng Anh -> Tiếng Việt -> Tiếng Anh
            LocalizationService.ToggleNextLanguage();
        }

        private void HandleLanguageChanged(GameLanguage _)
        {
            // Bước 1: Đồng bộ lại nhãn nút ngôn ngữ và nội dung 2 ô thẻ khởi đầu
            RefreshLanguageButtonLabel();
            RefreshStartingSkillSlots();
        }

        private void HandleSlashSlotClicked()
        {
            // Bước 1: Mở popup chọn Thẻ Kỹ năng Chém khởi đầu và cập nhật lại MainMenu sau khi chọn
            _startingSkillPickerUI.OpenForSlash(_startingLoadout.SelectedSlashCard, chosenCard =>
            {
                _startingLoadout.SetSelectedSlashCard(chosenCard);
                RefreshStartingSkillSlots();
            });
        }

        private void HandleDrawSlotClicked()
        {
            // Bước 1: Mở popup chọn Thẻ Kỹ năng Vẽ khởi đầu và cập nhật lại MainMenu sau khi chọn
            _startingSkillPickerUI.OpenForDraw(_startingLoadout.SelectedDrawCard, chosenCard =>
            {
                _startingLoadout.SetSelectedDrawCard(chosenCard);
                RefreshStartingSkillSlots();
            });
        }

        private void HandleEncyclopediaClicked()
        {
            // Bước 1: Mở giao diện Tra cứu mặc định ở Tab "Thẻ"
            _encyclopediaUI.Open(EncyclopediaTabType.Cards);
        }

        private void HandleGuideClicked()
        {
            // Bước 1: Mở hộp thoại Hướng dẫn chơi game
            _guidePopupUI.Open();
        }

        private void HandleStartClicked()
        {
            // Bước 1: Kiểm tra tên scene hợp lệ rồi chuyển sang GameplayScene
            if (string.IsNullOrWhiteSpace(_gameplaySceneName))
            {
                Debug.LogError($"[{nameof(MainMenuController)}] Gameplay Scene Name đang bị bỏ trống trên {gameObject.name}.", this);
                return;
            }

            Time.timeScale = 1f;
            SceneManager.LoadScene(_gameplaySceneName);
        }

        private void HandleQuitClicked()
        {
            // Bước 1: Thoát trò chơi (hoặc dừng Play Mode nếu đang chạy trong Unity Editor)
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
