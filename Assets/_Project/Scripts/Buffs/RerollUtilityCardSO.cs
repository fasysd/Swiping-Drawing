using UnityEngine;

namespace Swiping.Buffs
{
    [CreateAssetMenu(fileName = "RerollUtilityCard", menuName = "Swiping/Buffs/Reroll Utility Card")]
    public class RerollUtilityCardSO : BuffCardSO
    {
        [Header("Cấu hình Thẻ Tiện Ích")]
        [SerializeField] private int _bonusRerolls = 3;

        public int BonusRerolls => _bonusRerolls;
        public override BuffCardCategory Category => BuffCardCategory.Utility;
        public override BuffCardVisualType VisualType => BuffCardVisualType.Utility;

        public override bool IsEligible(BuffContext context)
        {
            // Bước 1: Thẻ tiện ích +3 Làm mới luôn hợp lệ và không giới hạn số lần nhận
            return context.DeckController != null;
        }

        public override void Apply(BuffContext context)
        {
            // Bước 1: Cộng thêm lượt Làm mới vào kho Reroll của trận đấu
            if (context.DeckController != null)
            {
                context.DeckController.AddRerolls(_bonusRerolls);
            }
        }
    }
}
