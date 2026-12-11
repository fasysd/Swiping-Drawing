using Swiping.Player;
using UnityEngine;

namespace Swiping.Buffs
{
    [CreateAssetMenu(fileName = "StatBuffCard", menuName = "Swiping/Buffs/Stat Buff Card")]
    public class StatBuffCardSO : BuffCardSO
    {
        [Header("Cấu hình Thẻ Chỉ Số")]
        [SerializeField] private StatType _statType;
        [SerializeField] private float _fixedBonus = 5f;
        [SerializeField] private float _bonusCurrentHpIfMaxHp = 25f;

        public StatType StatType => _statType;
        public float FixedBonus => _fixedBonus;
        public override BuffCardCategory Category => BuffCardCategory.Stat;
        public override BuffCardVisualType VisualType => BuffCardVisualType.Stat;

        public override bool IsEligible(BuffContext context)
        {
            // Bước 1: Kiểm tra chỉ số có chạm trần cứng (CDR >= 50% hoặc CritChance >= 100%) hay chưa
            if (context.PlayerStats == null)
            {
                return false;
            }

            return !context.PlayerStats.IsStatAtCap(_statType);
        }

        public override void Apply(BuffContext context)
        {
            // Bước 1: Cộng giá trị buff cố định vào PlayerStats
            if (context.PlayerStats == null)
            {
                return;
            }

            context.PlayerStats.AddStatBonus(_statType, _fixedBonus);

            // Bước 2: Riêng thẻ MaxHP đồng thời hồi thêm +25 HP hiện tại theo GDD
            if (_statType == StatType.MaxHP && context.PlayerHealth != null && _bonusCurrentHpIfMaxHp > 0f)
            {
                context.PlayerHealth.Heal(_bonusCurrentHpIfMaxHp);
            }
        }
    }
}
