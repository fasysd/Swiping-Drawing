using System.Collections.Generic;
using Swiping.Combat;
using UnityEngine;
using UnityEngine.AI;

namespace Swiping.Enemies.Bosses
{
    public class DragonBlueBossCombat : BossCombatBase
    {
        private enum DragonState
        {
            Cruising,
            Dashing
        }

        [Header("DragonBlue References")]
        [SerializeField] private NavMeshAgent _navAgent;
        [SerializeField] private DragonBlueBodyRig _bodyRig;
        [SerializeField] private BossTriggerZone _dashTriggerZone;
        [SerializeField] private BossTriggerZone _dashHitboxZone;

        [Header("Pathfinding Settings")]
        [SerializeField] private float _repathInterval = 0.3f;

        [Header("Flight & Dash Settings")]
        [SerializeField] private float _cruiseTurnSpeedDeg = 160f;
        [SerializeField] private float _dashCooldown = 4.0f;
        [SerializeField] private float _dashSpeed = 14f;
        [SerializeField] private float _dashDistance = 12f;
        [SerializeField] private float _dashDamageMultiplier = 1.6f;
        [SerializeField] private float _sideKnockbackForce = 6.5f;

        private readonly HashSet<IDamageable> _hitTargetsThisDash = new HashSet<IDamageable>();
        private readonly List<BossTriggerTarget> _initialHitSnapshot = new List<BossTriggerTarget>();

        private DragonState _state;
        private Vector3 _moveHeadingXZ = Vector3.forward;
        private Vector3 _dashDirectionXZ = Vector3.forward;
        private float _dashCooldownTimer;
        private float _dashTraveledDistance;
        private float _repathTimer;

        protected override void Awake()
        {
            base.Awake();
            if (!enabled)
            {
                return;
            }

            // Bước 1: Kiểm tra các tham chiếu riêng của DragonBlue từ Inspector
            if (_navAgent == null || _bodyRig == null || _dashTriggerZone == null || _dashHitboxZone == null)
            {
                Debug.LogError($"[{nameof(DragonBlueBossCombat)}] Thiếu tham chiếu (_navAgent, _bodyRig, _dashTriggerZone hoặc _dashHitboxZone) trên {gameObject.name}. Hãy gán trong Inspector.", this);
                enabled = false;
                return;
            }

            // Bước 2: Tách điều khiển vị trí/xoay khỏi NavMeshAgent để Rigidbody kiểm soát trên XZ
            _navAgent.updatePosition = false;
            _navAgent.updateRotation = false;
        }

        protected override void OnEnable()
        {
            base.OnEnable();

            // Bước 1: Đặt lại trạng thái bay liên tục, đồng bộ NavMeshAgent và đăng ký va chạm khi lao
            _state = DragonState.Cruising;
            _dashCooldownTimer = 1.5f;
            _dashTraveledDistance = 0f;
            _repathTimer = 0f;
            _hitTargetsThisDash.Clear();

            if (_navAgent != null && _navAgent.enabled && _navAgent.isOnNavMesh)
            {
                _navAgent.Warp(transform.position);
            }

            if (_dashHitboxZone != null)
            {
                _dashHitboxZone.OnTargetEntered += HandleDashHitboxTargetEntered;
            }
        }

        protected override void OnDisable()
        {
            base.OnDisable();

            if (_dashHitboxZone != null)
            {
                _dashHitboxZone.OnTargetEntered -= HandleDashHitboxTargetEntered;
            }
        }

        private void Update()
        {
            // Bước 1: Đồng bộ vị trí thực tế của Rigidbody vào NavMeshAgent
            if (_navAgent.enabled && _navAgent.isOnNavMesh)
            {
                _navAgent.nextPosition = transform.position;
            }

            // Bước 2: Dừng xử lý khi trận đấu tạm dừng hoặc Boss đã chết
            if (!IsCombatActive)
            {
                return;
            }

            if (_state == DragonState.Cruising)
            {
                // Bước 3: Đếm hồi chiêu lao và bám theo hướng đường đi NavMesh về phía mục tiêu
                if (_dashCooldownTimer > 0f)
                {
                    _dashCooldownTimer = Mathf.Max(0f, _dashCooldownTimer - Time.deltaTime);
                }

                Transform target = _enemyController.TargetTransform;
                Vector3 directToTarget = target.position - transform.position;
                directToTarget.y = 0f;

                Vector3 pathDir = ResolveMoveDirectionXZ(target.position, directToTarget);
                if (pathDir.sqrMagnitude > 0.001f)
                {
                    Vector3 desiredDir = pathDir.normalized;
                    float maxRadians = _cruiseTurnSpeedDeg * Mathf.Deg2Rad * Time.deltaTime;
                    _moveHeadingXZ = Vector3.RotateTowards(_moveHeadingXZ, desiredDir, maxRadians, 0f);
                    _moveHeadingXZ.y = 0f;
                    if (_moveHeadingXZ.sqrMagnitude > 0.0001f)
                    {
                        _moveHeadingXZ.Normalize();
                    }
                }

                _bodyRig.SetMotionState(_moveHeadingXZ, isDashing: false);

                // Bước 4: Hết cooldown và mục tiêu trong vùng phát hiện -> bắt đầu lao thẳng
                if (!_enemyController.IsStunned && _dashCooldownTimer <= 0f && _dashTriggerZone.HasTargetInRange)
                {
                    StartDashAttack(directToTarget);
                }
            }
            else
            {
                _bodyRig.SetMotionState(_dashDirectionXZ, isDashing: true);
            }
        }

        private Vector3 ResolveMoveDirectionXZ(Vector3 targetPosition, Vector3 directXZ)
        {
            // Bước 1: Tìm đường né vật cản qua NavMeshAgent giống Monster thường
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

        private void FixedUpdate()
        {
            // Bước 1: Dừng vận tốc khi không trong trạng thái chiến đấu
            if (!IsCombatActive)
            {
                StopRigidbodyVelocity();
                return;
            }

            if (_state == DragonState.Dashing)
            {
                // Bước 2: Lao thẳng hết đoạn đường _dashDistance (không dừng lại dù đã chạm mục tiêu)
                float stepDistance = _dashSpeed * Time.fixedDeltaTime;
                _rb.linearVelocity = _dashDirectionXZ * _dashSpeed;
                _dashTraveledDistance += stepDistance;

                if (_dashTraveledDistance >= _dashDistance)
                {
                    FinishDashAttack();
                }

                return;
            }

            // Bước 3: Luôn bay di chuyển liên tục ở tốc độ bình thường khi Cruising
            if (_enemyController.IsStunned)
            {
                StopRigidbodyVelocity();
                return;
            }

            float cruiseSpeed = _enemyController.MoveSpeed * (1f - _enemyController.SlowRatio);
            Vector3 kb = _enemyController.KnockbackVelocity;
            _rb.linearVelocity = new Vector3(
                _moveHeadingXZ.x * cruiseSpeed + kb.x,
                0f,
                _moveHeadingXZ.z * cruiseSpeed + kb.z);
        }

        private void StartDashAttack(Vector3 toTargetXZ)
        {
            // Bước 1: Khóa hướng lao thẳng tới mục tiêu và đặt lại danh sách mục tiêu đã trúng trong cú lao
            _dashDirectionXZ = toTargetXZ.sqrMagnitude > 0.001f ? toTargetXZ.normalized : _moveHeadingXZ;
            _moveHeadingXZ = _dashDirectionXZ;
            _dashTraveledDistance = 0f;
            _hitTargetsThisDash.Clear();
            _state = DragonState.Dashing;
            _enemyController.SetAttacking(true);

            // Bước 2: Kiểm tra ngay các mục tiêu đang sẵn trong vùng va chạm đầu rồng tại thời điểm bắt đầu lao
            _dashHitboxZone.GetAliveTargetsSnapshot(_initialHitSnapshot);
            for (int i = 0; i < _initialHitSnapshot.Count; i++)
            {
                ApplyDashImpact(_initialHitSnapshot[i]);
            }
        }

        private void FinishDashAttack()
        {
            // Bước 1: Kết thúc cú lao và quay lại trạng thái bay bình thường
            _state = DragonState.Cruising;
            _dashCooldownTimer = Mathf.Max(0.5f, _dashCooldown);
            _enemyController.SetAttacking(false);
        }

        private void HandleDashHitboxTargetEntered(BossTriggerTarget target)
        {
            // Bước 1: Chỉ gây sát thương + đẩy lùi sang 2 bên khi đang trong pha lao
            if (_state != DragonState.Dashing)
            {
                return;
            }

            ApplyDashImpact(target);
        }

        private void ApplyDashImpact(BossTriggerTarget target)
        {
            // Bước 1: Mỗi mục tiêu chỉ trúng sát thương 1 lần trong một cú lao, rồng vẫn tiếp tục lao hết đoạn đường
            if (target.Damageable == null || target.Damageable.IsDead || !_hitTargetsThisDash.Add(target.Damageable))
            {
                return;
            }

            target.Damageable.TakeDamage(CreateBossDamagePayload(_dashDamageMultiplier));

            // Bước 2: Tính vector vuông góc hướng lao để đẩy lùi nhẹ mục tiêu sang 2 bên đường lao
            if (target.StatusReceiver != null && target.Transform != null && _sideKnockbackForce > 0f)
            {
                Vector3 rightPerp = new Vector3(_dashDirectionXZ.z, 0f, -_dashDirectionXZ.x).normalized;
                Vector3 toTarget = target.Transform.position - transform.position;
                toTarget.y = 0f;

                float sideSign = Vector3.Dot(toTarget, rightPerp) >= 0f ? 1f : -1f;
                Vector3 sideKnockbackDir = rightPerp * sideSign;
                target.StatusReceiver.ApplyKnockback(sideKnockbackDir, _sideKnockbackForce);
            }
        }
    }
}
