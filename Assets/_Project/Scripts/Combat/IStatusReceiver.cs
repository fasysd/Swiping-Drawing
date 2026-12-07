using UnityEngine;

namespace Swiping.Combat
{
    public interface IStatusReceiver
    {
        void ApplyKnockback(Vector3 directionXZ, float force);
        void ApplyStun(float duration);
        void ApplySlow(float slowRatio, float duration);
        void ApplyPull(Vector3 targetCenterXZ, float pullSpeed, float deltaTime);
    }
}
