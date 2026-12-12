using Swiping.Combat;
using UnityEngine;

namespace Swiping.Enemies
{
    public class EnemyExtraHitEffect : EnemyMeleeHitEffectBase
    {
        [Header("Extra Hit Settings")]
        [SerializeField] [Range(0f, 1f)] private float _chance = 0.15f;
        [SerializeField] private float _damageMultiplier = 0.5f;

        public override void OnMeleeHit(
            EnemyController attacker,
            Transform targetTransform,
            IDamageable targetDamageable,
            DamageResult hitResult)
        {
            // Bước 1: Kiểm tra kẻ tấn công, mục tiêu còn sống và tung xác suất đánh bồi thêm 1 đòn
            if (attacker == null || targetDamageable == null || targetDamageable.IsDead || _damageMultiplier <= 0f || Random.value >= _chance)
            {
                return;
            }

            // Bước 2: Gây thêm sát thương bằng tỉ lệ ATK cấu hình
            DamagePayload extraPayload = new DamagePayload
            {
                RawDamage = attacker.CurrentATK * _damageMultiplier,
                AttackerLevel = attacker.CurrentLevel,
                IsCritical = false,
                ArmorPenetrationRatio = 0f
            };
            targetDamageable.TakeDamage(extraPayload);
        }
    }
}
