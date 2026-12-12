using UnityEngine;

namespace Swiping.Buffs
{
    public abstract class BuffCardSO : ScriptableObject
    {
        [Header("Thông tin Thẻ chung")]
        [SerializeField] private string _cardId;
        [SerializeField] private string _title;
        [SerializeField] [TextArea(2, 4)] private string _description;
        [SerializeField] private Sprite _icon;

        public string CardId => _cardId;
        public string Title => _title;
        public string Description => _description;
        public Sprite Icon => _icon;

        public abstract BuffCardCategory Category { get; }
        public abstract BuffCardVisualType VisualType { get; }
        public virtual int MaxDisplayLevels => 1;
        public abstract bool IsEligible(BuffContext context);
        public abstract void Apply(BuffContext context);

        public virtual string GetDescriptionForLevel(int level)
        {
            // Bước 1: Trả về mô tả mặc định cho thẻ 1 cấp; thẻ kỹ năng nhiều cấp sẽ ghi đè để lấy mô tả theo cấp
            return _description;
        }

        public virtual string GetDescription(BuffContext context)
        {
            // Bước 1: Trả về mô tả mặc định; lớp con có thể ghi đè để trả về mô tả theo cấp độ mục tiêu
            return _description;
        }

        public virtual string GetRuntimeDetailText(BuffContext context)
        {
            // Bước 1: Cho phép lớp con bổ sung thông tin động như cấp thẻ hiện tại
            return string.Empty;
        }
    }
}
