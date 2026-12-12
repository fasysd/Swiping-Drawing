using System.Collections.Generic;
using System.Text;
using Swiping.Buffs;
using Swiping.Core;
using Swiping.Core.Localization;
using Swiping.Player;
using Swiping.Skills;
using Swiping.Skills.Slash;
using Swiping.UI.Encyclopedia;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Swiping.UI
{
    public class PauseMenuUI : MonoBehaviour
    {
        [Header("Domain References")]
        [SerializeField] private MatchStateController _matchStateController;
        [SerializeField] private PlayerStats _playerStats;
        [SerializeField] private PlayerExperience _playerExperience;
        [SerializeField] private BuffDeckController _buffDeckController;
        [SerializeField] private DrawSkillExecutor _drawSkillExecutor;
        [SerializeField] private SlashSkillExecutor _slashSkillExecutor;
        [SerializeField] private BuffCardThemeSO _cardTheme;
        [SerializeField] private string _mainMenuSceneName = "MainMenuScene";

        [Header("UI Root & Controls")]
        [SerializeField] private GameObject _panelRoot;
        [SerializeField] private ScrollRect _contentScrollRect;
        [SerializeField] private RectTransform _contentRoot;
        [SerializeField] private Button _resumeButton;
        [SerializeField] private Button _restartButton;
        [SerializeField] private Button _quitToMenuButton;

        [Header("Stats Section")]
        [SerializeField] private Text _playerLevelText;
        [SerializeField] private Text _statsBreakdownText;

        [Header("Owned Cards Sections")]
        [SerializeField] private GameObject _noOwnedCardsLabel;
        [SerializeField] private GameObject _statSectionRoot;
        [SerializeField] private RectTransform _statCardsGrid;
        [SerializeField] private GameObject _slashSectionRoot;
        [SerializeField] private RectTransform _slashCardsGrid;
        [SerializeField] private GameObject _drawSectionRoot;
        [SerializeField] private RectTransform _drawCardsGrid;
        [SerializeField] private GameObject _utilitySectionRoot;
        [SerializeField] private RectTransform _utilityCardsGrid;
        [SerializeField] private CardDisplayView _cardPrefab;

        private readonly List<CardDisplayView> _spawnedCards = new List<CardDisplayView>();
        private readonly HashSet<BuffCardSO> _processedCards = new HashSet<BuffCardSO>();

        private void Awake()
        {
            // Bước 1: Kiểm tra đầy đủ tham chiếu hệ thống, giao diện và Prefab thẻ từ Inspector
            if (_matchStateController == null || _playerStats == null || _playerExperience == null
                || _buffDeckController == null || _drawSkillExecutor == null || _slashSkillExecutor == null
                || _cardTheme == null)
            {
                Debug.LogError($"[{nameof(PauseMenuUI)}] Thiếu tham chiếu domain hoặc BuffCardThemeSO trên {gameObject.name}. Hãy gán đầy đủ trong Inspector.", this);
                enabled = false;
                return;
            }

            if (_panelRoot == null || _contentScrollRect == null || _contentRoot == null
                || _resumeButton == null || _restartButton == null || _quitToMenuButton == null
                || _playerLevelText == null || _statsBreakdownText == null
                || _noOwnedCardsLabel == null
                || _statSectionRoot == null || _statCardsGrid == null
                || _slashSectionRoot == null || _slashCardsGrid == null
                || _drawSectionRoot == null || _drawCardsGrid == null
                || _utilitySectionRoot == null || _utilityCardsGrid == null
                || _cardPrefab == null)
            {
                Debug.LogError($"[{nameof(PauseMenuUI)}] Thiếu tham chiếu UI hoặc Prefab thẻ trên {gameObject.name}. Hãy gán đầy đủ trong Inspector.", this);
                enabled = false;
                return;
            }

            // Bước 2: Ẩn giao diện Tạm dừng khi mới bắt đầu trận đấu
            _panelRoot.SetActive(false);
        }

        private void OnEnable()
        {
            // Bước 1: Lắng nghe sự kiện đổi trạng thái trận đấu và 3 nút chức năng
            _matchStateController.OnStateChanged += HandleMatchStateChanged;
            _resumeButton.onClick.AddListener(HandleResumeClicked);
            _restartButton.onClick.AddListener(HandleRestartClicked);
            _quitToMenuButton.onClick.AddListener(HandleQuitToMenuClicked);

            HandleMatchStateChanged(_matchStateController.CurrentState);
        }

        private void OnDisable()
        {
            // Bước 1: Hủy đăng ký toàn bộ sự kiện khi tắt component
            if (_matchStateController != null)
            {
                _matchStateController.OnStateChanged -= HandleMatchStateChanged;
            }

            if (_resumeButton != null)
            {
                _resumeButton.onClick.RemoveListener(HandleResumeClicked);
            }

            if (_restartButton != null)
            {
                _restartButton.onClick.RemoveListener(HandleRestartClicked);
            }

            if (_quitToMenuButton != null)
            {
                _quitToMenuButton.onClick.RemoveListener(HandleQuitToMenuClicked);
            }
        }

        private void HandleMatchStateChanged(MatchState state)
        {
            // Bước 1: Chỉ hiển thị và cập nhật dữ liệu Tạm dừng khi trận đấu ở trạng thái Paused
            bool isPaused = state == MatchState.Paused;
            _panelRoot.SetActive(isPaused);

            if (isPaused)
            {
                RefreshContent();
            }
        }

        private void RefreshContent()
        {
            // Bước 1: Cập nhật thông tin cấp độ và bảng chỉ số chi tiết (Tổng = Gốc + Thẻ buff)
            RefreshStatsBreakdown();

            // Bước 2: Cập nhật danh sách các thẻ đã sở hữu theo 4 nhóm giống giao diện Tra cứu
            RefreshOwnedCards();

            // Bước 3: Tính lại toàn bộ kích thước bố cục và cuộn về đầu trang
            LayoutRebuilder.ForceRebuildLayoutImmediate(_statCardsGrid);
            LayoutRebuilder.ForceRebuildLayoutImmediate(_slashCardsGrid);
            LayoutRebuilder.ForceRebuildLayoutImmediate(_drawCardsGrid);
            LayoutRebuilder.ForceRebuildLayoutImmediate(_utilityCardsGrid);
            LayoutRebuilder.ForceRebuildLayoutImmediate(_contentRoot);
            _contentScrollRect.verticalNormalizedPosition = 1f;
        }

        private void RefreshStatsBreakdown()
        {
            // Bước 1: Hiển thị cấp độ hiện tại của nhân vật theo ngôn ngữ
            _playerLevelText.text = LocalizationService.Get(
                $"Current Level: Lv.{_playerExperience.Level}",
                $"Cấp độ hiện tại: Lv.{_playerExperience.Level}");

            // Bước 2: Xây dựng chuỗi chi tiết cho 11 chỉ số theo định dạng [Tổng] ([Gốc theo cấp] + [Cộng từ thẻ buff])
            StringBuilder sb = new StringBuilder();
            AppendStatLine(sb, LocalizationService.Get("Max HP", "Máu tối đa (Max HP)"), StatType.MaxHP, isPercent: false);
            AppendStatLine(sb, LocalizationService.Get("HP Regen / s", "Hồi máu / giây"), StatType.HPRegen, isPercent: false);
            AppendStatLine(sb, LocalizationService.Get("Armor", "Giáp (Armor)"), StatType.Armor, isPercent: false);
            AppendStatLine(sb, LocalizationService.Get("Move Speed", "Tốc độ di chuyển"), StatType.MoveSpeed, isPercent: false);
            AppendStatLine(sb, LocalizationService.Get("Attack (ATK)", "Tấn công (ATK)"), StatType.ATK, isPercent: false);
            AppendStatLine(sb, LocalizationService.Get("Crit Chance", "Tỉ lệ chí mạng"), StatType.CritChance, isPercent: true);
            AppendStatLine(sb, LocalizationService.Get("Crit Damage", "Sát thương chí mạng"), StatType.CritDamage, isPercent: true);
            AppendStatLine(sb, LocalizationService.Get("Max Ink", "Mực tối đa (Max Ink)"), StatType.MaxInk, isPercent: false);
            AppendStatLine(sb, LocalizationService.Get("Ink Regen / s", "Hồi mực / giây"), StatType.InkRegen, isPercent: false);
            AppendStatLine(sb, LocalizationService.Get("Skill Power", "Sức mạnh kỹ năng"), StatType.SkillPower, isPercent: true);
            AppendStatLine(sb, LocalizationService.Get("Cooldown Reduction (CDR)", "Giảm hồi chiêu (CDR)"), StatType.CooldownReduction, isPercent: true, appendNewLine: false);

            _statsBreakdownText.text = sb.ToString();
        }

        private void AppendStatLine(StringBuilder sb, string label, StatType statType, bool isPercent, bool appendNewLine = true)
        {
            // Bước 1: Lấy tổng chỉ số, chỉ số gốc theo cấp hiện tại và phần cộng thêm từ thẻ buff
            float total = _playerStats.GetStat(statType);
            float baseVal = _playerStats.GetBaseStatAtCurrentLevel(statType);
            float bonusVal = _playerStats.GetFlatBonus(statType);

            // Bước 2: Quy đổi sang đơn vị % nếu là chỉ số phần trăm và định dạng gọn gàng
            string suffix = isPercent ? "%" : string.Empty;
            float scale = isPercent ? 100f : 1f;

            string totalText = (total * scale).ToString("0.##") + suffix;
            string baseText = (baseVal * scale).ToString("0.##") + suffix;
            string bonusText = (bonusVal * scale).ToString("0.##") + suffix;

            sb.Append($"{label}: {totalText} ({baseText} + {bonusText})");
            if (appendNewLine)
            {
                sb.Append('\n');
            }
        }

        private void RefreshOwnedCards()
        {
            // Bước 1: Dọn sạch các thẻ hiển thị từ lần mở Tạm dừng trước
            ClearSpawnedCards();
            _processedCards.Clear();

            int statCount = 0;
            int slashCount = 0;
            int drawCount = 0;
            int utilityCount = 0;

            // Bước 2: Duyệt qua danh sách thẻ trong BuffDeckController và kiểm tra số lượng đang sở hữu
            IReadOnlyList<BuffCardSO> pool = _buffDeckController.CardPool;
            for (int i = 0; i < pool.Count; i++)
            {
                BuffCardSO card = pool[i];
                if (card == null || !_processedCards.Add(card))
                {
                    continue;
                }

                int ownedCount = GetOwnedCountForCard(card);
                if (ownedCount <= 0)
                {
                    continue;
                }

                RectTransform targetGrid = null;
                switch (card.VisualType)
                {
                    case BuffCardVisualType.Stat:
                        targetGrid = _statCardsGrid;
                        statCount++;
                        break;
                    case BuffCardVisualType.SlashSkill:
                        targetGrid = _slashCardsGrid;
                        slashCount++;
                        break;
                    case BuffCardVisualType.DrawSkill:
                        targetGrid = _drawCardsGrid;
                        drawCount++;
                        break;
                    case BuffCardVisualType.Utility:
                        targetGrid = _utilityCardsGrid;
                        utilityCount++;
                        break;
                }

                if (targetGrid != null)
                {
                    CardDisplayView view = Instantiate(_cardPrefab, targetGrid);
                    view.BindOwnedBuffCard(card, _cardTheme, ownedCount);
                    view.SetClickCallback(null);
                    view.SetSelectedHighlight(false);
                    _spawnedCards.Add(view);
                }
            }

            // Bước 3: Bật/tắt từng nhóm thẻ theo thực tế sở hữu và hiện thông báo nếu chưa có thẻ nào
            _statSectionRoot.SetActive(statCount > 0);
            _slashSectionRoot.SetActive(slashCount > 0);
            _drawSectionRoot.SetActive(drawCount > 0);
            _utilitySectionRoot.SetActive(utilityCount > 0);

            int totalOwned = statCount + slashCount + drawCount + utilityCount;
            _noOwnedCardsLabel.SetActive(totalOwned == 0);
        }

        private int GetOwnedCountForCard(BuffCardSO card)
        {
            // Bước 1: Thẻ kỹ năng lấy trực tiếp cấp độ hiện tại từ Executor (bao gồm cả thẻ khởi đầu Lv.1)
            if (card is SlashSkillBuffCardSO slashCard)
            {
                return slashCard.TargetSkill != null
                    ? _slashSkillExecutor.GetSkillCardCount(slashCard.TargetSkill)
                    : 0;
            }

            if (card is SkillBuffCardSO drawCard)
            {
                return drawCard.TargetSkill != null
                    ? _drawSkillExecutor.GetSkillCardCount(drawCard.TargetSkill)
                    : 0;
            }

            // Bước 2: Thẻ chỉ số và thẻ tiện ích lấy số lần đã chọn từ BuffDeckController
            return _buffDeckController.GetCollectedCardCount(card);
        }

        private void ClearSpawnedCards()
        {
            for (int i = 0; i < _spawnedCards.Count; i++)
            {
                if (_spawnedCards[i] != null)
                {
                    Destroy(_spawnedCards[i].gameObject);
                }
            }

            _spawnedCards.Clear();
        }

        private void HandleResumeClicked()
        {
            // Bước 1: Tiếp tục trận đấu
            _matchStateController.TogglePause();
        }

        private void HandleRestartClicked()
        {
            // Bước 1: Chơi lại trận đấu hiện tại từ đầu
            _matchStateController.RestartMatch();
        }

        private void HandleQuitToMenuClicked()
        {
            // Bước 1: Khôi phục Time.timeScale bình thường và quay về MainMenu
            if (string.IsNullOrWhiteSpace(_mainMenuSceneName))
            {
                Debug.LogError($"[{nameof(PauseMenuUI)}] Main Menu Scene Name đang bị bỏ trống trên {gameObject.name}.", this);
                return;
            }

            Time.timeScale = 1f;
            SceneManager.LoadScene(_mainMenuSceneName);
        }
    }
}
