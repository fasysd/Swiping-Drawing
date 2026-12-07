using Swiping.Core;
using Swiping.Player;
using UnityEngine;

namespace Swiping.Enemies
{
    public class EnemyMovement : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private EnemyController _enemyController;
        [SerializeField] private Rigidbody _rb;
        [SerializeField] private CharacterAnimatorController _characterAnimator;
        [SerializeField] private EnemyAttackRangeSensor _rangeSensor;

        private Vector3 _desiredDirectionXZ;
        private bool _canMove;

        private void Awake()
        {
            // Bước 1: Kiểm tra các tham chiếu bắt buộc từ Inspector
            if (_enemyController == null || _rb == null || _characterAnimator == null || _rangeSensor == null)
            {
                Debug.LogError($"[{nameof(EnemyMovement)}] Thiếu tham chiếu (_enemyController, _rb, _characterAnimator hoặc _rangeSensor) trên {gameObject.name}. Hãy gán trong Inspector.", this);
                enabled = false;
                return;
            }

            if (_rb.useGravity)
            {
                Debug.LogWarning($"[{nameof(EnemyMovement)}] Use Gravity trên Rigidbody của {gameObject.name} nên tắt cho game Top-Down XZ.", this);
            }
        }

        private void Update()
        {
            // Bước 1: Kiểm tra các điều kiện cho phép quái di chuyển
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

            // Bước 2: Nếu đang chịu lực Knockback thì tạm ngưng tự di chuyển
            if (_enemyController.KnockbackVelocity.sqrMagnitude > 0.05f)
            {
                _canMove = false;
                _characterAnimator.SetAction(CharacterAnimAction.Idle);
                return;
            }

            // Bước 3: Nếu mục tiêu đã nằm trong phạm vi tấn công thì dừng di chuyển và quay mặt về mục tiêu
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

            // Bước 4: Tính hướng di chuyển thẳng về phía Player trên mặt phẳng XZ và cập nhật Animator
            if (toTarget.sqrMagnitude > 0.01f)
            {
                _canMove = true;
                _desiredDirectionXZ = toTarget.normalized;
                _characterAnimator.UpdateLocomotion(new Vector2(_desiredDirectionXZ.x, _desiredDirectionXZ.z), true);
            }
            else
            {
                _canMove = false;
                _desiredDirectionXZ = Vector3.zero;
                _characterAnimator.SetAction(CharacterAnimAction.Idle);
            }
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
                float effectiveSpeed = _enemyController.MoveSpeed * (1f - _enemyController.SlowRatio);
                _rb.linearVelocity = _desiredDirectionXZ * effectiveSpeed;
            }
            else
            {
                _rb.linearVelocity = Vector3.zero;
            }
        }
    }
}
