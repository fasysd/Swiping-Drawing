using System;

namespace Swiping.Combat
{
    public interface IDamageable
    {
        int CurrentLevel { get; }
        bool IsDead { get; }
        event Action<IDamageable> OnDeath;
        DamageResult TakeDamage(DamagePayload payload);
    }
}
