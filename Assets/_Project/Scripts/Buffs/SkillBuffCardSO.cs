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
        [SerializeField] [TextArea(2, 5)] private string[] _levelDescriptions = new string[5];

        public DrawSkillDataSO TargetSkill => _targetSkill;
        public int MaxStacks => _maxStacks;
        public override int MaxDisplayLevels => Mathf.Max(1, _maxStacks);
        public override BuffCardCategory Category => BuffCardCategory.Skill;
        public override BuffCardVisualType VisualType => BuffCardVisualType.DrawSkill;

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

        public override string GetDescription(BuffContext context)
        {
            // Bước 1: Xác định cấp độ kỹ năng sau khi người chơi chọn thẻ này (current + 1)
            if (_targetSkill == null || context.SkillExecutor == null)
            {
                return base.GetDescription(context);
            }

            int current = context.SkillExecutor.GetSkillCardCount(_targetSkill);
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
