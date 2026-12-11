using Swiping.Skills;
using UnityEngine;

namespace Swiping.Buffs
{
    [CreateAssetMenu(fileName = "SkillBuffCard", menuName = "Swiping/Buffs/Skill Buff Card")]
    public class SkillBuffCardSO : BuffCardSO
    {
        [Header("Cấu hình Thẻ Kỹ Năng")]
        [SerializeField] private DrawSkillDataSO _targetSkill;
        [SerializeField] private int _maxStacks = 5;

        public DrawSkillDataSO TargetSkill => _targetSkill;
        public int MaxStacks => _maxStacks;
        public override BuffCardCategory Category => BuffCardCategory.Skill;
        public override BuffCardVisualType VisualType => BuffCardVisualType.DrawSkill;

        public override bool IsEligible(BuffContext context)
        {
            // Bước 1: Chỉ cho phép xuất hiện khi số thẻ hiện có của kỹ năng < MaxStacks (5)
            if (_targetSkill == null || context.SkillExecutor == null)
            {
                return false;
            }

            return context.SkillExecutor.GetSkillCardCount(_targetSkill) < _maxStacks;
        }

        public override void Apply(BuffContext context)
        {
            // Bước 1: Mở khóa hoặc nâng cấp kỹ năng mục tiêu thêm +1 thẻ
            if (_targetSkill == null || context.SkillExecutor == null)
            {
                return;
            }

            context.SkillExecutor.AddSkillCard(_targetSkill);
        }

        public override string GetRuntimeDetailText(BuffContext context)
        {
            // Bước 1: Hiển thị tiến độ mở khóa / nâng cấp hiện tại (ví dụ: Mới hoặc Lv.2 -> Lv.3)
            if (_targetSkill == null || context.SkillExecutor == null)
            {
                return string.Empty;
            }

            int current = context.SkillExecutor.GetSkillCardCount(_targetSkill);
            return current == 0 ? $"Mở khóa ({_targetSkill.ShapeLabel})" : $"Nâng cấp Lv.{current} -> Lv.{current + 1}/{_maxStacks}";
        }
    }
}
