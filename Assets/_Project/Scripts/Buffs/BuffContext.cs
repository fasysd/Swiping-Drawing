using Swiping.Player;
using Swiping.Skills;
using Swiping.Skills.Slash;

namespace Swiping.Buffs
{
    public struct BuffContext
    {
        public PlayerStats PlayerStats;
        public PlayerHealthAndShield PlayerHealth;
        public DrawSkillExecutor SkillExecutor;
        public SlashSkillExecutor SlashSkillExecutor;
        public BuffDeckController DeckController;
    }
}
