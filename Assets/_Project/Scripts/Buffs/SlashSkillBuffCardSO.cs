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
        [SerializeField] [TextArea(2, 5)] private string[] _levelDescriptions = new string[5];

        public SlashSkillDataSO TargetSkill => _targetSkill;
        public int MaxStacks => _maxStacks;
        public override int MaxDisplayLevels => Mathf.Max(1, _maxStacks);
        public override BuffCardCategory Category => BuffCardCategory.Skill;
        public override BuffCardVisualType VisualType => BuffCardVisualType.SlashSkill;

        public override string GetDescriptionForLevel(int level)
        {
            // Bước 1: Chuẩn hóa chỉ số cấp độ trong khoảng [1.._maxStacks]
            int clampedLevel = Mathf.Clamp(level, 1, Mathf.Max(1, _maxStacks));
            int index = clampedLevel - 1;

            // Bước 2: Trả về mô tả tương ứng với cấp độ yêu cầu nếu đã cấu hình, ngược lại dùng mô tả mặc định
            if (_levelDescriptions != null && index >= 0 && index < _levelDescriptions.Length && !string.IsNullOrWhiteSpace(_levelDescriptions[index]))
            {
                return _levelDescriptions[index];
            }

            return base.GetDescriptionForLevel(level);
        }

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

        public override string GetDescription(BuffContext context)
        {
            // Bước 1: Xác định cấp độ kỹ năng chém sau khi người chơi chọn thẻ này (current + 1)
            if (_targetSkill == null || context.SlashSkillExecutor == null)
            {
                return base.GetDescription(context);
            }

            int current = context.SlashSkillExecutor.GetSkillCardCount(_targetSkill);
            int nextLevel = Mathf.Clamp(current + 1, 1, _maxStacks);
            int index = nextLevel - 1;

            // Bước 2: Trả về mô tả riêng của cấp độ mục tiêu nếu đã cấu hình, ngược lại dùng mô tả mặc định
            if (_levelDescriptions != null && index >= 0 && index < _levelDescriptions.Length && !string.IsNullOrWhiteSpace(_levelDescriptions[index]))
            {
                return _levelDescriptions[index];
            }

            return base.GetDescription(context);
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
