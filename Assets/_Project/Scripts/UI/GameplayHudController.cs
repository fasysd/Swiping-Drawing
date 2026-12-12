using System.Collections;
using System.Collections.Generic;
using Swiping.Buffs;
using Swiping.Core;
using Swiping.Core.Localization;
using Swiping.Drawing;
using Swiping.Player;
using Swiping.Skills;
using Swiping.Skills.Slash;
using UnityEngine;
using UnityEngine.UI;

namespace Swiping.UI
{
    public class GameplayHudController : MonoBehaviour
    {
        [Header("Domain References")]
        [SerializeField] private MatchStateController _matchStateController;
        [SerializeField] private PlayerStats _playerStats;
        [SerializeField] private PlayerHealthAndShield _playerHealth;
        [SerializeField] private PlayerInk _playerInk;
        [SerializeField] private PlayerExperience _playerExperience;
        [SerializeField] private DrawSkillExecutor _skillExecutor;
        [SerializeField] private SlashSkillExecutor _slashSkillExecutor;
        [SerializeField] private BuffDeckController _buffDeckController;
        [SerializeField] private DrawingController _drawingController;

        [Header("HP & Shield UI")]
        [SerializeField] private Image _hpFillImage;
        [SerializeField] private Image _shieldFillImage;

        [Header("Ink UI")]
        [SerializeField] private Image _inkFillImage;
        [SerializeField] private Color _defaultColorInkFill;
        [SerializeField] private Color _changingColorInkFill;

        [Header("EXP & Level UI")]
        [SerializeField] private Image _expFillImage;

        [Header("Match Stats & Feedback")]
        [SerializeField] private Text _matchInfoText;
        [SerializeField] private Text _playerStatsSummaryText;

        [Header("Pending Buffs Button")]
        [SerializeField] private Button _openBuffButton;
        [SerializeField] private Image _openBuffButtonImage;
        [SerializeField] private Text _pendingPicksText;

        [Header("Pause Panel")]
        [SerializeField] private Button _pauseButton;
        [SerializeField] private GameObject _pausePanel;
        [SerializeField] private Button _resumeButton;
        [SerializeField] private Button _pauseRestartButton;

        [Header("Alert Colors")]
        [SerializeField] private Color _normalPendingColor = new Color(0.2f, 0.45f, 0.75f, 0.95f);
        [SerializeField] private Color _alertPendingColorA = new Color(0.95f, 0.55f, 0.1f, 1f);
        [SerializeField] private Color _alertPendingColorB = new Color(1f, 0.25f, 0.2f, 1f);

        private Coroutine _alertBlinkCoroutine;

        private float _cachedHp;
        private float _cachedMaxHp = 100f;
        private float _cachedShield;

        private void Awake()
        {
            // Bước 1: Kiểm tra các tham chiếu hệ thống và UI bắt buộc từ Inspector
            if (_matchStateController == null || _playerStats == null || _playerHealth == null || _playerInk == null
                || _playerExperience == null || _skillExecutor == null || _slashSkillExecutor == null || _buffDeckController == null)
            {
                Debug.LogError($"[{nameof(GameplayHudController)}] Thiếu tham chiếu domain trên {gameObject.name}. Hãy gán đầy đủ trong Inspector.", this);
                enabled = false;
                return;
            }

            if (_hpFillImage == null || _shieldFillImage == null
                || _inkFillImage == null
                || _expFillImage == null
                || _openBuffButton == null || _pendingPicksText == null)
            {
                Debug.LogError($"[{nameof(GameplayHudController)}] Thiếu tham chiếu thành phần UI trên {gameObject.name}. Hãy gán đầy đủ trong Inspector.", this);
                enabled = false;
                return;
            }

            if (_pausePanel != null)
            {
                _pausePanel.SetActive(false);
            }
        }

        private void OnEnable()
        {
            // Bước 1: Đăng ký toàn bộ sự kiện theo mô hình Event-Driven
            _playerHealth.OnHealthChanged += HandleHealthChanged;
            _playerHealth.OnShieldChanged += HandleShieldChanged;
            _playerInk.OnInkChanged += HandleInkChanged;
            _playerExperience.OnExpChanged += HandleExpChanged;
            _playerStats.OnStatsChanged += HandleStatsChanged;
            _buffDeckController.OnPendingPicksChanged += HandlePendingPicksChanged;
            _buffDeckController.OnPendingPicksAlertStateChanged += HandlePendingAlertChanged;
            _matchStateController.OnStateChanged += HandleMatchStateChanged;
            _matchStateController.OnMatchStatsChanged += HandleMatchStatsChanged;

            _openBuffButton.onClick.AddListener(HandleOpenBuffButtonClicked);

            if (_pauseButton != null)
            {
                _pauseButton.onClick.AddListener(HandlePauseButtonClicked);
            }

            if (_resumeButton != null)
            {
                _resumeButton.onClick.AddListener(HandleResumeClicked);
            }

            if (_pauseRestartButton != null)
            {
                _pauseRestartButton.onClick.AddListener(HandleRestartClicked);
            }

            // Bước 2: Đồng bộ trạng thái hiện tại ngay khi bật HUD
            HandleHealthChanged(_playerHealth.CurrentHP, _playerHealth.MaxHP);
            HandleShieldChanged(_playerHealth.CurrentShield);
            HandleInkChanged(_playerInk.CurrentInk, _playerInk.MaxInk, _playerInk.IsRegenPaused);
            HandleExpChanged(_playerExperience.CurrentEXP, _playerExperience.ExpToNextLevel, _playerExperience.Level);
            HandleStatsChanged();
            HandlePendingPicksChanged(_buffDeckController.PendingPicks, _buffDeckController.IsPendingAlertActive);
            HandleMatchStatsChanged(_matchStateController.ElapsedMatchTime, _matchStateController.TotalKills);
            HandleMatchStateChanged(_matchStateController.CurrentState);
        }

        private void OnDisable()
        {
            // Bước 1: Hủy toàn bộ đăng ký sự kiện để tránh rò rỉ tham chiếu
            if (_playerHealth != null)
            {
                _playerHealth.OnHealthChanged -= HandleHealthChanged;
                _playerHealth.OnShieldChanged -= HandleShieldChanged;
            }

            if (_playerInk != null)
            {
                _playerInk.OnInkChanged -= HandleInkChanged;
            }

            if (_playerExperience != null)
            {
                _playerExperience.OnExpChanged -= HandleExpChanged;
            }

            if (_playerStats != null)
            {
                _playerStats.OnStatsChanged -= HandleStatsChanged;
            }

            if (_buffDeckController != null)
            {
                _buffDeckController.OnPendingPicksChanged -= HandlePendingPicksChanged;
                _buffDeckController.OnPendingPicksAlertStateChanged -= HandlePendingAlertChanged;
            }

            if (_matchStateController != null)
            {
                _matchStateController.OnStateChanged -= HandleMatchStateChanged;
                _matchStateController.OnMatchStatsChanged -= HandleMatchStatsChanged;
            }

            if (_openBuffButton != null)
            {
                _openBuffButton.onClick.RemoveListener(HandleOpenBuffButtonClicked);
            }

            if (_pauseButton != null)
            {
                _pauseButton.onClick.RemoveListener(HandlePauseButtonClicked);
            }

            if (_resumeButton != null)
            {
                _resumeButton.onClick.RemoveListener(HandleResumeClicked);
            }

            if (_pauseRestartButton != null)
            {
                _pauseRestartButton.onClick.RemoveListener(HandleRestartClicked);
            }

            StopAlertBlink();
        }

        private void HandleHealthChanged(float currentHp, float maxHp)
        {
            _cachedHp = currentHp;
            _cachedMaxHp = Mathf.Max(1f, maxHp);
            RefreshHealthAndShieldBar();
        }

        private void HandleShieldChanged(float currentShield)
        {
            _cachedShield = currentShield;
            RefreshHealthAndShieldBar();
        }

        private void RefreshHealthAndShieldBar()
        {
            _hpFillImage.fillAmount = Mathf.Clamp01(_cachedHp / _cachedMaxHp);
            _shieldFillImage.fillAmount = Mathf.Clamp01(_cachedShield / _cachedMaxHp);
        }

        private void HandleInkChanged(float currentInk, float maxInk, bool isPaused)
        {
            float safeMax = Mathf.Max(1f, maxInk);
            _inkFillImage.transform.localScale = new Vector3(Mathf.Clamp01(currentInk / safeMax), _inkFillImage.transform.localScale.y, _inkFillImage.transform.localScale.z);

            if (isPaused)
                //_inkPausedBadge.SetActive(isPaused);
                _inkFillImage.color = _changingColorInkFill;
            else
                _inkFillImage.color = _defaultColorInkFill;
        }

        private void HandleExpChanged(float currentExp, int expToNext, int level)
        {
            float safeNext = Mathf.Max(1, expToNext);
            _expFillImage.fillAmount = Mathf.Clamp01(currentExp / safeNext);
        }

        private void HandleStatsChanged()
        {
            if (_playerStatsSummaryText == null)
            {
                return;
            }

            _playerStatsSummaryText.text =
                $"ATK: {_playerStats.ATK:F1} | ARM: {_playerStats.Armor:F0} | SPD: {_playerStats.MoveSpeedPixels:F0}px\n" +
                $"Crit: {_playerStats.CritChance * 100f:F1}% (x{_playerStats.CritDamage * 100f:F0}%) | SkillPwr: {_playerStats.SkillPower * 100f:F0}% | CDR: {_playerStats.CooldownReduction * 100f:F0}%";
        }

        private void HandleMatchStatsChanged(float elapsedSeconds, int kills)
        {
            if (_matchInfoText == null)
            {
                return;
            }

            int mins = Mathf.FloorToInt(elapsedSeconds / 60f);
            int secs = Mathf.FloorToInt(elapsedSeconds % 60f);
            _matchInfoText.text = LocalizationService.Get(
                $"Time: {mins:00}:{secs:00}   |   Level: {_playerExperience.Level}   |   Kills: {kills}",
                $"Thời gian: {mins:00}:{secs:00}   |   Cấp độ: {_playerExperience.Level}   |   Tiêu diệt: {kills}");
        }

        private void HandlePendingPicksChanged(int pendingPicks, bool isAlert)
        {
            _openBuffButton.interactable = pendingPicks >= 1;
            _pendingPicksText.text = pendingPicks >= 1
                ? LocalizationService.Get($"Select Buff ({pendingPicks}) [Tab/E]", $"Chọn Thẻ Buff ({pendingPicks}) [Tab/E]")
                : LocalizationService.Get("No Buff Picks (0)", "Chưa có lượt Buff (0)");

            if (!isAlert && _openBuffButtonImage != null)
            {
                _openBuffButtonImage.color = _normalPendingColor;
            }
        }

        private void HandlePendingAlertChanged(bool isAlert)
        {
            // Bước 1: Bật/tắt hiệu ứng nhấp nháy nổi bật khi PendingPicks >= 5
            if (isAlert)
            {
                if (_alertBlinkCoroutine == null)
                {
                    _alertBlinkCoroutine = StartCoroutine(AlertBlinkRoutine());
                }
            }
            else
            {
                StopAlertBlink();
                if (_openBuffButtonImage != null)
                {
                    _openBuffButtonImage.color = _normalPendingColor;
                }
            }
        }

        private void HandleMatchStateChanged(MatchState state)
        {
            if (_pausePanel != null)
            {
                _pausePanel.SetActive(state == MatchState.Paused);
            }
        }

        private void HandleOpenBuffButtonClicked()
        {
            _buffDeckController.OpenBuffSelection(forced: false);
        }

        private void HandlePauseButtonClicked()
        {
            _matchStateController.TogglePause();
        }

        private void HandleResumeClicked()
        {
            _matchStateController.TogglePause();
        }

        private void HandleRestartClicked()
        {
            _matchStateController.RestartMatch();
        }

        private IEnumerator AlertBlinkRoutine()
        {
            while (true)
            {
                float pulse = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 8f);
                if (_openBuffButtonImage != null)
                {
                    _openBuffButtonImage.color = Color.Lerp(_alertPendingColorA, _alertPendingColorB, pulse);
                }

                yield return null;
            }
        }

        private void StopAlertBlink()
        {
            if (_alertBlinkCoroutine != null)
            {
                StopCoroutine(_alertBlinkCoroutine);
                _alertBlinkCoroutine = null;
            }
        }
    }
}
