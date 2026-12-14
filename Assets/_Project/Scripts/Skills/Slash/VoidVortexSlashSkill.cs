using System.Collections.Generic;
using Swiping.Combat;
using UnityEngine;

namespace Swiping.Skills.Slash
{
    public class VoidVortexSlashSkill : SlashSkillInstanceBase
    {
        private class ActiveVortex
        {
            public SlashSkillSubHitbox Hitbox;
            public Vector3 CenterXZ;
            public float Elapsed;
            public bool HasDetonated;
        }

        [Header("Sub-Hitbox Template")]
        [SerializeField] private SlashSkillSubHitbox _vortexTemplate;

        [Header("Vortex Settings")]
        [SerializeField] [Range(0f, 1f)] private float _triggerChance = 0.15f;
        [SerializeField] private float _spawnCooldown = 0.5f;
        [SerializeField] private float _detonateDelay = 0.5f;
        [SerializeField] private float _lingerAfterDetonate = 0.5f;
        [SerializeField] private float _pullSpeed = 12f;
        [SerializeField] private float _pullDuration = 0.25f;

        [Header("Damage Scaling")]
        [SerializeField] private float _baseDamageCoeff = 0.55f;
        [SerializeField] private float _damageCoeffPerLevel = 0.15f;

        [Header("Skill Audio")]
        [SerializeField] private AudioClip _absorbClip;
        [SerializeField] private AudioClip _explodeClip;

        private readonly List<ActiveVortex> _activeVortices = new List<ActiveVortex>();
        private readonly List<IDamageable> _targetSnapshot = new List<IDamageable>();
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

            // Bước 1: Kiểm tra template hố đen bắt buộc từ Inspector
            if (_vortexTemplate == null)
            {
                Debug.LogError($"[{nameof(VoidVortexSlashSkill)}] Thiếu _vortexTemplate trên {gameObject.name}. Hãy gán trong Inspector.", this);
                enabled = false;
                return;
            }
            _vortexTemplate.gameObject.SetActive(false);

            if (_vortexTemplate.gameObject.activeSelf)
            {
                Debug.LogWarning($"[{nameof(VoidVortexSlashSkill)}] _vortexTemplate trên {gameObject.name} nên được tắt sẵn (Inactive) trong Prefab.", this);
            }
        }

        protected override void HandleTargetHit(IDamageable target, Vector3 hitWorldPos, DamageResult result)
        {
            // Bước 1: Kiểm tra trạng thái hợp lệ, giãn cách tạo hố đen và xác suất 15%
            if (!IsMatchPlaying() || !IsValidEnemyTarget(target))
            {
                return;
            }

            if (_spawnCooldownTimer > 0f || Random.value >= _triggerChance)
            {
                return;
            }

            Vector3 spawnPosXZ = GetTargetPositionXZ(target, hitWorldPos);
            SlashSkillSubHitbox vortexHitbox = AcquireSubHitbox(_vortexTemplate, spawnPosXZ);
            if (vortexHitbox == null)
            {
                return;
            }

            _spawnCooldownTimer = _spawnCooldown;
            PlaySkillSfx(_absorbClip, 0.85f, 1.0f, 1.12f, 0.15f);
            _activeVortices.Add(new ActiveVortex
            {
                Hitbox = vortexHitbox,
                CenterXZ = spawnPosXZ,
                Elapsed = 0f,
                HasDetonated = false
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

            // Bước 2: Sau 0.5s hút các mục tiêu trong phạm vi vào trung tâm và gây sát thương, sau đó trả về Pool
            float totalLifetime = _detonateDelay + _lingerAfterDetonate;
            for (int i = _activeVortices.Count - 1; i >= 0; i--)
            {
                ActiveVortex vortex = _activeVortices[i];
                vortex.Elapsed += Time.deltaTime;

                if (!vortex.HasDetonated && vortex.Elapsed >= _detonateDelay)
                {
                    vortex.HasDetonated = true;
                    DetonateVortex(vortex);
                }

                if (vortex.Elapsed >= totalLifetime)
                {
                    ReturnSubHitbox(_vortexTemplate, vortex.Hitbox);
                    _activeVortices.RemoveAt(i);
                }
            }
        }

        private void DetonateVortex(ActiveVortex vortex)
        {
            // Bước 1: Thu thập toàn bộ mục tiêu còn sống trong collider của hố đen
            if (vortex.Hitbox == null)
            {
                return;
            }

            PlaySkillSfx(_explodeClip, 1f, 0.95f, 1.08f, 0.12f);

            vortex.Hitbox.GetAliveTargetsSnapshot(_targetSnapshot, Context.PlayerHealth);
            float coeff = _baseDamageCoeff + Mathf.Max(0, CurrentLevel - 1) * _damageCoeffPerLevel;

            // Bước 2: Kéo mục tiêu vào tâm hố đen và gây 55% (+15%/level) ATK sát thương kỹ năng
            for (int i = 0; i < _targetSnapshot.Count; i++)
            {
                IDamageable target = _targetSnapshot[i];
                if (target == null || target.IsDead)
                {
                    continue;
                }

                if (target is Component comp && comp.TryGetComponent<IStatusReceiver>(out var receiver))
                {
                    receiver.ApplyPull(vortex.CenterXZ, _pullSpeed, _pullDuration);
                }

                target.TakeDamage(CreateSkillDamagePayload(coeff));
            }
        }
    }
}
