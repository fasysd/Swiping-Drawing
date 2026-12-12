using Swiping.Combat;
using UnityEngine;

namespace Swiping.Enemies
{
    public class EnemyPullOnHitEffect : EnemyMeleeHitEffectBase
    {
        [Header("Pull Settings")]
        [SerializeField] [Range(0f, 1f)] private float _chance = 0.15f;
        [SerializeField] private float _pullStrength = 7f;

        public override void OnMeleeHit(
            EnemyController attacker,
            Transform targetTransform,
            IDamageable targetDamageable,
            DamageResult hitResult)
        {
            // Bước 1: Kiểm tra đối tượng tấn công/mục tiêu hợp lệ và tung xác suất hút
            if (attacker == null || targetTransform == null || _pullStrength <= 0f || Random.value >= _chance)
            {
                return;
            }

            // Bước 2: Kéo mục tiêu về phía vị trí của quái nếu mục tiêu hỗ trợ IStatusReceiver
            if (targetTransform.TryGetComponent<IStatusReceiver>(out var receiver))
            {
                receiver.ApplyPull(attacker.transform.position, _pullStrength, 1f);
            }
        }
    }
}
