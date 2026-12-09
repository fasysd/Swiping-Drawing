using Swiping.Core;
using Swiping.Player;
using UnityEngine;
using UnityEngine.AI;

namespace Swiping.Enemies
{
    public class EnemyMovement : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private EnemyController _enemyController;
        [SerializeField] private Rigidbody _rb;
        [SerializeField] private CharacterAnimatorController _characterAnimator;
        [SerializeField] private EnemyAttackRangeSensor _rangeSensor;
        [SerializeField] private NavMeshAgent _navAgent;

        [Header("Pathfinding Settings")]
        [Tooltip("Khoảng thời gian (giây) giữa các lần tính lại đường đi NavMesh về phía mục tiêu.")]
        [SerializeField] private float _repathInterval = 0.2f;

        private Vector3 _desiredDirectionXZ;
        private bool _canMove;
        private float _repathTimer;

        private void Awake()
        {
            // Bước 1: Kiểm tra các tham chiếu bắt buộc từ Inspector
            if (_enemyController == null || _rb == null || _characterAnimator == null || _rangeSensor == null || _navAgent == null)
            {
                Debug.LogError($"[{nameof(EnemyMovement)}] Thiếu tham chiếu (_enemyController, _rb, _characterAnimator, _rangeSensor hoặc _navAgent) trên {gameObject.name}. Hãy gán trong Inspector.", this);
                enabled = false;
                return;
            }

            if (_rb.useGravity)
            {
                Debug.LogWarning($"[{nameof(EnemyMovement)}] Use Gravity trên Rigidbody của {gameObject.name} nên tắt cho game Top-Down XZ.", this);
            }

            // Bước 2: Tách quyền di chuyển và xoay khỏi NavMeshAgent để Rigidbody và Sprite 2.5D tự kiểm soát
            _navAgent.updatePosition = false;
            _navAgent.updateRotation = false;
        }

        private void OnEnable()
        {
            // Bước 1: Đặt lại bộ đếm tìm đường và đồng bộ vị trí NavMeshAgent khi quái được bật/tái sử dụng từ Pool
            _repathTimer = 0f;
            if (_navAgent != null && _navAgent.enabled && _navAgent.isOnNavMesh)
            {
                _navAgent.Warp(transform.position);
            }
        }

        private void Update()
        {
            // Bước 1: Đồng bộ vị trí thực tế của Rigidbody vào NavMeshAgent (tránh lệch vị trí khi bị Knockback hoặc Lunge)
            if (_navAgent.enabled && _navAgent.isOnNavMesh)
            {
                _navAgent.nextPosition = transform.position;
            }

            // Bước 2: Kiểm tra các điều kiện cho phép quái di chuyển
            MatchStateController matchState = _enemyController.MatchStateController;
            Transform target = _enemyController.TargetTransform;

            if (matchState == null || matchState.CurrentState != MatchState.Playing
                || _enemyController.IsDead || _enemyController.IsStunned
                || _enemyController.IsAttacking || target == null)
            {
                _canMove = false;
                _desiredDirectionXZ = Vector3.zero;
                _characterAnimator.SetAction(CharacterAnimAction.Idle);
                return;
            }

            // Bước 3: Nếu đang chịu lực Knockback thì tạm ngưng tự di chuyển
            if (_enemyController.KnockbackVelocity.sqrMagnitude > 0.05f)
            {
                _canMove = false;
                _characterAnimator.SetAction(CharacterAnimAction.Idle);
                return;
            }

            // Bước 4: Nếu mục tiêu đã nằm trong phạm vi tấn công thì dừng di chuyển và quay mặt về mục tiêu
            Vector3 toTarget = target.position - transform.position;
            toTarget.y = 0f;

            if (_rangeSensor.HasTargetInRange)
            {
                _canMove = false;
                _desiredDirectionXZ = Vector3.zero;
                if (toTarget.sqrMagnitude > 0.001f)
                {
                    _characterAnimator.SetDirection(new Vector2(toTarget.x, toTarget.z));
                }

                _characterAnimator.SetAction(CharacterAnimAction.Idle);
                return;
            }

            // Bước 5: Cập nhật đường đi NavMesh theo chu kỳ và lấy hướng tới điểm rẽ tiếp theo
            Vector3 moveDirection = ResolveMoveDirectionXZ(target.position, toTarget);

            if (moveDirection.sqrMagnitude > 0.001f)
            {
                _canMove = true;
                _desiredDirectionXZ = moveDirection.normalized;
                _characterAnimator.UpdateLocomotion(new Vector2(_desiredDirectionXZ.x, _desiredDirectionXZ.z), true);
            }
            else
            {
                _canMove = false;
                _desiredDirectionXZ = Vector3.zero;
                _characterAnimator.SetAction(CharacterAnimAction.Idle);
            }
        }

        private Vector3 ResolveMoveDirectionXZ(Vector3 targetPosition, Vector3 directToTargetXZ)
        {
            // Bước 1: Nếu NavMeshAgent hợp lệ và đang đứng trên NavMesh thì tính đường né vật cản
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
                    Vector3 toSteeringTarget = _navAgent.steeringTarget - transform.position;
                    toSteeringTarget.y = 0f;
                    if (toSteeringTarget.sqrMagnitude > 0.001f)
                    {
                        return toSteeringTarget;
                    }
                }
            }

            // Bước 2: Dự phòng đi thẳng về phía mục tiêu khi đường đi đang chờ tính hoặc quái tạm rời khỏi NavMesh
            return directToTargetXZ.sqrMagnitude > 0.01f ? directToTargetXZ : Vector3.zero;
        }

        private void FixedUpdate()
        {
            // Bước 1: Dừng vận tốc khi không ở trạng thái Playing hoặc đã chết
            MatchStateController matchState = _enemyController.MatchStateController;
            if (matchState == null || matchState.CurrentState != MatchState.Playing || _enemyController.IsDead)
            {
                _rb.linearVelocity = Vector3.zero;
                return;
            }

            // Bước 2: Ưu tiên vận tốc Knockback nếu đang bị đẩy lùi
            Vector3 kb = _enemyController.KnockbackVelocity;
            if (kb.sqrMagnitude > 0.05f)
            {
                _rb.linearVelocity = new Vector3(kb.x, 0f, kb.z);
                return;
            }

            // Bước 3: Áp dụng vận tốc di chuyển theo công thức MoveSpeed * (1 - SlowRatio)
            if (_canMove)
            {
                float effectiveSpeed = _enemyController.MoveSpeed * 0.01f * (1f - _enemyController.SlowRatio);
                _rb.linearVelocity = _desiredDirectionXZ * effectiveSpeed;
            }
            else
            {
                _rb.linearVelocity = Vector3.zero;
            }
        }
    }
}
