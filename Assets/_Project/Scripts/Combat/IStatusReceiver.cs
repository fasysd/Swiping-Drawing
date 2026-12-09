using UnityEngine;

namespace Swiping.Combat
{
    public interface IStatusReceiver
    {
        bool IsStunned { get; }
        void ApplyKnockback(Vector3 directionXZ, float force);
        void ApplyStun(float duration, bool resetTimer = false);
        void ApplySlow(float slowRatio, float duration);
        void ApplyPull(Vector3 targetCenterXZ, float pullSpeed, float deltaTime);
    }
}
