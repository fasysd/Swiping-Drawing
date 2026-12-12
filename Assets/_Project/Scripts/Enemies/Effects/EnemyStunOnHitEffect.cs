using Swiping.Combat;
using UnityEngine;

namespace Swiping.Enemies
{
    public class EnemyStunOnHitEffect : EnemyMeleeHitEffectBase
    {
        [Header("Stun Settings")]
        [SerializeField] [Range(0f, 1f)] private float _chance = 0.05f;
        [SerializeField] private float _stunDuration = 1f;

        public override void OnMeleeHit(
            EnemyController attacker,
            Transform targetTransform,
            IDamageable targetDamageable,
            DamageResult hitResult)
        {
            // Bước 1: Kiểm tra mục tiêu hợp lệ và tung xác suất gây choáng
            if (targetTransform == null || _stunDuration <= 0f || Random.value >= _chance)
            {
                return;
            }

            // Bước 2: Áp dụng hiệu ứng Choáng nếu mục tiêu hỗ trợ IStatusReceiver
            if (targetTransform.TryGetComponent<IStatusReceiver>(out var receiver))
            {
                receiver.ApplyStun(_stunDuration);
            }
        }
    }
}
