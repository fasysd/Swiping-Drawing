using System;
using Swiping.Audio;
using Swiping.Combat;
using Swiping.Core;
using Swiping.Player;
using UnityEngine;
using UnityEngine.UI;

namespace Swiping.Enemies
{
    public class EnemyController : MonoBehaviour, IDamageable, IStatusReceiver
    {
        [Header("References")]
        [SerializeField] private EnemyBaseStatsSO _baseStats;
        [SerializeField] private Collider _bodyCollider;
        [SerializeField] private SpriteRenderer _spriteRenderer;
        [SerializeField] private Transform _hpFillTransform;
        [SerializeField] private Text _worldInfoText;
        [SerializeField] private MatchStateController _matchStateController;
        [SerializeField] private PlayerHealthAndShield _targetPlayerHealth;
        [SerializeField] private PlayerExperience _playerExperience;

        [Header("Stats & Visual Settings")]
        [SerializeField] private int _level = 1;
        [SerializeField] private bool _isElite;
        [SerializeField] private float _knockbackDamping = 8f;
        [SerializeField] private float _destroyDelayOnDeath = 0.15f;
        [SerializeField] private Color _normalTint = Color.white;
        [SerializeField] private Color _eliteTint = new Color(1f, 0.85f, 0.35f, 1f);
        [SerializeField] private Color _hitFlashColor = new Color(1f, 0.35f, 0.35f, 1f);

        [Header("Floating Text")]
        [SerializeField] private float _textSpawnHeightOffset = 1.2f;
        [SerializeField] private float _pullTextCooldown = 0.6f;

        [Header("Audio")]
        [SerializeField] private AudioClip _deathClip;

        private EnemyComputedStats _computedStats;
        private float _currentHP;
        private float _stunTimer;
        private float _slowTimer;
        private float _hitFlashTimer;
        private float _pullTextTimer;

        public int CurrentLevel => _level;
        public bool IsDead { get; private set; }
        public bool IsElite => _isElite;
        public bool IsStunned => _stunTimer > 0f;
        public float SlowRatio { get; private set; }
        public bool IsAttacking { get; private set; }
        public Vector3 KnockbackVelocity { get; private set; }
        public float MoveSpeed => _computedStats.MoveSpeed;
        public float CurrentATK => _computedStats.ATK;
        public Transform TargetTransform => _targetPlayerHealth != null ? _targetPlayerHealth.transform : null;
        public MatchStateController MatchStateController => _matchStateController;

        public event Action<EnemyController> OnEnemyDied;
        public event Action<IDamageable> OnDeath;
        public event Action<DamageResult> OnDamaged;

        private void Awake()
        {
            // Bước 1: Kiểm tra các tham chiếu nội bộ Prefab bắt buộc từ Inspector
            if (_baseStats == null || _bodyCollider == null)
            {
                Debug.LogError($"[{nameof(EnemyController)}] Thiếu _baseStats hoặc _bodyCollider trên {gameObject.name}. Hãy gán đầy đủ trong Inspector.", this);
                enabled = false;
                return;
            }

            // Bước 2: Tính toán chỉ số quái theo cấp độ và khởi tạo máu đầy
            RecalculateStats();
        }

        private void Start()
        {
            // Bước 1: Kiểm tra các tham chiếu Scene (có thể được gán sẵn trong Inspector hoặc truyền qua InitializeRuntimeDependencies)
            if (_matchStateController == null || _targetPlayerHealth == null || _playerExperience == null)
            {
                Debug.LogError($"[{nameof(EnemyController)}] Thiếu tham chiếu Scene (_matchStateController, _targetPlayerHealth hoặc _playerExperience) trên {gameObject.name}. Hãy gán trong Inspector hoặc gọi InitializeRuntimeDependencies.", this);
                enabled = false;
            }
        }

        public void InitializeRuntimeDependencies(
            MatchStateController matchStateController,
            PlayerHealthAndShield targetPlayerHealth,
            PlayerExperience playerExperience,
            int level,
            bool isElite)
        {
            // Bước 1: Nhận tham chiếu hệ thống từ Spawner bên ngoài và đặt lại toàn bộ trạng thái khi lấy từ Pool
            _matchStateController = matchStateController;
            _targetPlayerHealth = targetPlayerHealth;
            _playerExperience = playerExperience;
            _level = Mathf.Max(1, level);
            _isElite = isElite;

            ResetTransientStatesForPool();
            RecalculateStats();
        }

        public void PrepareForPoolReturn()
        {
            // Bước 1: Dọn sạch trạng thái chiến đấu/di chuyển trước khi trả về Pool (không kích hoạt HandleDeath hay thưởng EXP/Kill)
            ResetTransientStatesForPool();
        }

        private void ResetTransientStatesForPool()
        {
            _stunTimer = 0f;
            _slowTimer = 0f;
            SlowRatio = 0f;
            _hitFlashTimer = 0f;
            _pullTextTimer = 0f;
            IsAttacking = false;
            KnockbackVelocity = Vector3.zero;
            if (_bodyCollider != null)
            {
                _bodyCollider.enabled = true;
            }
        }

        private void RecalculateStats()
        {
            _level = Mathf.Max(1, _level);
            _computedStats = CombatFormula.CalculateEnemyStats(_baseStats.BaseHP, _baseStats.BaseATK, _baseStats.BaseArmor, _baseStats.MoveSpeed, _level);
            _currentHP = _computedStats.MaxHP;
            IsDead = false;
            UpdateVisuals();
        }

        private void Update()
        {
            // Bước 1: Cập nhật bộ đếm hiệu ứng khống chế và nháy màu trúng đòn khi đang Playing
            if (_matchStateController.CurrentState != MatchState.Playing || IsDead)
            {
                return;
            }

            if (_stunTimer > 0f)
            {
                _stunTimer = Mathf.Max(0f, _stunTimer - Time.deltaTime);
            }

            if (_slowTimer > 0f)
            {
                _slowTimer = Mathf.Max(0f, _slowTimer - Time.deltaTime);
                if (_slowTimer <= 0f)
                {
                    SlowRatio = 0f;
                }
            }

            if (_hitFlashTimer > 0f)
            {
                _hitFlashTimer = Mathf.Max(0f, _hitFlashTimer - Time.deltaTime);
            }

            if (_pullTextTimer > 0f)
            {
                _pullTextTimer = Mathf.Max(0f, _pullTextTimer - Time.deltaTime);
            }

            if (KnockbackVelocity.sqrMagnitude > 0.001f)
            {
                KnockbackVelocity = Vector3.MoveTowards(KnockbackVelocity, Vector3.zero, _knockbackDamping * Time.deltaTime);
            }
            else
            {
                KnockbackVelocity = Vector3.zero;
            }

            UpdateVisuals();
        }

        public void SetAttacking(bool isAttacking)
        {
            // Bước 1: Đánh dấu trạng thái đang thực hiện đòn đánh để tạm khóa di chuyển
            IsAttacking = isAttacking;
        }

        public DamageResult TakeDamage(DamagePayload payload)
        {
            // Bước 1: Bỏ qua nếu quái đã chết
            if (IsDead)
            {
                return default;
            }

            // Bước 2: Tính giảm sát thương theo Giáp quái và chênh lệch cấp độ
            float drEnemy = CombatFormula.CalculateDamageReduction(
                _computedStats.Armor,
                payload.AttackerLevel,
                _level,
                payload.ArmorPenetrationRatio);

            float finalDamage = CombatFormula.CalculateSlashDamage(payload.RawDamage, 1f, drEnemy);
            _currentHP = Mathf.Max(0f, _currentHP - finalDamage);
            _hitFlashTimer = 0.12f;

            // Bước 2.1: Yêu cầu TextValueManager hiển thị lượng sát thương thực tế mà quái nhận vào
            if (finalDamage > 0f)
            {
                TextValueManager.Instance.ShowEnemyDamageReceived(
                    finalDamage,
                    GetTextSpawnPosition(),
                    payload.IsCritical);
            }

            bool killed = _currentHP <= 0f;
            if (killed)
            {
                HandleDeath();
            }

            UpdateVisuals();

            DamageResult result = new DamageResult
            {
                FinalDamage = finalDamage,
                ShieldAbsorbed = 0f,
                HealthLost = finalDamage,
                TargetKilled = killed
            };

            if (finalDamage > 0f)
            {
                OnDamaged?.Invoke(result);
            }

            return result;
        }

        public void ApplyKnockback(Vector3 directionXZ, float force)
        {
            // Bước 1: Cộng dồn vận tốc đẩy lùi trên mặt phẳng XZ
            if (IsDead || force <= 0f)
            {
                return;
            }

            Vector3 flatDir = new Vector3(directionXZ.x, 0f, directionXZ.z).normalized;
            KnockbackVelocity += flatDir * force;

            // Bước 2: Hiển thị hiệu ứng Đẩy lùi tại vị trí quái
            TextValueManager.Instance.ShowStatusKnockback(GetTextSpawnPosition());
        }

        public void ApplyStun(float duration, bool resetTimer = false)
        {
            // Bước 1: Ghi nhận hoặc đặt lại thời gian làm choáng
            if (IsDead || duration <= 0f)
            {
                return;
            }

            bool isNewStun = _stunTimer <= 0f;
            _stunTimer = resetTimer ? duration : Mathf.Max(_stunTimer, duration);
            if (isNewStun)
            {
                TextValueManager.Instance.ShowStatusStun(GetTextSpawnPosition());
            }
        }

        public void ApplySlow(float slowRatio, float duration)
        {
            // Bước 1: Ghi nhận tỉ lệ và thời gian làm chậm
            if (IsDead || duration <= 0f)
            {
                return;
            }

            float clampedRatio = Mathf.Clamp01(slowRatio);
            bool shouldShowText = _slowTimer <= 0f || clampedRatio > SlowRatio + 0.01f;
            SlowRatio = Mathf.Max(SlowRatio, clampedRatio);
            _slowTimer = Mathf.Max(_slowTimer, duration);

            if (shouldShowText)
            {
                TextValueManager.Instance.ShowStatusSlow(GetTextSpawnPosition(), clampedRatio);
            }
        }

        public void ApplyPull(Vector3 targetCenterXZ, float pullSpeed, float deltaTime)
        {
            // Bước 1: Kéo quái về tâm vùng hút trên mặt phẳng XZ
            if (IsDead || pullSpeed <= 0f)
            {
                return;
            }

            Vector3 targetPos = new Vector3(targetCenterXZ.x, transform.position.y, targetCenterXZ.z);
            transform.position = Vector3.MoveTowards(transform.position, targetPos, pullSpeed * deltaTime);

            // Bước 2: Hiển thị chữ Hút theo nhịp cooldown để tránh spam mỗi frame
            if (_pullTextTimer <= 0f)
            {
                _pullTextTimer = _pullTextCooldown;
                TextValueManager.Instance.ShowStatusPull(GetTextSpawnPosition());
            }
        }

        private Vector3 GetTextSpawnPosition()
        {
            return transform.position + Vector3.up * _textSpawnHeightOffset;
        }

        private void HandleDeath()
        {
            // Bước 1: Tắt collider, thưởng EXP và báo kill lên MatchStateController
            IsDead = true;
            IsAttacking = false;
            _bodyCollider.enabled = false;

            float expReward = CombatFormula.CalculateEnemyExpReward(_level, _isElite);
            _playerExperience.AddExp(expReward);
            _matchStateController.RegisterEnemyKill();
            OnEnemyDied?.Invoke(this);
            OnDeath?.Invoke(this);

            if (GameAudioManager.Instance != null)
            {
                GameAudioManager.Instance.PlaySfx(_deathClip, 0.65f, 0.92f, 1.08f, 0.08f);
            }

            // Bước 2: Hủy GameObject sau độ trễ ngắn
            Destroy(gameObject, _destroyDelayOnDeath);
        }

        private void UpdateVisuals()
        {
            if (_spriteRenderer != null)
            {
                if (IsDead)
                {
                    _spriteRenderer.color = new Color(0.4f, 0.4f, 0.4f, 0.4f);
                }
                else if (_hitFlashTimer > 0f)
                {
                    _spriteRenderer.color = _hitFlashColor;
                }
                else
                {
                    _spriteRenderer.color = _isElite ? _eliteTint : _normalTint;
                }
            }

            if (_hpFillTransform != null)
            {
                float ratio = _computedStats.MaxHP > 0f ? Mathf.Clamp01(_currentHP / _computedStats.MaxHP) : 0f;
                Vector3 scale = _hpFillTransform.localScale;
                scale.x = ratio;
                _hpFillTransform.localScale = scale;
            }

            if (_worldInfoText != null)
            {
                string eliteTag = _isElite ? " [ELITE]" : "";
                string statusTag = "";
                if (IsStunned) statusTag += " [STUN]";
                if (_slowTimer > 0f) statusTag += $" [SLOW {SlowRatio * 100f:F0}%]";
                _worldInfoText.text = $"Lv.{_level}{eliteTag} {_currentHP:F0}/{_computedStats.MaxHP:F0}{statusTag}";
            }
        }
    }
}
