using System;
using System.Collections;
using Swiping.Combat;
using Swiping.Core;
using Swiping.Player;
using UnityEngine;
using UnityEngine.UI;

namespace Swiping.Enemies
{
    public class DummyEnemy : MonoBehaviour, IDamageable, IStatusReceiver
    {
        [Header("References")]
        [SerializeField] private EnemyBaseStatsSO _baseStats;
        [SerializeField] private Rigidbody _rb;
        [SerializeField] private Collider _bodyCollider;
        [SerializeField] private SpriteRenderer _spriteRenderer;
        [SerializeField] private Transform _hpFillTransform;
        [SerializeField] private Text _worldInfoText;
        [SerializeField] private PlayerHealthAndShield _playerHealth;
        [SerializeField] private PlayerExperience _playerExperience;
        [SerializeField] private MatchStateController _matchStateController;

        [Header("Test Configuration")]
        [SerializeField] private int _level = 1;
        [SerializeField] private bool _isElite;
        [SerializeField] private bool _autoRespawnWhenDead = true;
        [SerializeField] private float _respawnDelay = 1.5f;
        [SerializeField] private float _knockbackDamping = 8f;

        [Header("Floating Text")]
        [SerializeField] private float _textSpawnHeightOffset = 1.2f;
        [SerializeField] private float _pullTextCooldown = 0.6f;

        [Header("Visual Colors")]
        [SerializeField] private Color _normalColor = new Color(0.85f, 0.72f, 0.55f, 1f);
        [SerializeField] private Color _eliteColor = new Color(1f, 0.75f, 0.2f, 1f);
        [SerializeField] private Color _hitFlashColor = new Color(1f, 0.35f, 0.35f, 1f);

        private EnemyComputedStats _computedStats;
        private float _currentHP;
        private Vector3 _knockbackVelocity;
        private float _stunTimer;
        private float _slowTimer;
        private float _slowRatio;
        private float _hitFlashTimer;
        private float _pullTextTimer;
        private Coroutine _respawnCoroutine;

        public int CurrentLevel => _level;
        public bool IsDead { get; private set; }
        public bool IsElite => _isElite;
        public bool IsStunned => _stunTimer > 0f;

        public event Action<IDamageable> OnDeath;

        private void Awake()
        {
            // Bước 1: Kiểm tra các tham chiếu bắt buộc từ Inspector
            if (_baseStats == null || _rb == null || _bodyCollider == null || _playerHealth == null || _playerExperience == null || _matchStateController == null)
            {
                Debug.LogError($"[{nameof(DummyEnemy)}] Thiếu tham chiếu bắt buộc trên {gameObject.name}. Hãy gán đầy đủ trong Inspector.", this);
                enabled = false;
                return;
            }

            // Bước 2: Cảnh báo nếu Rigidbody không đúng cấu hình Top-Down XZ
            if (_rb.useGravity)
            {
                Debug.LogWarning($"[{nameof(DummyEnemy)}] Use Gravity trên Rigidbody của {gameObject.name} nên tắt cho game Top-Down XZ.", this);
            }

            // Bước 3: Tính chỉ số ban đầu theo Level và hồi đầy HP
            _level = Mathf.Max(1, _level);
            RecalculateStats(restoreFullHp: true);
        }

        private void Update()
        {
            // Bước 1: Cập nhật bộ đếm trạng thái Stun, Slow và nháy màu trúng đòn khi đang Playing
            if (_matchStateController.CurrentState != MatchState.Playing)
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
                    _slowRatio = 0f;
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

            UpdateVisuals();
        }

        private void FixedUpdate()
        {
            // Bước 1: Áp dụng và làm suy giảm vận tốc đẩy lùi trên mặt phẳng XZ
            if (_matchStateController.CurrentState != MatchState.Playing || IsDead)
            {
                _rb.linearVelocity = Vector3.zero;
                return;
            }

            if (_knockbackVelocity.sqrMagnitude > 0.001f)
            {
                _rb.linearVelocity = new Vector3(_knockbackVelocity.x, 0f, _knockbackVelocity.z);
                _knockbackVelocity = Vector3.MoveTowards(_knockbackVelocity, Vector3.zero, _knockbackDamping * Time.fixedDeltaTime);
            }
            else
            {
                _knockbackVelocity = Vector3.zero;
                _rb.linearVelocity = Vector3.zero;
            }
        }

        public DamageResult TakeDamage(DamagePayload payload)
        {
            // Bước 1: Bỏ qua nếu Dummy đang ở trạng thái chết
            if (IsDead)
            {
                return default;
            }

            // Bước 2: Tính tỉ lệ giảm sát thương theo Giáp của Dummy và chênh lệch cấp độ
            float drEnemy = CombatFormula.CalculateDamageReduction(
                _computedStats.Armor,
                payload.AttackerLevel,
                _level,
                payload.ArmorPenetrationRatio);

            float finalDamage = CombatFormula.CalculateSlashDamage(payload.RawDamage, 1f, drEnemy);
            _currentHP = Mathf.Max(0f, _currentHP - finalDamage);
            _hitFlashTimer = 0.12f;

            // Bước 2.1: Yêu cầu TextValueManager hiển thị lượng sát thương thực tế mà Enemy nhận vào
            if (finalDamage > 0f)
            {
                TextValueManager.Instance.Show(
                    TextValueType.EnemyDamageReceived,
                    finalDamage,
                    GetTextSpawnPosition(),
                    payload.IsCritical);
            }

            Debug.Log($"[DummyEnemy] Hit! Raw={payload.RawDamage:F1}, DR={drEnemy * 100f:F1}%, Final={finalDamage:F1}, Crit={payload.IsCritical}, HP={_currentHP:F1}/{_computedStats.MaxHP:F1}", this);

            // Bước 3: Kiểm tra kết liễu, cộng EXP cho Player và đăng ký Kill
            bool killed = _currentHP <= 0f;
            if (killed)
            {
                HandleDeath();
            }

            UpdateVisuals();

            return new DamageResult
            {
                FinalDamage = finalDamage,
                ShieldAbsorbed = 0f,
                HealthLost = finalDamage,
                TargetKilled = killed
            };
        }

        public void ApplyKnockback(Vector3 directionXZ, float force)
        {
            // Bước 1: Áp dụng lực đẩy lùi trên mặt phẳng XZ
            if (IsDead || force <= 0f)
            {
                return;
            }

            Vector3 flatDir = new Vector3(directionXZ.x, 0f, directionXZ.z).normalized;
            _knockbackVelocity += flatDir * force;

            // Bước 2: Hiển thị hiệu ứng Đẩy lùi tại vị trí Dummy
            TextValueManager.Instance.ShowText(TextValueType.StatusKnockback, "Đẩy lùi", GetTextSpawnPosition());
        }

        public void ApplyStun(float duration, bool resetTimer = false)
        {
            // Bước 1: Ghi nhận hoặc đặt lại thời gian bị làm choáng
            if (IsDead || duration <= 0f)
            {
                return;
            }

            bool isNewStun = _stunTimer <= 0f;
            _stunTimer = resetTimer ? duration : Mathf.Max(_stunTimer, duration);
            if (isNewStun)
            {
                TextValueManager.Instance.ShowText(TextValueType.StatusStun, "Choáng", GetTextSpawnPosition());
            }

            UpdateVisuals();
        }

        public void ApplySlow(float slowRatio, float duration)
        {
            // Bước 1: Ghi nhận tỉ lệ và thời gian làm chậm
            if (IsDead || duration <= 0f)
            {
                return;
            }

            float clampedRatio = Mathf.Clamp01(slowRatio);
            bool shouldShowText = _slowTimer <= 0f || clampedRatio > _slowRatio + 0.01f;
            _slowRatio = Mathf.Max(_slowRatio, clampedRatio);
            _slowTimer = Mathf.Max(_slowTimer, duration);

            if (shouldShowText)
            {
                TextValueManager.Instance.ShowText(
                    TextValueType.StatusSlow,
                    $"Làm chậm -{Mathf.RoundToInt(clampedRatio * 100f)}%",
                    GetTextSpawnPosition());
            }

            UpdateVisuals();
        }

        public void ApplyPull(Vector3 targetCenterXZ, float pullSpeed, float deltaTime)
        {
            // Bước 1: Kéo Dummy từ từ về tâm vùng hút trên mặt phẳng XZ
            if (IsDead || pullSpeed <= 0f)
            {
                return;
            }

            Vector3 targetPos = new Vector3(targetCenterXZ.x, transform.position.y, targetCenterXZ.z);
            Vector3 nextPos = Vector3.MoveTowards(transform.position, targetPos, pullSpeed * deltaTime);
            _rb.MovePosition(nextPos);

            // Bước 2: Hiển thị chữ Hút theo nhịp cooldown để tránh spam mỗi frame
            if (_pullTextTimer <= 0f)
            {
                _pullTextTimer = _pullTextCooldown;
                TextValueManager.Instance.ShowText(TextValueType.StatusPull, "Hút", GetTextSpawnPosition());
            }
        }

        private Vector3 GetTextSpawnPosition()
        {
            return transform.position + Vector3.up * _textSpawnHeightOffset;
        }

        private void HandleDeath()
        {
            // Bước 1: Đánh dấu tử vong và tắt collider tạm thời
            IsDead = true;
            _bodyCollider.enabled = false;
            _knockbackVelocity = Vector3.zero;
            _stunTimer = 0f;
            _slowTimer = 0f;
            _slowRatio = 0f;

            // Bước 2: Thưởng EXP cho Player và ghi nhận lượt tiêu diệt
            float expReward = CombatFormula.CalculateEnemyExpReward(_level, _isElite);
            _playerExperience.AddExp(expReward);
            _matchStateController.RegisterEnemyKill();
            OnDeath?.Invoke(this);

            Debug.Log($"[DummyEnemy] Died (Lv.{_level}, Elite={_isElite}). Granted {expReward:F1} EXP.", this);

            // Bước 3: Tự động hồi sinh sau độ trễ ngắn nếu bật chế độ bao cát liên hoàn
            if (_autoRespawnWhenDead)
            {
                if (_respawnCoroutine != null)
                {
                    StopCoroutine(_respawnCoroutine);
                }

                _respawnCoroutine = StartCoroutine(RespawnRoutine());
            }
        }

        private IEnumerator RespawnRoutine()
        {
            // Bước 1: Đợi hết thời gian trễ rồi hồi sinh bao cát tại chỗ
            yield return new WaitForSeconds(_respawnDelay);
            RestoreFullHPInternal();
            _respawnCoroutine = null;
        }

        private void RecalculateStats(bool restoreFullHp)
        {
            // Bước 1: Tính lại MaxHP, ATK, Armor theo cấp độ hiện tại
            _computedStats = CombatFormula.CalculateEnemyStats(
                _baseStats.BaseHP,
                _baseStats.BaseATK,
                _baseStats.BaseArmor,
                _baseStats.MoveSpeed,
                _level);

            if (restoreFullHp)
            {
                RestoreFullHPInternal();
            }
            else
            {
                _currentHP = Mathf.Min(_currentHP, _computedStats.MaxHP);
                UpdateVisuals();
            }
        }

        private void RestoreFullHPInternal()
        {
            // Bước 1: Hồi đầy HP, xóa trạng thái bất lợi và bật lại collider
            IsDead = false;
            _currentHP = _computedStats.MaxHP;
            _stunTimer = 0f;
            _slowTimer = 0f;
            _slowRatio = 0f;
            _knockbackVelocity = Vector3.zero;
            _bodyCollider.enabled = true;
            UpdateVisuals();
        }

        private void UpdateVisuals()
        {
            // Bước 1: Cập nhật màu sắc sprite theo trạng thái bị đánh / Tinh nhuệ / Tử vong
            if (_spriteRenderer != null)
            {
                if (IsDead)
                {
                    _spriteRenderer.color = new Color(0.4f, 0.4f, 0.4f, 0.5f);
                }
                else if (_hitFlashTimer > 0f)
                {
                    _spriteRenderer.color = _hitFlashColor;
                }
                else
                {
                    _spriteRenderer.color = _isElite ? _eliteColor : _normalColor;
                }
            }

            // Bước 2: Cập nhật thanh máu World Space
            if (_hpFillTransform != null)
            {
                float ratio = _computedStats.MaxHP > 0f ? Mathf.Clamp01(_currentHP / _computedStats.MaxHP) : 0f;
                Vector3 scale = _hpFillTransform.localScale;
                scale.x = ratio;
                _hpFillTransform.localScale = scale;
            }

            // Bước 3: Cập nhật nhãn thông tin Lv, HP, Armor và hiệu ứng khống chế (STUN / SLOW)
            if (_worldInfoText != null)
            {
                string eliteTag = _isElite ? " [ELITE]" : "";
                string statusTag = "";
                if (_stunTimer > 0f)
                {
                    statusTag += " [STUN]";
                }

                if (_slowTimer > 0f)
                {
                    statusTag += $" [SLOW {_slowRatio * 100f:F0}%]";
                }

                _worldInfoText.text = $"Lv.{_level}{eliteTag}\nHP: {_currentHP:F0}/{_computedStats.MaxHP:F0} | ARM: {_computedStats.Armor:F0}{statusTag}";
            }
        }

        #region Bộ Test [ContextMenu] Theo TDD

        [ContextMenu("Test/Attack Player Once")]
        private void ContextAttackPlayerOnce()
        {
            if (!Application.isPlaying)
            {
                Debug.LogWarning("[DummyEnemy] Vui lòng chạy Play Mode để test ContextMenu.");
                return;
            }

            DamagePayload payload = new DamagePayload
            {
                RawDamage = _computedStats.ATK,
                AttackerLevel = _level,
                IsCritical = false,
                ArmorPenetrationRatio = 0f
            };
            DamageResult result = _playerHealth.TakeDamage(payload);
            Debug.Log($"[DummyEnemy Test] Attacked Player: Damage={result.FinalDamage:F1}, ShieldAbsorbed={result.ShieldAbsorbed:F1}, HPLost={result.HealthLost:F1}", this);
        }

        [ContextMenu("Test/Attack Player x5 (Burst)")]
        private void ContextAttackPlayerBurst5()
        {
            if (!Application.isPlaying)
            {
                Debug.LogWarning("[DummyEnemy] Vui lòng chạy Play Mode để test ContextMenu.");
                return;
            }

            for (int i = 0; i < 5; i++)
            {
                ContextAttackPlayerOnce();
            }
        }

        [ContextMenu("Test/Deal Lethal Damage to Player")]
        private void ContextDealLethalDamageToPlayer()
        {
            if (!Application.isPlaying)
            {
                Debug.LogWarning("[DummyEnemy] Vui lòng chạy Play Mode để test ContextMenu.");
                return;
            }

            DamagePayload lethalPayload = new DamagePayload
            {
                RawDamage = 999999f,
                AttackerLevel = _level,
                IsCritical = false,
                ArmorPenetrationRatio = 1f
            };
            _playerHealth.TakeDamage(lethalPayload);
        }

        [ContextMenu("Test/Strip Player Shield")]
        private void ContextStripPlayerShield()
        {
            if (!Application.isPlaying)
            {
                Debug.LogWarning("[DummyEnemy] Vui lòng chạy Play Mode để test ContextMenu.");
                return;
            }

            _playerHealth.StripAllShield();
            Debug.Log("[DummyEnemy Test] Stripped all Player Shield.", this);
        }

        [ContextMenu("Test/Level +1")]
        private void ContextLevelPlusOne()
        {
            _level = Mathf.Max(1, _level + 1);
            RecalculateStats(restoreFullHp: true);
        }

        [ContextMenu("Test/Level +10")]
        private void ContextLevelPlusTen()
        {
            _level = Mathf.Max(1, _level + 10);
            RecalculateStats(restoreFullHp: true);
        }

        [ContextMenu("Test/Level -10")]
        private void ContextLevelMinusTen()
        {
            _level = Mathf.Max(1, _level - 10);
            RecalculateStats(restoreFullHp: true);
        }

        [ContextMenu("Test/Reset Level to 1")]
        private void ContextResetLevelToOne()
        {
            _level = 1;
            RecalculateStats(restoreFullHp: true);
        }

        [ContextMenu("Test/Toggle Normal - Elite")]
        private void ContextToggleElite()
        {
            _isElite = !_isElite;
            UpdateVisuals();
        }

        [ContextMenu("Test/Kill Dummy (Grant EXP)")]
        private void ContextKillDummy()
        {
            if (!Application.isPlaying)
            {
                Debug.LogWarning("[DummyEnemy] Vui lòng chạy Play Mode để test ContextMenu.");
                return;
            }

            if (!IsDead)
            {
                _currentHP = 0f;
                HandleDeath();
                UpdateVisuals();
            }
        }

        [ContextMenu("Test/Restore Full HP")]
        private void ContextRestoreFullHP()
        {
            if (_respawnCoroutine != null)
            {
                StopCoroutine(_respawnCoroutine);
                _respawnCoroutine = null;
            }

            RecalculateStats(restoreFullHp: true);
        }

        #endregion
    }
}
