using System;
using System.Collections.Generic;
using Swiping.Audio;
using Swiping.Combat;
using Swiping.Core;
using UnityEngine;

namespace Swiping.Player
{
    public class PlayerHealthAndShield : MonoBehaviour, IDamageable
    {
        [Header("References")]
        [SerializeField] private PlayerStats _stats;
        [SerializeField] private PlayerExperience _experience;
        [SerializeField] private MatchStateController _matchStateController;

        [Header("Floating Text")]
        [SerializeField] private float _textSpawnHeightOffset = 1.2f;

        [Header("Audio")]
        [SerializeField] private AudioSource _audioSource;
        [SerializeField] private AudioClip _playerHitClip;
        [SerializeField] private AudioClip _shieldBlockClip;
        [SerializeField] private AudioClip _shieldGainClip;
        [SerializeField] private AudioClip _healClip;

        private readonly Dictionary<AudioClip, float> _lastPlayedSfxTimes = new Dictionary<AudioClip, float>();

        public float CurrentHP { get; private set; }
        public float CurrentShield { get; private set; }
        public float MaxHP => _stats != null ? _stats.MaxHP : 100f;
        public int CurrentLevel => _experience != null ? _experience.Level : 1;
        public bool IsDead { get; private set; }

        public event Action<float, float> OnHealthChanged;
        public event Action<float> OnShieldChanged;
        public event Action OnPlayerDied;
        public event Action<IDamageable> OnDeath;

        private void Awake()
        {
            // Bước 1: Kiểm tra các tham chiếu bắt buộc từ Inspector
            if (_stats == null || _experience == null || _matchStateController == null || _audioSource == null)
            {
                Debug.LogError($"[{nameof(PlayerHealthAndShield)}] Thiếu tham chiếu (_stats, _experience, _matchStateController hoặc _audioSource) trên {gameObject.name}. Hãy gán đầy đủ trong Inspector.", this);
                enabled = false;
                return;
            }

            // Bước 2: Khởi tạo máu đầy và bể Khiên ban đầu bằng 0
            IsDead = false;
            CurrentHP = _stats.MaxHP;
            CurrentShield = 0f;
        }

        private void OnEnable()
        {
            // Bước 1: Theo dõi thay đổi chỉ số MaxHP để kẹp lại lượng máu hiện tại
            if (_stats != null)
            {
                _stats.OnStatsChanged += HandleStatsChanged;
            }
        }

        private void OnDisable()
        {
            // Bước 1: Hủy lắng nghe sự kiện khi tắt component
            if (_stats != null)
            {
                _stats.OnStatsChanged -= HandleStatsChanged;
            }
        }

        private void Start()
        {
            // Bước 1: Đồng bộ thanh HP và Khiên ban đầu cho HUD
            OnHealthChanged?.Invoke(CurrentHP, MaxHP);
            OnShieldChanged?.Invoke(CurrentShield);
        }

        private void Update()
        {
            // Bước 1: Chỉ hồi máu mỗi giây khi đang ở trạng thái Playing và chưa tử vong
            if (IsDead || _matchStateController.CurrentState != MatchState.Playing)
            {
                return;
            }

            if (CurrentHP < MaxHP && _stats.HPRegen > 0f)
            {
                CurrentHP = Mathf.Min(MaxHP, CurrentHP + _stats.HPRegen * Time.deltaTime);
                OnHealthChanged?.Invoke(CurrentHP, MaxHP);
            }
        }

        public DamageResult TakeDamage(DamagePayload payload)
        {
            // Bước 1: Bỏ qua nếu nhân vật đã tử vong
            if (IsDead)
            {
                return default;
            }

            // Bước 2: Tính tỉ lệ giảm sát thương theo Giáp nhân vật và chênh lệch cấp độ
            float drPlayer = CombatFormula.CalculateDamageReduction(
                _stats.Armor,
                payload.AttackerLevel,
                _experience.Level,
                payload.ArmorPenetrationRatio);

            float damageTaken = CombatFormula.CalculateEnemyDamageToPlayer(payload.RawDamage, drPlayer);

            // Bước 3: Trừ vào bể Khiên chung trước, phần sát thương dư mới trừ vào HP và hiển thị TextValue tương ứng
            float absorbed = Mathf.Min(CurrentShield, damageTaken);
            if (absorbed > 0f)
            {
                CurrentShield -= absorbed;
                OnShieldChanged?.Invoke(CurrentShield);
                TextValueManager.Instance.ShowShieldDamageBlocked(absorbed, GetTextSpawnPosition());
                LocalAudioUtility.TryPlayThrottled(_audioSource, _shieldBlockClip, _lastPlayedSfxTimes, 0.1f, 0.85f, 0.95f, 1.05f);
            }

            float overflow = damageTaken - absorbed;
            if (overflow > 0f)
            {
                CurrentHP = Mathf.Max(0f, CurrentHP - overflow);
                OnHealthChanged?.Invoke(CurrentHP, MaxHP);
                TextValueManager.Instance.ShowCharacterDamageReceived(overflow, GetTextSpawnPosition(), payload.IsCritical);
                LocalAudioUtility.TryPlayThrottled(_audioSource, _playerHitClip, _lastPlayedSfxTimes, 0.12f, 0.85f, 0.95f, 1.05f);
            }

            // Bước 4: Kiểm tra điều kiện Game Over nếu máu chạm 0
            bool killed = CurrentHP <= 0f;
            if (killed)
            {
                IsDead = true;
                OnPlayerDied?.Invoke();
                OnDeath?.Invoke(this);
                _matchStateController.SetGameOver();
            }

            return new DamageResult
            {
                FinalDamage = damageTaken,
                ShieldAbsorbed = absorbed,
                HealthLost = overflow,
                TargetKilled = killed
            };
        }

        public void AddShield(float amount)
        {
            // Bước 1: Cộng dồn trực tiếp vào bể Khiên dùng chung (tồn tại vĩnh viễn đến khi vỡ/tước)
            if (IsDead || amount <= 0f)
            {
                return;
            }

            CurrentShield += amount;
            OnShieldChanged?.Invoke(CurrentShield);
            LocalAudioUtility.TryPlayThrottled(_audioSource, _shieldGainClip, _lastPlayedSfxTimes, 0.15f, 0.75f, 0.95f, 1.05f);
        }

        public void StripAllShield()
        {
            // Bước 1: Tước bỏ toàn bộ bể Khiên hiện tại (dùng cho hiệu ứng phá khiên / Dummy test)
            if (CurrentShield <= 0f)
            {
                return;
            }

            CurrentShield = 0f;
            OnShieldChanged?.Invoke(CurrentShield);
        }

        public void Heal(float amount)
        {
            // Bước 1: Hồi máu, giới hạn trong MaxHP và hiển thị lượng máu thực tế đã hồi
            if (IsDead || amount <= 0f)
            {
                return;
            }

            float previousHP = CurrentHP;
            CurrentHP = Mathf.Min(MaxHP, CurrentHP + amount);
            float actualHeal = CurrentHP - previousHP;

            OnHealthChanged?.Invoke(CurrentHP, MaxHP);
            if (actualHeal > 0f)
            {
                TextValueManager.Instance.ShowCharacterHeal(actualHeal, GetTextSpawnPosition());
                LocalAudioUtility.TryPlayThrottled(_audioSource, _healClip, _lastPlayedSfxTimes, 0.2f, 0.75f, 0.95f, 1.05f);
            }
        }

        private Vector3 GetTextSpawnPosition()
        {
            return transform.position + Vector3.up * _textSpawnHeightOffset;
        }

        private void HandleStatsChanged()
        {
            // Bước 1: Đảm bảo CurrentHP không vượt quá MaxHP mới và cập nhật UI
            CurrentHP = Mathf.Min(CurrentHP, MaxHP);
            OnHealthChanged?.Invoke(CurrentHP, MaxHP);
        }
    }
}
