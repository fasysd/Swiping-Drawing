using Swiping.Combat;
using Swiping.Core;
using Swiping.Player;
using UnityEngine;

namespace Swiping.Skills.Slash
{
    public struct SlashSkillContext
    {
        public SlashSkillDataSO SkillData;
        public SlashHitbox SlashHitbox;
        public PlayerStats PlayerStats;
        public PlayerHealthAndShield PlayerHealth;
        public PlayerExperience PlayerExperience;
        public MatchStateController MatchStateController;
        public Transform WorldEffectContainer;
        public int InitialLevel;
    }
}
