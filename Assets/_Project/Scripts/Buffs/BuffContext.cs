using Swiping.Player;
using Swiping.Skills;

namespace Swiping.Buffs
{
    public struct BuffContext
    {
        public PlayerStats PlayerStats;
        public PlayerHealthAndShield PlayerHealth;
        public DrawSkillExecutor SkillExecutor;
        public BuffDeckController DeckController;
    }
}
