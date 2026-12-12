using Swiping.Combat;
using UnityEngine;

namespace Swiping.Enemies
{
    public class EnemySlowOnHitEffect : EnemyMeleeHitEffectBase
    {
        [Header("Slow Settings")]
        [SerializeField] [Range(0f, 1f)] private float _chance = 0.25f;
        [SerializeField] [Range(0f, 0.9f)] private float _slowRatio = 0.25f;
        [SerializeField] private float _slowDuration = 2f;

        public override void OnMeleeHit(
            EnemyController attacker,
            Transform targetTransform,
            IDamageable targetDamageable,
            DamageResult hitResult)
        {
            // Bước 1: Kiểm tra thông số làm chậm hợp lệ và tung xác suất kích hoạt
            if (targetTransform == null || _slowRatio <= 0f || _slowDuration <= 0f || Random.value >= _chance)
            {
                return;
            }

            // Bước 2: Áp dụng hiệu ứng Làm chậm tốc độ lên mục tiêu
            if (targetTransform.TryGetComponent<IStatusReceiver>(out var receiver))
            {
                receiver.ApplySlow(_slowRatio, _slowDuration);
            }
        }
    }
}
