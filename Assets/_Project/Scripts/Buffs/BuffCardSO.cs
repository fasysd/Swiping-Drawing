using Swiping.Core.Localization;
using UnityEngine;

namespace Swiping.Buffs
{
    public abstract class BuffCardSO : ScriptableObject
    {
        [Header("Thông tin Thẻ chung (Tiếng Việt)")]
        [SerializeField] private string _cardId;
        [SerializeField] private string _title;
        [SerializeField] [TextArea(2, 4)] private string _description;
        [SerializeField] private Sprite _icon;

        [Header("Thông tin Thẻ chung (English)")]
        [SerializeField] private string _titleEn;
        [SerializeField] [TextArea(2, 4)] private string _descriptionEn;

        public string CardId => _cardId;
        public string Title => LocalizationService.CurrentLanguage == GameLanguage.English && !string.IsNullOrWhiteSpace(_titleEn) ? _titleEn : _title;
        public string Description => LocalizationService.CurrentLanguage == GameLanguage.English && !string.IsNullOrWhiteSpace(_descriptionEn) ? _descriptionEn : _description;
        public Sprite Icon => _icon;

        public abstract BuffCardCategory Category { get; }
        public abstract BuffCardVisualType VisualType { get; }
        public virtual int MaxDisplayLevels => 1;
        public abstract bool IsEligible(BuffContext context);
        public abstract void Apply(BuffContext context);

        public virtual string GetDescriptionForLevel(int level)
        {
            // Bước 1: Trả về mô tả mặc định theo ngôn ngữ hiện tại cho thẻ 1 cấp
            return Description;
        }

        public virtual string GetDescription(BuffContext context)
        {
            // Bước 1: Trả về mô tả mặc định theo ngôn ngữ hiện tại; lớp con có thể ghi đè theo cấp độ mục tiêu
            return Description;
        }

        public virtual string GetRuntimeDetailText(BuffContext context)
        {
            // Bước 1: Cho phép lớp con bổ sung thông tin động như cấp thẻ hiện tại
            return string.Empty;
        }
    }
}
