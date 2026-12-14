using System.Collections.Generic;
using Swiping.Combat;
using UnityEngine;

namespace Swiping.Skills.Slash
{
    public class SoulHarvestZoneSkill : SlashSkillInstanceBase
    {
        private class ActiveHealingZone
        {
            public SlashSkillSubHitbox Hitbox;
            public float RemainingTime;
            public bool HasTriggered;
        }

        [Header("Sub-Hitbox Template")]
        [SerializeField] private SlashSkillSubHitbox _zoneTemplate;

        [Header("Trigger & Cooldown Settings")]
        [SerializeField] [Range(0f, 1f)] private float _spawnChance = 0.45f;
        [SerializeField] private float _deathWindow = 1f;
        [SerializeField] private float _baseSpawnCooldown = 10f;
        [SerializeField] private float _cooldownReductionPerLevel = 1.5f;
        [SerializeField] private float _minSpawnCooldown = 0.5f;

        [Header("Zone & Recovery Settings")]
        [SerializeField] private float _zoneDuration = 5f;
        [SerializeField] private float _despawnDelayAfterTrigger = 0.25f;
        [SerializeField] private float _baseHealPercent = 0.05f;
        [SerializeField] private float _healPercentPerLevel = 0.01f;
        [SerializeField] private float _baseShieldPercent = 0.05f;
        [SerializeField] private float _shieldPercentPerLevel = 0.01f;

        [Header("Skill Audio")]
        [SerializeField] private AudioClip _zoneSpawnClip;

        private readonly Dictionary<IDamageable, float> _trackedTargets = new Dictionary<IDamageable, float>();
        private readonly List<IDamageable> _expiredTargetsBuffer = new List<IDamageable>();
        private readonly List<ActiveHealingZone> _activeZones = new List<ActiveHealingZone>();
        private float _spawnCooldownTimer;

        public override float CooldownRemaining => _spawnCooldownTimer;
        public override float TotalCooldown => Mathf.Max(_minSpawnCooldown, _baseSpawnCooldown - (CurrentLevel - 1) * _cooldownReductionPerLevel);

        protected override void Awake()
        {
            base.Awake();
            if (!enabled)
            {
                return;
            }

            // Bước 1: Kiểm tra template vùng hồi máu bắt buộc từ Inspector
            if (_zoneTemplate == null)
            {
                Debug.LogError($"[{nameof(SoulHarvestZoneSkill)}] Thiếu _zoneTemplate trên {gameObject.name}. Hãy gán trong Inspector.", this);
                enabled = false;
                return;
            }
            _zoneTemplate.gameObject.SetActive(false);

            if (_zoneTemplate.gameObject.activeSelf)
            {
                Debug.LogWarning($"[{nameof(SoulHarvestZoneSkill)}] _zoneTemplate trên {gameObject.name} nên được tắt sẵn (Inactive) trong Prefab.", this);
            }
        }

        protected override void OnDestroy()
        {
            // Bước 1: Hủy đăng ký sự kiện OnDeath của toàn bộ mục tiêu đang theo dõi và sự kiện vùng hồi máu
            base.OnDestroy();

            foreach (KeyValuePair<IDamageable, float> pair in _trackedTargets)
            {
                if (pair.Key != null)
                {
                    pair.Key.OnDeath -= HandleTrackedTargetDied;
                }
            }

            _trackedTargets.Clear();

            for (int i = 0; i < _activeZones.Count; i++)
            {
                if (_activeZones[i].Hitbox != null)
                {
                    _activeZones[i].Hitbox.OnTargetEntered -= HandleZoneTargetEntered;
                }
            }

            _activeZones.Clear();
        }

        private void Update()
        {
            // Bước 1: Chỉ cập nhật bộ đếm khi trận đấu đang ở trạng thái Playing
            if (!IsMatchPlaying())
            {
                return;
            }

            if (_spawnCooldownTimer > 0f)
            {
                _spawnCooldownTimer = Mathf.Max(0f, _spawnCooldownTimer - Time.deltaTime);
            }

            // Bước 2: Dọn các mục tiêu đã quá cửa sổ 1s kể từ lúc bị chém trúng
            CleanupExpiredTrackedTargets();

            // Bước 3: Cập nhật thời gian tồn tại các vùng hồi máu và thu hồi về Pool khi hết hạn
            for (int i = _activeZones.Count - 1; i >= 0; i--)
            {
                ActiveHealingZone zone = _activeZones[i];
                zone.RemainingTime -= Time.deltaTime;
                if (zone.RemainingTime <= 0f)
                {
                    if (zone.Hitbox != null)
                    {
                        zone.Hitbox.OnTargetEntered -= HandleZoneTargetEntered;
                        ReturnSubHitbox(_zoneTemplate, zone.Hitbox);
                    }

                    _activeZones.RemoveAt(i);
                }
            }
        }

        protected override void HandleTargetHit(IDamageable target, Vector3 hitWorldPos, DamageResult result)
        {
            // Bước 1: Bỏ qua nếu không hợp lệ hoặc không phải mục tiêu địch
            if (!IsMatchPlaying() || !IsValidEnemyTarget(target))
            {
                return;
            }

            // Bước 2: Nếu mục tiêu chết ngay bởi nhát chém, gỡ khỏi danh sách theo dõi và thử tạo vùng hồi máu
            if (result.TargetKilled)
            {
                UntrackTarget(target);
                TrySpawnHealingZone(GetTargetPositionXZ(target, hitWorldPos));
                return;
            }

            // Bước 3: Lưu mục tiêu vào danh sách theo dõi nội bộ trong khoảng _deathWindow (1s)
            if (!target.IsDead)
            {
                if (!_trackedTargets.ContainsKey(target))
                {
                    target.OnDeath += HandleTrackedTargetDied;
                }

                _trackedTargets[target] = Time.time + _deathWindow;
            }
        }

        private void HandleTrackedTargetDied(IDamageable deadTarget)
        {
            // Bước 1: Hủy theo dõi mục tiêu vừa chết và thử tạo vùng hồi máu nếu còn trong cửa sổ thời gian
            if (deadTarget == null)
            {
                return;
            }

            bool withinWindow = _trackedTargets.TryGetValue(deadTarget, out float expireTime) && Time.time <= expireTime;
            UntrackTarget(deadTarget);

            if (withinWindow && IsMatchPlaying())
            {
                TrySpawnHealingZone(GetTargetPositionXZ(deadTarget, transform.position));
            }
        }

        private void TrySpawnHealingZone(Vector3 spawnPosXZ)
        {
            // Bước 1: Kiểm tra giãn cách hồi chiêu và xác suất 45%
            if (_spawnCooldownTimer > 0f || Random.value >= _spawnChance)
            {
                return;
            }

            // Bước 2: Lấy vùng hồi máu từ Pool tại vị trí mục tiêu bị tiêu diệt
            SlashSkillSubHitbox zoneHitbox = AcquireSubHitbox(_zoneTemplate, spawnPosXZ);
            if (zoneHitbox == null)
            {
                return;
            }

            zoneHitbox.OnTargetEntered += HandleZoneTargetEntered;
            _activeZones.Add(new ActiveHealingZone
            {
                Hitbox = zoneHitbox,
                RemainingTime = _zoneDuration,
                HasTriggered = false
            });

            // Bước 3: Đặt lại giãn cách tạo vùng: 10s (-1.5s/level)
            float cooldown = Mathf.Max(_minSpawnCooldown, _baseSpawnCooldown - (CurrentLevel - 1) * _cooldownReductionPerLevel);
            _spawnCooldownTimer = cooldown;

            PlaySkillSfx(_zoneSpawnClip, 0.95f, 0.95f, 1.05f, 0.15f);
        }

        private void HandleZoneTargetEntered(SlashSkillSubHitbox sourceHitbox, IDamageable enteredTarget, Collider other)
        {
            // Bước 1: Chỉ kích hoạt khi chính người chơi bước vào và còn sống
            if (!IsMatchPlaying() || !ReferenceEquals(enteredTarget, Context.PlayerHealth) || Context.PlayerHealth.IsDead)
            {
                return;
            }

            // Bước 2: Tìm vùng tương ứng và đảm bảo mỗi vùng chỉ kích hoạt đúng 1 lần
            for (int i = 0; i < _activeZones.Count; i++)
            {
                ActiveHealingZone zone = _activeZones[i];
                if (zone.Hitbox != sourceHitbox || zone.HasTriggered)
                {
                    continue;
                }

                zone.HasTriggered = true;

                // Bước 3: Hồi 5% (+1%/level) máu tối đa và cộng khiên 5% (+1%/level) máu tối đa
                int levelOffset = Mathf.Max(0, CurrentLevel - 1);
                float maxHp = Context.PlayerHealth.MaxHP;
                float healAmount = maxHp * (_baseHealPercent + levelOffset * _healPercentPerLevel);
                float shieldAmount = maxHp * (_baseShieldPercent + levelOffset * _shieldPercentPerLevel);

                Context.PlayerHealth.Heal(healAmount);
                Context.PlayerHealth.AddShield(shieldAmount);

                // Bước 4: Rút ngắn thời gian còn lại để vùng biến mất sau một khoảng delay ngắn
                zone.RemainingTime = Mathf.Min(zone.RemainingTime, _despawnDelayAfterTrigger);
                break;
            }
        }

        private void CleanupExpiredTrackedTargets()
        {
            if (_trackedTargets.Count == 0)
            {
                return;
            }

            _expiredTargetsBuffer.Clear();
            float now = Time.time;
            foreach (KeyValuePair<IDamageable, float> pair in _trackedTargets)
            {
                if (pair.Key == null || pair.Value < now)
                {
                    _expiredTargetsBuffer.Add(pair.Key);
                }
            }

            for (int i = 0; i < _expiredTargetsBuffer.Count; i++)
            {
                UntrackTarget(_expiredTargetsBuffer[i]);
            }
        }

        private void UntrackTarget(IDamageable target)
        {
            if (target != null)
            {
                target.OnDeath -= HandleTrackedTargetDied;
            }

            _trackedTargets.Remove(target);
        }
    }
}
