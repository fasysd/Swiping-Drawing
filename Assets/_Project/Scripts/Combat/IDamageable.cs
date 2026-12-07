namespace Swiping.Combat
{
    public interface IDamageable
    {
        int CurrentLevel { get; }
        bool IsDead { get; }
        DamageResult TakeDamage(DamagePayload payload);
    }
}
