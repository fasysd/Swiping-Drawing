using Swiping.Skills.Slash;
using UnityEngine;

namespace Swiping.Buffs
{
    [CreateAssetMenu(fileName = "SlashSkillBuffCard", menuName = "Swiping/Buffs/Slash Skill Buff Card")]
    public class SlashSkillBuffCardSO : BuffCardSO
    {
        [Header("Cấu hình Thẻ Kỹ Năng Chém")]
        [SerializeField] private SlashSkillDataSO _targetSkill;
        [SerializeField] private int _maxStacks = 5;

        public SlashSkillDataSO TargetSkill => _targetSkill;
        public int MaxStacks => _maxStacks;
        public override BuffCardCategory Category => BuffCardCategory.Skill;
        public override BuffCardVisualType VisualType => BuffCardVisualType.SlashSkill;

        public override bool IsEligible(BuffContext context)
        {
            // Bước 1: Chỉ cho phép xuất hiện khi số thẻ hiện có của kỹ năng chém < MaxStacks (5)
            if (_targetSkill == null || context.SlashSkillExecutor == null)
            {
                return false;
            }

            return context.SlashSkillExecutor.GetSkillCardCount(_targetSkill) < _maxStacks;
        }

        public override void Apply(BuffContext context)
        {
            // Bước 1: Mở khóa hoặc nâng cấp kỹ năng chém mục tiêu thêm +1 thẻ
            if (_targetSkill == null || context.SlashSkillExecutor == null)
            {
                return;
            }

            context.SlashSkillExecutor.AddSkillCard(_targetSkill);
        }

        public override string GetRuntimeDetailText(BuffContext context)
        {
            // Bước 1: Hiển thị tiến độ mở khóa / nâng cấp hiện tại (Mở khóa hoặc Lv.X -> Lv.Y/5)
            if (_targetSkill == null || context.SlashSkillExecutor == null)
            {
                return string.Empty;
            }

            int current = context.SlashSkillExecutor.GetSkillCardCount(_targetSkill);
            return current == 0
                ? $"Mở khóa ({_targetSkill.DisplayName})"
                : $"Nâng cấp Lv.{current} -> Lv.{current + 1}/{_maxStacks}";
        }
    }
}
