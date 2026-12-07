using Swiping.Player;
using UnityEngine;

namespace Swiping.Skills
{
    public struct SkillCastContext
    {
        public DrawSkillDataSO SkillData;
        public int CardCount;
        public float ClampedWorldSize;
        public float ScaleBonus;
        public Vector3 CenterXZ;
        public PlayerStats PlayerStats;
        public PlayerHealthAndShield PlayerHealth;
        public int AttackerLevel;
    }
}
