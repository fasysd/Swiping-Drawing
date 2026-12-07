using Swiping.Core;
using Swiping.Player;
using UnityEngine;

namespace Swiping.Enemies
{
    public abstract class EnemyAttackBehaviourBase : MonoBehaviour
    {
        [Header("Base Attack References")]
        [SerializeField] protected EnemyController _enemyController;
        [SerializeField] protected EnemyAttackRangeSensor _rangeSensor;
        [SerializeField] protected EnemyAttackLungeMotion _lungeMotion;
        [SerializeField] protected CharacterAnimatorController _characterAnimator;

        [Header("Base Attack Settings")]
        [SerializeField] protected float _attackCooldown = 1.6f;

        protected float CooldownRemaining { get; set; }

        protected virtual void Awake()
        {
            // Bước 1: Kiểm tra các tham chiếu bắt buộc chung cho mọi hành vi tấn công của quái
            if (_enemyController == null || _rangeSensor == null || _lungeMotion == null || _characterAnimator == null)
            {
                Debug.LogError($"[{GetType().Name}] Thiếu tham chiếu (_enemyController, _rangeSensor, _lungeMotion hoặc _characterAnimator) trên {gameObject.name}. Hãy gán trong Inspector.", this);
                enabled = false;
                return;
            }

            CooldownRemaining = 0f;
        }

        protected virtual void Update()
        {
            // Bước 1: Chỉ đếm hồi chiêu và kiểm tra điều kiện đánh khi trận đấu đang Playing
            MatchStateController matchState = _enemyController.MatchStateController;
            if (matchState == null || matchState.CurrentState != MatchState.Playing)
            {
                return;
            }

            if (_enemyController.IsDead)
            {
                _lungeMotion.CancelLunge();
                return;
            }

            if (CooldownRemaining > 0f)
            {
                CooldownRemaining = Mathf.Max(0f, CooldownRemaining - Time.deltaTime);
            }

            // Bước 2: Kiểm tra điều kiện chung (có mục tiêu trong tầm, hết cooldown, không choáng, không đang đánh)
            if (_rangeSensor.HasTargetInRange && CooldownRemaining <= 0f && !_enemyController.IsStunned && !_enemyController.IsAttacking)
            {
                if (CanExecuteAttack())
                {
                    ExecuteAttack();
                }
            }
        }

        protected virtual bool CanExecuteAttack()
        {
            return true;
        }

        protected abstract void ExecuteAttack();

        protected void FaceTarget(Vector3 targetPosition)
        {
            // Bước 1: Xoay hướng Animator về phía mục tiêu trên mặt phẳng XZ
            Vector3 dir = targetPosition - transform.position;
            dir.y = 0f;
            if (dir.sqrMagnitude > 0.001f)
            {
                _characterAnimator.SetDirection(new Vector2(dir.x, dir.z));
                _characterAnimator.SetAction(CharacterAnimAction.Idle);
            }
        }
    }
}
