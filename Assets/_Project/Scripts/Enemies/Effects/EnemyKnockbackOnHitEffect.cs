using Swiping.Combat;
using UnityEngine;

namespace Swiping.Enemies
{
    public class EnemyKnockbackOnHitEffect : EnemyMeleeHitEffectBase
    {
        [Header("Knockback Settings")]
        [SerializeField] [Range(0f, 1f)] private float _chance = 0.15f;
        [SerializeField] private float _knockbackForce = 8f;

        public override void OnMeleeHit(
            EnemyController attacker,
            Transform targetTransform,
            IDamageable targetDamageable,
            DamageResult hitResult)
        {
            // Bước 1: Kiểm tra kẻ tấn công/mục tiêu hợp lệ và tung xác suất đẩy lùi
            if (attacker == null || targetTransform == null || _knockbackForce <= 0f || Random.value >= _chance)
            {
                return;
            }

            // Bước 2: Tính hướng đẩy lùi theo hướng tấn công trên mặt phẳng XZ và áp dụng lên mục tiêu
            if (targetTransform.TryGetComponent<IStatusReceiver>(out var receiver))
            {
                Vector3 dirXZ = targetTransform.position - attacker.transform.position;
                dirXZ.y = 0f;
                if (dirXZ.sqrMagnitude <= 0.0001f)
                {
                    dirXZ = attacker.transform.forward;
                    dirXZ.y = 0f;
                }

                if (dirXZ.sqrMagnitude > 0.0001f)
                {
                    receiver.ApplyKnockback(dirXZ.normalized, _knockbackForce);
                }
            }
        }
    }
}
