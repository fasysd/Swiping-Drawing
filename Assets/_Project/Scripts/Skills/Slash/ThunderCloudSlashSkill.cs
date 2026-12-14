using System.Collections.Generic;
using Swiping.Combat;
using UnityEngine;

namespace Swiping.Skills.Slash
{
    public class ThunderCloudSlashSkill : SlashSkillInstanceBase
    {
        private class ActiveCloud
        {
            public ThunderCloudSubHitbox Hitbox;
            public float Elapsed;
            public float NextTickTime;
            public int ExecutedTicks;
        }

        [Header("Sub-Hitbox Template")]
        [SerializeField] private ThunderCloudSubHitbox _cloudTemplate;

        [Header("General Settings")]
        [SerializeField] [Range(0f, 1f)] private float _triggerChance = 0.15f;
        [SerializeField] private float _spawnCooldown = 0.5f;
        [SerializeField] private float _moveSpeed = 4.5f;
        [SerializeField] private float _initialDelay = 0.3f;
        [SerializeField] private float _tickInterval = 0.2f;

        [Header("Level 1-4 Settings")]
        [SerializeField] private float _baseDuration = 2.1f;
        [SerializeField] private int _baseMaxTicks = 7;
        [SerializeField] private float _baseDamageCoeff = 0.50f;
        [SerializeField] private float _damageCoeffPerLevel = 0.20f;

        [Header("Level 5 Evolution Settings")]
        [SerializeField] private float _level5Duration = 4.2f;
        [SerializeField] private int _level5MaxTicks = 17;
        [SerializeField] private float _level5DamageCoeff = 0.50f;

        [Header("Skill Audio")]
        [SerializeField] private AudioClip _thunderTickClip;

        private readonly List<ActiveCloud> _activeClouds = new List<ActiveCloud>();
        private readonly List<IDamageable> _detectSnapshot = new List<IDamageable>();
        private readonly List<IDamageable> _damageSnapshot = new List<IDamageable>();
        private float _spawnCooldownTimer;

        public override float CooldownRemaining => _spawnCooldownTimer;
        public override float TotalCooldown => _spawnCooldown;

        protected override void Awake()
        {
            base.Awake();
            if (!enabled)
            {
                return;
            }

            // Bước 1: Kiểm tra template đám mây bắt buộc từ Inspector
            if (_cloudTemplate == null)
            {
                Debug.LogError($"[{nameof(ThunderCloudSlashSkill)}] Thiếu _cloudTemplate trên {gameObject.name}. Hãy gán trong Inspector.", this);
                enabled = false;
                return;
            }
            _cloudTemplate.gameObject.SetActive(false);

            if (_cloudTemplate.gameObject.activeSelf)
            {
                Debug.LogWarning($"[{nameof(ThunderCloudSlashSkill)}] _cloudTemplate trên {gameObject.name} nên được tắt sẵn (Inactive) trong Prefab.", this);
            }
        }

        protected override void HandleTargetHit(IDamageable target, Vector3 hitWorldPos, DamageResult result)
        {
            // Bước 1: Kiểm tra trạng thái hợp lệ, giãn cách tạo đám mây và xác suất 15%
            if (!IsMatchPlaying() || !IsValidEnemyTarget(target))
            {
                return;
            }

            if (_spawnCooldownTimer > 0f || Random.value >= _triggerChance)
            {
                return;
            }

            Vector3 spawnPosXZ = GetTargetPositionXZ(target, hitWorldPos);
            ThunderCloudSubHitbox cloudHitbox = AcquireSubHitbox(_cloudTemplate, spawnPosXZ);
            if (cloudHitbox == null)
            {
                return;
            }

            // Bước 2: Kích hoạt lại 2 vùng va chạm con nếu đám mây vừa được lấy ra từ Pool
            cloudHitbox.PrepareForReuse();

            _spawnCooldownTimer = _spawnCooldown;
            _activeClouds.Add(new ActiveCloud
            {
                Hitbox = cloudHitbox,
                Elapsed = 0f,
                NextTickTime = _initialDelay,
                ExecutedTicks = 0
            });
        }

        private void Update()
        {
            // Bước 1: Chỉ cập nhật khi trận đấu đang ở trạng thái Playing
            if (!IsMatchPlaying())
            {
                return;
            }

            if (_spawnCooldownTimer > 0f)
            {
                _spawnCooldownTimer = Mathf.Max(0f, _spawnCooldownTimer - Time.deltaTime);
            }

            // Bước 2: Xác định thông số theo cấp độ (Cấp 5 đổi sang bộ logic tiến hóa riêng)
            bool isLevel5 = CurrentLevel >= 5;
            float duration = isLevel5 ? _level5Duration : _baseDuration;
            int maxTicks = isLevel5 ? _level5MaxTicks : _baseMaxTicks;
            float coeff = isLevel5
                ? _level5DamageCoeff
                : _baseDamageCoeff + Mathf.Max(0, CurrentLevel - 1) * _damageCoeffPerLevel;

            // Bước 3: Cập nhật di chuyển đuổi mục tiêu gần nhất và gây sát thương theo nhịp cho từng đám mây
            for (int i = _activeClouds.Count - 1; i >= 0; i--)
            {
                ActiveCloud cloud = _activeClouds[i];
                if (cloud.Hitbox == null)
                {
                    _activeClouds.RemoveAt(i);
                    continue;
                }

                MoveCloudTowardNearestTarget(cloud.Hitbox);

                cloud.Elapsed += Time.deltaTime;
                while (cloud.ExecutedTicks < maxTicks && cloud.Elapsed >= cloud.NextTickTime)
                {
                    ExecuteCloudTick(cloud.Hitbox, coeff);
                    cloud.ExecutedTicks++;
                    cloud.NextTickTime += _tickInterval;
                }

                if (cloud.Elapsed >= duration)
                {
                    cloud.Hitbox.DeactivateAndFlush();
                    ReturnSubHitbox(_cloudTemplate, cloud.Hitbox);
                    _activeClouds.RemoveAt(i);
                }
            }
        }

        private void MoveCloudTowardNearestTarget(ThunderCloudSubHitbox cloudHitbox)
        {
            // Bước 1: Tìm mục tiêu còn sống gần nhất trong vùng dò xung quanh đám mây
            cloudHitbox.DetectionZone.GetAliveTargetsSnapshot(_detectSnapshot, Context.PlayerHealth);
            if (_detectSnapshot.Count == 0)
            {
                return;
            }

            Vector3 cloudPos = cloudHitbox.transform.position;
            Vector3 nearestPos = cloudPos;
            float minSqrDist = float.MaxValue;

            for (int i = 0; i < _detectSnapshot.Count; i++)
            {
                Vector3 candidatePos = GetTargetPositionXZ(_detectSnapshot[i], cloudPos);
                float sqrDist = (candidatePos - cloudPos).sqrMagnitude;
                if (sqrDist < minSqrDist)
                {
                    minSqrDist = sqrDist;
                    nearestPos = candidatePos;
                }
            }

            // Bước 2: Di chuyển đám mây trên mặt phẳng XZ về phía mục tiêu gần nhất
            if (minSqrDist > 0.0001f)
            {
                cloudHitbox.transform.position = Vector3.MoveTowards(cloudPos, nearestPos, _moveSpeed * Time.deltaTime);
            }
        }

        private void ExecuteCloudTick(ThunderCloudSubHitbox cloudHitbox, float coeff)
        {
            PlaySkillSfx(_thunderTickClip, 0.75f, 1.05f, 1.2f, 0.18f);

            // Bước 1: Gây sát thương cho tất cả kẻ địch bên trong vùng gây sát thương của đám mây
            cloudHitbox.DamageZone.GetAliveTargetsSnapshot(_damageSnapshot, Context.PlayerHealth);
            for (int i = 0; i < _damageSnapshot.Count; i++)
            {
                IDamageable victim = _damageSnapshot[i];
                if (victim != null && !victim.IsDead)
                {
                    victim.TakeDamage(CreateSkillDamagePayload(coeff));
                }
            }
        }
    }
}
