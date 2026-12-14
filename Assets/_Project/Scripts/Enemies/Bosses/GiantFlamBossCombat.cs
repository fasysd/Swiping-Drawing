using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace Swiping.Enemies.Bosses
{
    public class GiantFlamBossCombat : BossCombatBase
    {
        [Header("GiantFlam References")]
        [SerializeField] private NavMeshAgent _navAgent;
        [SerializeField] private Transform _scalableBodyRoot;
        [SerializeField] private BossTriggerZone _burnAuraZone;

        [Header("Movement Settings")]
        [SerializeField] private float _repathInterval = 0.3f;

        [Header("Burn Aura Settings")]
        [SerializeField] private float _auraTickInterval = 0.45f;
        [SerializeField] private float _auraTickDamageMultiplier = 0.65f;

        [Header("Dash Settings (Khi mục tiêu không ở gần)")]
        [SerializeField] private float _dashCooldown = 5f;
        [SerializeField] private float _dashSpeed = 13f;
        [SerializeField] private float _dashDuration = 0.65f;

        [Header("Enlarge Skill Settings (Khi mục tiêu ở gần)")]
        [SerializeField] private float _enlargeCooldown = 9f;
        [SerializeField] private float _enlargeDuration = 5f;
        [SerializeField] private float _enlargedScaleMultiplier = 1.8f;
        [SerializeField] private float _scaleTransitionSpeed = 6f;

        [Header("GiantFlam Audio")]
        [SerializeField] private AudioClip _burnClip;
        [SerializeField] private AudioClip _dashClip;
        [SerializeField] private AudioClip _enlargeClip;

        private readonly List<BossTriggerTarget> _auraHitSnapshot = new List<BossTriggerTarget>();

        private Vector3 _baseBodyScale;
        private Vector3 _moveDirXZ;
        private Vector3 _dashDirXZ;
        private float _repathTimer;
        private float _auraTickTimer;
        private float _dashCooldownTimer;
        private float _dashRemainingTimer;
        private float _enlargeCooldownTimer;
        private float _enlargeRemainingTimer;
        private bool _isDashing;
        private bool _isEnlarged;

        protected override void Awake()
        {
            base.Awake();
            if (!enabled)
            {
                return;
            }

            // Bước 1: Kiểm tra đầy đủ tham chiếu riêng của GiantFlam từ Inspector
            if (_navAgent == null || _scalableBodyRoot == null || _burnAuraZone == null)
            {
                Debug.LogError($"[{nameof(GiantFlamBossCombat)}] Thiếu tham chiếu (_navAgent, _scalableBodyRoot hoặc _burnAuraZone) trên {gameObject.name}. Hãy gán trong Inspector.", this);
                enabled = false;
                return;
            }

            _navAgent.updatePosition = false;
            _navAgent.updateRotation = false;
            _baseBodyScale = _scalableBodyRoot.localScale;
        }

        protected override void OnEnable()
        {
            base.OnEnable();

            // Bước 1: Khởi tạo lại trạng thái kích thước, hồi chiêu và vùng đốt khi Boss xuất hiện
            _isDashing = false;
            _isEnlarged = false;
            _dashCooldownTimer = 1.5f;
            _dashRemainingTimer = 0f;
            _enlargeCooldownTimer = 2f;
            _enlargeRemainingTimer = 0f;
            _auraTickTimer = 0f;
            _repathTimer = 0f;
            _moveDirXZ = Vector3.zero;

            if (_scalableBodyRoot != null)
            {
                _scalableBodyRoot.localScale = _baseBodyScale;
            }

            if (_navAgent != null && _navAgent.enabled && _navAgent.isOnNavMesh)
            {
                _navAgent.Warp(transform.position);
            }
        }

        private void Update()
        {
            // Bước 1: Đồng bộ vị trí thực tế của Rigidbody vào NavMeshAgent
            if (_navAgent.enabled && _navAgent.isOnNavMesh)
            {
                _navAgent.nextPosition = transform.position;
            }

            if (!IsCombatActive)
            {
                _moveDirXZ = Vector3.zero;
                return;
            }

            float dt = Time.deltaTime;

            // Bước 2: Cập nhật kích thước phóng to / thu nhỏ cơ thể (tự động mở rộng phạm vi _burnAuraZone)
            UpdateEnlargeState(dt);

            // Bước 3: Gây sát thương liên tục cho mục tiêu đang đứng trong phạm vi xung quanh
            bool hasTargetNearby = _burnAuraZone.HasTargetInRange;
            UpdateBurnAuraDamage(dt, hasTargetNearby);

            // Bước 4: Cập nhật hồi chiêu lao và trạng thái đang lao
            if (_dashCooldownTimer > 0f)
            {
                _dashCooldownTimer = Mathf.Max(0f, _dashCooldownTimer - dt);
            }

            if (_isDashing)
            {
                _dashRemainingTimer -= dt;
                if (_dashRemainingTimer <= 0f)
                {
                    _isDashing = false;
                    _enemyController.SetAttacking(false);
                }

                return;
            }

            if (_enemyController.IsStunned)
            {
                _moveDirXZ = Vector3.zero;
                return;
            }

            // Bước 5: Quyết định kỹ năng dựa trên khoảng cách mục tiêu
            if (hasTargetNearby)
            {
                // Mục tiêu đang ở xung quanh -> có thể thi triển phóng to (tăng phạm vi đốt & làm mới CD lao)
                if (!_isEnlarged && _enlargeCooldownTimer <= 0f)
                {
                    ActivateEnlargeSkill();
                }
            }
            else if (_dashCooldownTimer <= 0f)
            {
                // Không có mục tiêu ở gần và hết CD -> lao nhanh về phía vị trí mục tiêu
                StartDashTowardsTarget();
                return;
            }

            // Bước 6: Luôn di chuyển tiếp cận mục tiêu bằng Idle animation
            Transform target = _enemyController.TargetTransform;
            Vector3 directXZ = target.position - transform.position;
            directXZ.y = 0f;

            Vector3 resolvedDir = ResolveMoveDirectionXZ(target.position, directXZ);
            _moveDirXZ = resolvedDir.sqrMagnitude > 0.001f ? resolvedDir.normalized : Vector3.zero;
        }

        private void FixedUpdate()
        {
            if (!IsCombatActive)
            {
                StopRigidbodyVelocity();
                return;
            }

            if (_isDashing)
            {
                _rb.linearVelocity = _dashDirXZ * _dashSpeed;
                return;
            }

            Vector3 kb = _enemyController.KnockbackVelocity;
            if (kb.sqrMagnitude > 0.05f)
            {
                _rb.linearVelocity = new Vector3(kb.x, 0f, kb.z);
                return;
            }

            if (!_enemyController.IsStunned && _moveDirXZ.sqrMagnitude > 0.001f)
            {
                float speed = _enemyController.MoveSpeed * 0.01f * (1f - _enemyController.SlowRatio);
                _rb.linearVelocity = _moveDirXZ * speed;
            }
            else
            {
                _rb.linearVelocity = Vector3.zero;
            }
        }

        private void UpdateBurnAuraDamage(float dt, bool hasTargetNearby)
        {
            if (!hasTargetNearby)
            {
                _auraTickTimer = 0f;
                return;
            }

            _auraTickTimer -= dt;
            if (_auraTickTimer <= 0f)
            {
                _auraTickTimer = Mathf.Max(0.1f, _auraTickInterval);
                PlayBossSfx(_burnClip, 0.65f, 0.92f, 1.08f, 0.85f);
                _burnAuraZone.GetAliveTargetsSnapshot(_auraHitSnapshot);
                for (int i = 0; i < _auraHitSnapshot.Count; i++)
                {
                    _auraHitSnapshot[i].Damageable.TakeDamage(CreateBossDamagePayload(_auraTickDamageMultiplier));
                }
            }
        }

        private void ActivateEnlargeSkill()
        {
            // Bước 1: Phóng to cơ thể, mở rộng vùng đốt và làm mới ngay hồi chiêu lao
            _isEnlarged = true;
            _enlargeRemainingTimer = Mathf.Max(0.5f, _enlargeDuration);
            _dashCooldownTimer = 0f;

            PlayBossSfx(_enlargeClip, 1f, 0.9f, 1.02f, 0.3f);
        }

        private void UpdateEnlargeState(float dt)
        {
            if (_isEnlarged)
            {
                _enlargeRemainingTimer -= dt;
                if (_enlargeRemainingTimer <= 0f)
                {
                    _isEnlarged = false;
                    _enlargeCooldownTimer = Mathf.Max(1f, _enlargeCooldown);
                }
            }
            else if (_enlargeCooldownTimer > 0f)
            {
                _enlargeCooldownTimer = Mathf.Max(0f, _enlargeCooldownTimer - dt);
            }

            Vector3 targetScale = _isEnlarged ? _baseBodyScale * _enlargedScaleMultiplier : _baseBodyScale;
            _scalableBodyRoot.localScale = Vector3.Lerp(_scalableBodyRoot.localScale, targetScale, 1f - Mathf.Exp(-_scaleTransitionSpeed * dt));
        }

        private void StartDashTowardsTarget()
        {
            // Bước 1: Khóa hướng lao nhanh về vị trí hiện tại của mục tiêu và bắt đầu hồi chiêu
            Vector3 toTarget = _enemyController.TargetTransform.position - transform.position;
            toTarget.y = 0f;
            if (toTarget.sqrMagnitude < 0.001f)
            {
                return;
            }

            _dashDirXZ = toTarget.normalized;
            _isDashing = true;
            _dashRemainingTimer = Mathf.Max(0.1f, _dashDuration);
            _dashCooldownTimer = Mathf.Max(0.5f, _dashCooldown);
            _enemyController.SetAttacking(true);

            PlayBossSfx(_dashClip, 0.9f, 0.95f, 1.05f, 0.2f);
        }

        private Vector3 ResolveMoveDirectionXZ(Vector3 targetPosition, Vector3 directXZ)
        {
            if (_navAgent.enabled && _navAgent.isOnNavMesh)
            {
                _repathTimer -= Time.deltaTime;
                if (_repathTimer <= 0f)
                {
                    _repathTimer = Mathf.Max(0.05f, _repathInterval);
                    _navAgent.SetDestination(targetPosition);
                }

                if (_navAgent.hasPath && !_navAgent.pathPending)
                {
                    Vector3 toSteering = _navAgent.steeringTarget - transform.position;
                    toSteering.y = 0f;
                    if (toSteering.sqrMagnitude > 0.001f)
                    {
                        return toSteering;
                    }
                }
            }

            return directXZ.sqrMagnitude > 0.01f ? directXZ : Vector3.zero;
        }
    }
}
