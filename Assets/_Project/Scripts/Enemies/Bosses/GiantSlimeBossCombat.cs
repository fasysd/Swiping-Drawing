using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace Swiping.Enemies.Bosses
{
    public class GiantSlimeBossCombat : BossCombatBase
    {
        private enum SlimeState
        {
            IdleCooldown,
            Jumping
        }

        [Header("GiantSlime References")]
        [SerializeField] private NavMeshAgent _navAgent;
        [SerializeField] private Transform _visualRoot;
        [SerializeField] private BossTriggerZone _slamDamageZone;

        [Header("Pathfinding Settings")]
        [SerializeField] private float _repathInterval = 0.25f;

        [Header("Jump & Slam Settings")]
        [SerializeField] private float _jumpCooldown = 1.2f;
        [SerializeField] private float _jumpDuration = 0.95f;
        [SerializeField] private float _maxJumpDistance = 7f;
        [SerializeField] private float _jumpArcHeight = 2.2f;
        [SerializeField] private float _slamDamageMultiplier = 1.5f;
        [SerializeField] private float _stunDuration = 1.1f;

        [Header("Animator Parameters")]
        [SerializeField] private string _isJumpingBoolName = "IsJumping";

        private readonly List<BossTriggerTarget> _hitSnapshot = new List<BossTriggerTarget>();

        private SlimeState _state;
        private float _cooldownTimer;
        private float _jumpElapsed;
        private float _repathTimer;
        private Vector3 _jumpStartXZ;
        private Vector3 _jumpTargetXZ;
        private Vector3 _visualOriginLocalPos;

        protected override void Awake()
        {
            base.Awake();
            if (!enabled)
            {
                return;
            }

            // Bước 1: Kiểm tra các tham chiếu riêng của GiantSlime từ Inspector
            if (_navAgent == null || _visualRoot == null || _slamDamageZone == null || _animator == null)
            {
                Debug.LogError($"[{nameof(GiantSlimeBossCombat)}] Thiếu tham chiếu (_navAgent, _visualRoot, _slamDamageZone hoặc _animator) trên {gameObject.name}. Hãy gán trong Inspector.", this);
                enabled = false;
                return;
            }

            // Bước 2: Tách điều khiển vị trí/xoay khỏi NavMeshAgent để giữ chuyển động nhảy tự chủ trên XZ
            _navAgent.updatePosition = false;
            _navAgent.updateRotation = false;
            _visualOriginLocalPos = _visualRoot.localPosition;
        }

        protected override void OnEnable()
        {
            base.OnEnable();

            // Bước 1: Đặt lại trạng thái nghỉ ban đầu và đồng bộ NavMeshAgent khi Boss xuất hiện
            _state = SlimeState.IdleCooldown;
            _cooldownTimer = 0.5f;
            _jumpElapsed = 0f;
            _repathTimer = 0f;
            ResetVisualHeight();
            if (_animator != null)
            {
                _animator.SetBool(_isJumpingBoolName, false);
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

            // Bước 2: Dừng xử lý nếu trận đấu đang tạm dừng hoặc Boss đã chết
            if (!IsCombatActive)
            {
                return;
            }

            if (_state == SlimeState.IdleCooldown)
            {
                // Bước 3: Cập nhật đường đi NavMesh trong lúc nghỉ và chờ nhảy tới mục tiêu
                Transform target = _enemyController.TargetTransform;
                if (target != null && _navAgent.enabled && _navAgent.isOnNavMesh)
                {
                    _repathTimer -= Time.deltaTime;
                    if (_repathTimer <= 0f)
                    {
                        _repathTimer = Mathf.Max(0.05f, _repathInterval);
                        _navAgent.SetDestination(target.position);
                    }
                }

                if (_enemyController.IsStunned)
                {
                    return;
                }

                _cooldownTimer -= Time.deltaTime;
                if (_cooldownTimer <= 0f)
                {
                    StartJumpTowardsTarget();
                }
            }
        }

        private void FixedUpdate()
        {
            // Bước 1: Dừng vận tốc khi không trong trạng thái chiến đấu
            if (!IsCombatActive)
            {
                StopRigidbodyVelocity();
                return;
            }

            if (_state == SlimeState.IdleCooldown)
            {
                Vector3 kb = _enemyController.KnockbackVelocity;
                _rb.linearVelocity = new Vector3(kb.x, 0f, kb.z);
                return;
            }

            // Bước 2: Nội suy quỹ đạo nhảy thẳng trên mặt phẳng XZ và độ cao parabol cho phần hình ảnh
            _jumpElapsed += Time.fixedDeltaTime;
            float duration = Mathf.Max(0.1f, _jumpDuration);
            float t = Mathf.Clamp01(_jumpElapsed / duration);

            Vector3 nextPosXZ = Vector3.Lerp(_jumpStartXZ, _jumpTargetXZ, t);
            _rb.linearVelocity = Vector3.zero;
            _rb.MovePosition(new Vector3(nextPosXZ.x, transform.position.y, nextPosXZ.z));

            float arcY = 4f * _jumpArcHeight * t * (1f - t);
            _visualRoot.localPosition = new Vector3(_visualOriginLocalPos.x, _visualOriginLocalPos.y + arcY, _visualOriginLocalPos.z);

            // Bước 3: Chạm đất -> gây sát thương AoE + Choáng và chuyển về trạng thái nghỉ
            if (t >= 1f)
            {
                ExecuteLandingSlam();
            }
        }

        private void StartJumpTowardsTarget()
        {
            // Bước 1: Tính điểm đáp theo đường đi NavMeshAgent (né vật cản) và giới hạn trong _maxJumpDistance
            Transform target = _enemyController.TargetTransform;
            Vector3 currentPos = transform.position;
            Vector3 directToTarget = target.position - currentPos;
            directToTarget.y = 0f;

            Vector3 pathDir = ResolveJumpVectorXZ(target.position, directToTarget);
            float dist = pathDir.magnitude;
            Vector3 clampedOffset = dist > _maxJumpDistance && dist > 0.001f
                ? pathDir.normalized * _maxJumpDistance
                : pathDir;

            _jumpStartXZ = new Vector3(currentPos.x, 0f, currentPos.z);
            _jumpTargetXZ = _jumpStartXZ + clampedOffset;
            _jumpElapsed = 0f;
            _state = SlimeState.Jumping;

            _enemyController.SetAttacking(true);
            _animator.SetBool(_isJumpingBoolName, true);
        }

        private Vector3 ResolveJumpVectorXZ(Vector3 targetPosition, Vector3 directXZ)
        {
            if (_navAgent.enabled && _navAgent.isOnNavMesh)
            {
                _navAgent.SetDestination(targetPosition);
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

            return directXZ;
        }

        private void ExecuteLandingSlam()
        {
            // Bước 1: Đưa hình ảnh về độ cao mặt đất và tắt trạng thái nhảy
            ResetVisualHeight();
            _state = SlimeState.IdleCooldown;
            _cooldownTimer = Mathf.Max(0.2f, _jumpCooldown);
            _enemyController.SetAttacking(false);
            _animator.SetBool(_isJumpingBoolName, false);

            // Bước 2: Gây sát thương và Choáng cho mọi mục tiêu nằm trong SlamDamageZone
            _slamDamageZone.GetAliveTargetsSnapshot(_hitSnapshot);
            for (int i = 0; i < _hitSnapshot.Count; i++)
            {
                BossTriggerTarget target = _hitSnapshot[i];
                target.Damageable.TakeDamage(CreateBossDamagePayload(_slamDamageMultiplier));
                if (target.StatusReceiver != null && _stunDuration > 0f)
                {
                    target.StatusReceiver.ApplyStun(_stunDuration);
                }
            }
        }

        private void ResetVisualHeight()
        {
            if (_visualRoot != null)
            {
                _visualRoot.localPosition = _visualOriginLocalPos;
            }
        }
    }
}
