using System.Collections.Generic;
using Swiping.Buffs;
using Swiping.Core;
using Swiping.Enemies;
using Swiping.Player;
using UnityEngine;

namespace Swiping.Audio
{
    public class GameAudioManager : MonoBehaviour
    {
        public static GameAudioManager Instance { get; private set; }

        [Header("BGM & Ambient Clips")]
        [SerializeField] private AudioClip _bgmDay;
        [SerializeField] private AudioClip _bgmNight;
        [SerializeField] private AudioClip _bgmBoss;
        [SerializeField] private AudioClip _ambientNightWind;

        [Header("Match Jingles & Global Alerts")]
        [SerializeField] private AudioClip _jingleLevelUp;
        [SerializeField] private AudioClip _jingleGameOver;
        [SerializeField] private AudioClip _jingleBossDefeated;
        [SerializeField] private AudioClip _alertBossSpawn;
        [SerializeField] private AudioClip _alertPendingBuff;
        [SerializeField] private AudioClip _uiPause;
        [SerializeField] private AudioClip _uiUnpause;

        [Header("Audio Sources")]
        [SerializeField] private AudioSource _bgmSourceA;
        [SerializeField] private AudioSource _bgmSourceB;
        [SerializeField] private AudioSource _ambientSource;
        [SerializeField] private AudioSource _sfxSource;

        [Header("Domain Observers")]
        [SerializeField] private MatchStateController _matchStateController;
        [SerializeField] private DayNightCycleManager _dayNightCycleManager;
        [SerializeField] private PlayerExperience _playerExperience;
        [SerializeField] private EnemySpawner _enemySpawner;
        [SerializeField] private BuffDeckController _buffDeckController;

        [Header("Volume Settings")]
        [SerializeField] [Range(0f, 1f)] private float _masterVolume = 1f;
        [SerializeField] [Range(0f, 1f)] private float _bgmVolume = 0.42f;
        [SerializeField] [Range(0f, 1f)] private float _ambientNightVolume = 0.25f;
        [SerializeField] [Range(0f, 1f)] private float _sfxVolume = 0.85f;
        [SerializeField] [Range(0.1f, 1f)] private float _pausedBgmMultiplier = 0.45f;

        [Header("Fade Settings")]
        [SerializeField] private float _bgmCrossfadeDuration = 1.6f;

        private readonly Dictionary<AudioClip, float> _lastPlayedUnscaledTime = new Dictionary<AudioClip, float>();

        private AudioSource _activeBgmSource;
        private AudioSource _fadingOutBgmSource;
        private float _crossfadeProgress = 1f;
        private float _bgmDuckFactor = 1f;
        private float _targetBgmDuckFactor = 1f;
        private MatchState _lastMatchState = MatchState.Playing;

        public float SfxVolumeMultiplier => _sfxVolume * _masterVolume;

        private void Awake()
        {
            // Bước 1: Thiết lập Singleton cho GameAudioManager (chỉ quản lý BGM, Ambient và Jingle toàn trận)
            if (Instance != null && Instance != this)
            {
                Debug.LogError($"[{nameof(GameAudioManager)}] Phát hiện nhiều hơn 1 GameAudioManager trong scene trên {gameObject.name}.", this);
                enabled = false;
                return;
            }

            Instance = this;

            // Bước 2: Kiểm tra đầy đủ các AudioSource bắt buộc từ Inspector
            if (_bgmSourceA == null || _bgmSourceB == null || _ambientSource == null || _sfxSource == null)
            {
                Debug.LogError($"[{nameof(GameAudioManager)}] Thiếu tham chiếu AudioSource trên {gameObject.name}. Hãy gán đầy đủ trong Inspector.", this);
                enabled = false;
                return;
            }

            // Bước 3: Khởi tạo trạng thái ban đầu cho các kênh BGM và Ambient
            _activeBgmSource = _bgmSourceA;
            _fadingOutBgmSource = _bgmSourceB;
            _activeBgmSource.loop = true;
            _fadingOutBgmSource.loop = true;
            _activeBgmSource.volume = 0f;
            _fadingOutBgmSource.volume = 0f;

            _ambientSource.loop = true;
            _ambientSource.clip = _ambientNightWind;
            _ambientSource.volume = 0f;
        }

        private void OnEnable()
        {
            // Bước 1: Đăng ký các sự kiện cấp trận đấu để đổi BGM, gió đêm và phát Jingle toàn cục
            if (_matchStateController != null)
            {
                _matchStateController.OnStateChanged += HandleMatchStateChanged;
                _lastMatchState = _matchStateController.CurrentState;
            }

            if (_dayNightCycleManager != null)
            {
                _dayNightCycleManager.OnDayNightChanged += HandleDayNightChanged;
                _dayNightCycleManager.OnNightFactorChanged += HandleNightFactorChanged;
            }

            if (_playerExperience != null)
            {
                _playerExperience.OnLevelUp += HandlePlayerLevelUp;
            }

            if (_enemySpawner != null)
            {
                _enemySpawner.OnBossSpawned += HandleBossSpawned;
                _enemySpawner.OnBossDefeated += HandleBossDefeated;
            }

            if (_buffDeckController != null)
            {
                _buffDeckController.OnPendingPicksAlertStateChanged += HandlePendingAlertChanged;
            }
        }

        private void OnDisable()
        {
            // Bước 1: Hủy đăng ký toàn bộ sự kiện khi tắt GameAudioManager
            if (_matchStateController != null) _matchStateController.OnStateChanged -= HandleMatchStateChanged;
            if (_dayNightCycleManager != null)
            {
                _dayNightCycleManager.OnDayNightChanged -= HandleDayNightChanged;
                _dayNightCycleManager.OnNightFactorChanged -= HandleNightFactorChanged;
            }
            if (_playerExperience != null) _playerExperience.OnLevelUp -= HandlePlayerLevelUp;
            if (_enemySpawner != null)
            {
                _enemySpawner.OnBossSpawned -= HandleBossSpawned;
                _enemySpawner.OnBossDefeated -= HandleBossDefeated;
            }
            if (_buffDeckController != null) _buffDeckController.OnPendingPicksAlertStateChanged -= HandlePendingAlertChanged;
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        private void Start()
        {
            // Bước 1: Bắt đầu phát nhạc nền ban ngày và chuẩn bị gió đêm
            RefreshTargetBgm(immediate: false);

            if (_ambientSource.clip != null)
            {
                _ambientSource.Play();
                float nightFactor = _dayNightCycleManager != null ? _dayNightCycleManager.NightFactor : 0f;
                HandleNightFactorChanged(nightFactor);
            }
        }

        private void Update()
        {
            // Bước 1: Dùng Time.unscaledDeltaTime để crossfade BGM và ducking mượt ngay cả khi Time.timeScale = 0
            float dt = Time.unscaledDeltaTime;
            _bgmDuckFactor = Mathf.MoveTowards(_bgmDuckFactor, _targetBgmDuckFactor, dt * 3f);
            UpdateBgmCrossfade(dt);
        }

        public void PlaySfx(
            AudioClip clip,
            float volumeScale = 1f,
            float pitchMin = 1f,
            float pitchMax = 1f,
            float minInterval = 0.05f)
        {
            // Bước 1: Phát SFX tách rời đối tượng (dùng cho Jingle toàn trận hoặc âm thanh tử vong của quái sắp Destroy)
            LocalAudioUtility.TryPlayThrottled(_sfxSource, clip, _lastPlayedUnscaledTime, minInterval, volumeScale, pitchMin, pitchMax);
        }

        private void HandleMatchStateChanged(MatchState newState)
        {
            // Bước 1: Phát SFX Pause/Unpause, GameOver và điều chỉnh độ nhỏ BGM (ducking)
            if (newState == MatchState.GameOver)
            {
                _targetBgmDuckFactor = 0f;
                PlaySfx(_jingleGameOver, 1f, 1f, 1f, 0f);
            }
            else if (newState == MatchState.Paused || newState == MatchState.BuffSelection)
            {
                _targetBgmDuckFactor = _pausedBgmMultiplier;
                if (_lastMatchState == MatchState.Playing)
                {
                    PlaySfx(_uiPause, 0.8f, 1f, 1f, 0.1f);
                }
            }
            else if (newState == MatchState.Playing)
            {
                _targetBgmDuckFactor = 1f;
                if (_lastMatchState == MatchState.Paused || _lastMatchState == MatchState.BuffSelection)
                {
                    PlaySfx(_uiUnpause, 0.8f, 1f, 1f, 0.1f);
                }
            }

            _lastMatchState = newState;
        }

        private void HandleDayNightChanged(bool isNight)
        {
            // Bước 1: Chuyển nhạc nền Ngày <-> Đêm (nếu hiện không có Boss đang chiến đấu)
            RefreshTargetBgm(immediate: false);
        }

        private void HandleNightFactorChanged(float nightFactor)
        {
            // Bước 1: Tăng/giảm âm lượng gió đêm Ambient mượt mà theo tiến độ chuyển Ngày <-> Đêm
            if (_ambientSource != null)
            {
                _ambientSource.volume = Mathf.Clamp01(nightFactor) * _ambientNightVolume * _masterVolume;
            }
        }

        private void HandlePlayerLevelUp(int newLevel)
        {
            PlaySfx(_jingleLevelUp, 0.95f, 1f, 1f, 0.2f);
        }

        private void HandleBossSpawned(EnemyController boss)
        {
            PlaySfx(_alertBossSpawn, 1f, 1f, 1f, 0.3f);
            RefreshTargetBgm(immediate: false);
        }

        private void HandleBossDefeated(EnemyController boss)
        {
            PlaySfx(_jingleBossDefeated, 1f, 1f, 1f, 0.2f);
            RefreshTargetBgm(immediate: false);
        }

        private void HandlePendingAlertChanged(bool isAlertActive)
        {
            if (isAlertActive)
            {
                PlaySfx(_alertPendingBuff, 0.85f, 1f, 1f, 0.5f);
            }
        }

        private void RefreshTargetBgm(bool immediate)
        {
            // Bước 1: Ưu tiên BGM Boss > BGM Đêm > BGM Ngày
            AudioClip desiredClip = _bgmDay;
            if (_enemySpawner != null && _enemySpawner.ActiveBossCount > 0 && _bgmBoss != null)
            {
                desiredClip = _bgmBoss;
            }
            else if (_dayNightCycleManager != null && _dayNightCycleManager.IsNight && _bgmNight != null)
            {
                desiredClip = _bgmNight;
            }

            if (desiredClip == null || (_activeBgmSource.clip == desiredClip && _activeBgmSource.isPlaying))
            {
                return;
            }

            // Bước 2: Đảo 2 kênh BGM để crossfade mượt mà
            AudioSource previous = _activeBgmSource;
            _activeBgmSource = _fadingOutBgmSource;
            _fadingOutBgmSource = previous;

            _activeBgmSource.clip = desiredClip;
            _activeBgmSource.Play();

            if (immediate || _bgmCrossfadeDuration <= 0.01f)
            {
                _crossfadeProgress = 1f;
                _fadingOutBgmSource.Stop();
                _fadingOutBgmSource.volume = 0f;
            }
            else
            {
                _crossfadeProgress = 0f;
            }
        }

        private void UpdateBgmCrossfade(float dt)
        {
            float targetVol = _bgmVolume * _masterVolume * _bgmDuckFactor;
            if (_crossfadeProgress < 1f)
            {
                _crossfadeProgress = Mathf.Clamp01(_crossfadeProgress + dt / Mathf.Max(0.05f, _bgmCrossfadeDuration));
                _activeBgmSource.volume = Mathf.Lerp(0f, targetVol, _crossfadeProgress);
                _fadingOutBgmSource.volume = Mathf.Lerp(targetVol, 0f, _crossfadeProgress);

                if (_crossfadeProgress >= 1f && _fadingOutBgmSource.isPlaying)
                {
                    _fadingOutBgmSource.Stop();
                }
            }
            else if (_activeBgmSource.isPlaying)
            {
                _activeBgmSource.volume = targetVol;
            }
        }
    }
}
