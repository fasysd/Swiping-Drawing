using Swiping.Combat;
using UnityEngine;

namespace Swiping.Enemies
{
    public abstract class EnemyMeleeHitEffectBase : MonoBehaviour
    {
        public abstract void OnMeleeHit(
            EnemyController attacker,
            Transform targetTransform,
            IDamageable targetDamageable,
            DamageResult hitResult);
    }
}
