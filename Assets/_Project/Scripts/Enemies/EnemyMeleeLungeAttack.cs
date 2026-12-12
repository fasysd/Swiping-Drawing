using Swiping.Combat;
using UnityEngine;

namespace Swiping.Enemies
{
    public class EnemyMeleeLungeAttack : EnemyAttackBehaviourBase
    {
        [Header("Optional On-Hit Effect")]
        [SerializeField] private EnemyMeleeHitEffectBase _onHitEffect;

        protected override void ExecuteAttack()
        {
            // Bước 1: Lấy mục tiêu hiện tại và xoay hướng nhìn về phía mục tiêu
            Transform targetTf = _rangeSensor.CurrentTargetTransform;
            IDamageable targetDamageable = _rangeSensor.CurrentTargetDamageable;
            if (targetTf == null || targetDamageable == null || targetDamageable.IsDead)
            {
                return;
            }

            FaceTarget(targetTf.position);

            // Bước 2: Khóa di chuyển và lao tới vị trí mục tiêu trên mặt phẳng XZ
            _enemyController.SetAttacking(true);
            CooldownRemaining = _attackCooldown;
            Vector3 lungeTargetXZ = new Vector3(targetTf.position.x, transform.position.y, targetTf.position.z);

            _lungeMotion.PlayLunge(
                lungeTargetXZ,
                onReachApex: () =>
                {
                    // Bước 3: Tại đỉnh cú lao, gây sát thương trực tiếp nếu quái còn sống và mục tiêu còn sống
                    if (!_enemyController.IsDead && targetDamageable != null && !targetDamageable.IsDead)
                    {
                        DamagePayload payload = new DamagePayload
                        {
                            RawDamage = _enemyController.CurrentATK,
                            AttackerLevel = _enemyController.CurrentLevel,
                            IsCritical = false,
                            ArmorPenetrationRatio = 0f
                        };
                        DamageResult result = targetDamageable.TakeDamage(payload);
                        if (_onHitEffect != null && result.FinalDamage > 0f && !targetDamageable.IsDead)
                        {
                            _onHitEffect.OnMeleeHit(_enemyController, targetTf, targetDamageable, result);
                        }
                    }
                },
                onCompleted: () =>
                {
                    // Bước 4: Mở lại trạng thái di chuyển sau khi rụt về vị trí gốc
                    _enemyController.SetAttacking(false);
                });
        }
    }
}
