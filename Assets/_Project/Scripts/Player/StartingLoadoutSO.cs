using System;
using Swiping.Buffs;
using Swiping.Skills;
using Swiping.Skills.Slash;
using UnityEngine;

namespace Swiping.Player
{
    [CreateAssetMenu(fileName = "StartingLoadout", menuName = "Swiping/Player/Starting Loadout")]
    public class StartingLoadoutSO : ScriptableObject
    {
        [Header("Thẻ Kỹ Năng Khởi Đầu Mặc Định (Tùy chọn)")]
        [SerializeField] private SlashSkillBuffCardSO _defaultSlashCard;
        [SerializeField] private SkillBuffCardSO _defaultDrawCard;

        [NonSerialized] private bool _hasRuntimeSlashSelection;
        [NonSerialized] private SlashSkillBuffCardSO _runtimeSlashCard;
        [NonSerialized] private bool _hasRuntimeDrawSelection;
        [NonSerialized] private SkillBuffCardSO _runtimeDrawCard;

        public SlashSkillBuffCardSO SelectedSlashCard
        {
            get
            {
                // Bước 1: Ưu tiên lựa chọn trong phiên chơi hiện tại; nếu chưa chỉnh thì dùng thẻ mặc định
                return _hasRuntimeSlashSelection ? _runtimeSlashCard : _defaultSlashCard;
            }
        }

        public SkillBuffCardSO SelectedDrawCard
        {
            get
            {
                // Bước 1: Ưu tiên lựa chọn trong phiên chơi hiện tại; nếu chưa chỉnh thì dùng thẻ mặc định
                return _hasRuntimeDrawSelection ? _runtimeDrawCard : _defaultDrawCard;
            }
        }

        public SlashSkillDataSO SelectedSlashSkillData => SelectedSlashCard != null ? SelectedSlashCard.TargetSkill : null;
        public DrawSkillDataSO SelectedDrawSkillData => SelectedDrawCard != null ? SelectedDrawCard.TargetSkill : null;

        public void SetSelectedSlashCard(SlashSkillBuffCardSO card)
        {
            // Bước 1: Ghi nhận thẻ Chém khởi đầu cho phiên chơi (null = từ bỏ, không mang thẻ)
            _hasRuntimeSlashSelection = true;
            _runtimeSlashCard = card;
        }

        public void SetSelectedDrawCard(SkillBuffCardSO card)
        {
            // Bước 1: Ghi nhận thẻ Vẽ khởi đầu cho phiên chơi (null = từ bỏ, không mang thẻ)
            _hasRuntimeDrawSelection = true;
            _runtimeDrawCard = card;
        }

        public void ResetToDefaults()
        {
            // Bước 1: Khôi phục lựa chọn runtime về giá trị mặc định cấu hình trong Inspector
            _hasRuntimeSlashSelection = false;
            _runtimeSlashCard = null;
            _hasRuntimeDrawSelection = false;
            _runtimeDrawCard = null;
        }
    }
}
