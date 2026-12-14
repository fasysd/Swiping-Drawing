using System.Collections.Generic;
using Swiping.Combat;
using Unity.VisualScripting;
using UnityEngine;

namespace Swiping.Skills.Slash
{
    public class BlazingTrailSkill : SlashSkillInstanceBase
    {
        private class ActiveFireZone
        {
            public SlashSkillSubHitbox Hitbox;
            public float RemainingTime;
        }

        [Header("Sub-Hitbox Template")]
        [SerializeField] private SlashSkillSubHitbox _fireZoneTemplate;

        [Header("Kill Trigger Settings")]
        [SerializeField] [Range(0f, 1f)] private float _triggerChance = 0.35f;
        [SerializeField] private float _activeBuffDuration = 3f;

        [Header("Spawn & Damage Settings")]
        [SerializeField] private float _spawnCooldown = 0.1f;
        [SerializeField] private float _zoneDuration = 5f;
        [SerializeField] private float _damageTickInterval = 0.25f;
        [SerializeField] private float _baseDamageCoeff = 0.15f;
        [SerializeField] private float _damageCoeffPerLevel = 0.05f;

        [Header("Skill Audio")]
        [SerializeField] private AudioClip _fireSpawnClip;

        private readonly List<ActiveFireZone> _activeZones = new List<ActiveFireZone>();
        private readonly HashSet<IDamageable> _targetsInFire = new HashSet<IDamageable>();
        private readonly HashSet<IDamageable> _spawnedFireTargets = new HashSet<IDamageable>();
        private readonly Dictionary<IDamageable, int> _targetOverlapCounts = new Dictionary<IDamageable, int>();
        private readonly List<IDamageable> _damageSnapshot = new List<IDamageable>();

        private float _activeBuffTimer;
        private float _spawnCooldownTimer;
        private float _damageTickTimer;

        public override float CooldownRemaining => _spawnCooldownTimer;
        public override float TotalCooldown => _spawnCooldown;

        protected override void Awake()
        {
            base.Awake();
            if (!enabled)
            {
                return;
            }

            // Bước 1: Kiểm tra template vùng lửa bắt buộc từ Inspector
            if (_fireZoneTemplate == null)
            {
                Debug.LogError($"[{nameof(BlazingTrailSkill)}] Thiếu _fireZoneTemplate trên {gameObject.name}. Hãy gán trong Inspector.", this);
                enabled = false;
                return;
            }
            _fireZoneTemplate.gameObject.SetActive(false);

            if (_fireZoneTemplate.gameObject.activeSelf)
            {
                Debug.LogWarning($"[{nameof(BlazingTrailSkill)}] _fireZoneTemplate trên {gameObject.name} nên được tắt sẵn (Inactive) trong Prefab.", this);
            }
        }

        protected override void OnDestroy()
        {
            // Bước 1: Hủy đăng ký sự kiện từ các vùng lửa đang hoạt động
            base.OnDestroy();

            for (int i = 0; i < _activeZones.Count; i++)
            {
                if (_activeZones[i].Hitbox != null)
                {
                    _activeZones[i].Hitbox.OnTargetEntered -= HandleFireZoneTargetEntered;
                    _activeZones[i].Hitbox.OnTargetExited -= HandleFireZoneTargetExited;
                }
            }

            _activeZones.Clear();
            _targetsInFire.Clear();
            _spawnedFireTargets.Clear();
            _targetOverlapCounts.Clear();
        }

        protected override void HandleTargetHit(IDamageable target, Vector3 hitWorldPos, DamageResult result)
        {
            // Bước 1: Kiểm tra trạng thái trận đấu và mục tiêu địch hợp lệ
            if (!IsMatchPlaying() || !IsValidEnemyTarget(target))
            {
                return;
            }

            // Bước 2: Nếu đang trong thời gian hiệu lực, hết giãn cách tạo lửa và mục tiêu chưa từng triệu hồi vùng lửa thì tạo vùng lửa
            if (_activeBuffTimer > 0f && _spawnCooldownTimer <= 0f && _spawnedFireTargets.Add(target))
            {
                SpawnFireZone(GetTargetPositionXZ(target, hitWorldPos));
                _spawnCooldownTimer = _spawnCooldown;
            }

            // Bước 3: Khi chém thường tiêu diệt mục tiêu có 35% bật hoặc đặt lại thời gian duy trì 3s và giải phóng HashSet đánh dấu
            if (result.TargetKilled && Random.value < _triggerChance)
            {
                _activeBuffTimer = _activeBuffDuration;
                _spawnedFireTargets.Clear();
            }
        }

        private void Update()
        {
            // Bước 1: Chỉ xử lý khi trận đấu đang ở trạng thái Playing
            if (!IsMatchPlaying())
            {
                return;
            }

            // Bước 2: Đếm ngược giãn cách tạo vùng lửa và thời gian duy trì hiệu ứng
            if (_spawnCooldownTimer > 0f)
            {
                _spawnCooldownTimer = Mathf.Max(0f, _spawnCooldownTimer - Time.deltaTime);
            }

            if (_activeBuffTimer > 0f)
            {
                _activeBuffTimer = Mathf.Max(0f, _activeBuffTimer - Time.deltaTime);
                if (_activeBuffTimer <= 0f)
                {
                    _spawnedFireTargets.Clear();
                }
            }

            // Bước 3: Cập nhật thời gian tồn tại của các vùng lửa và thu hồi về Pool khi hết 5s
            for (int i = _activeZones.Count - 1; i >= 0; i--)
            {
                ActiveFireZone zone = _activeZones[i];
                zone.RemainingTime -= Time.deltaTime;
                if (zone.RemainingTime <= 0f)
                {
                    if (zone.Hitbox != null)
                    {
                        ReturnSubHitbox(_fireZoneTemplate, zone.Hitbox);
                        zone.Hitbox.OnTargetEntered -= HandleFireZoneTargetEntered;
                        zone.Hitbox.OnTargetExited -= HandleFireZoneTargetExited;
                    }

                    _activeZones.RemoveAt(i);
                }
            }

            // Bước 4: Mỗi 0.25s gây sát thương kỹ năng cho toàn bộ mục tiêu đang nằm trong HashSet vùng lửa
            _damageTickTimer += Time.deltaTime;
            if (_damageTickTimer >= _damageTickInterval)
            {
                _damageTickTimer -= _damageTickInterval;
                ApplyFireDamageTick();
            }
        }

        private void SpawnFireZone(Vector3 worldPos)
        {
            // Bước 1: Lấy vùng lửa từ Pool tại vị trí XZ hiện tại và đăng ký sự kiện vào/ra
            SlashSkillSubHitbox fireHitbox = AcquireSubHitbox(_fireZoneTemplate, worldPos);
            if (fireHitbox == null)
            {
                return;
            }

            fireHitbox.OnTargetEntered += HandleFireZoneTargetEntered;
            fireHitbox.OnTargetExited += HandleFireZoneTargetExited;

            _activeZones.Add(new ActiveFireZone
            {
                Hitbox = fireHitbox,
                RemainingTime = _zoneDuration
            });

            PlaySkillSfx(_fireSpawnClip, 0.9f, 0.95f, 1.08f, 0.18f);
        }

        private void HandleFireZoneTargetEntered(SlashSkillSubHitbox source, IDamageable target, Collider other)
        {
            // Bước 1: Chỉ ghi nhận mục tiêu địch hợp lệ vào HashSet trung tâm kèm bộ đếm vùng chồng lấn
            if (!IsValidEnemyTarget(target))
            {
                return;
            }

            if (_targetOverlapCounts.TryGetValue(target, out int count))
            {
                _targetOverlapCounts[target] = count + 1;
            }
            else
            {
                _targetOverlapCounts[target] = 1;
                _targetsInFire.Add(target);
            }
        }

        private void HandleFireZoneTargetExited(SlashSkillSubHitbox source, IDamageable target, Collider other)
        {
            // Bước 1: Giảm bộ đếm chồng lấn và chỉ xóa khỏi HashSet khi mục tiêu không còn đứng trên vùng lửa nào
            if (target == null)
            {
                return;
            }

            if (_targetOverlapCounts.TryGetValue(target, out int count))
            {
                if (count <= 1)
                {
                    _targetOverlapCounts.Remove(target);
                    _targetsInFire.Remove(target);
                }
                else
                {
                    _targetOverlapCounts[target] = count - 1;
                }
            }
        }

        private void ApplyFireDamageTick()
        {
            if (_targetsInFire.Count == 0)
            {
                return;
            }

            // Bước 1: Sao chép snapshot các mục tiêu còn sống để duyệt an toàn khi gây sát thương
            _damageSnapshot.Clear();
            foreach (IDamageable target in _targetsInFire)
            {
                if (target != null && !target.IsDead)
                {
                    _damageSnapshot.Add(target);
                }
            }

            // Bước 2: Gây sát thương 15% (+5%/level) ATK (hưởng buff sát thương kỹ năng)
            float coeff = _baseDamageCoeff + Mathf.Max(0, CurrentLevel - 1) * _damageCoeffPerLevel;
            for (int i = 0; i < _damageSnapshot.Count; i++)
            {
                IDamageable target = _damageSnapshot[i];
                if (target != null && !target.IsDead)
                {
                    target.TakeDamage(CreateSkillDamagePayload(coeff));
                }
            }
        }
    }
}
