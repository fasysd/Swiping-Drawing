using UnityEngine;

namespace Swiping.Player
{
    [CreateAssetMenu(fileName = "PlayerStatsConfig", menuName = "Swiping/Player/Stats Config")]
    public class PlayerStatsConfigSO : ScriptableObject
    {
        [Header("Quy đổi Không gian 2.5D")]
        [SerializeField] private float _pixelsPerUnit = 100f;

        [Header("Giá trị Level 1")]
        [SerializeField] private float _baseMaxHP = 100f;
        [SerializeField] private float _baseHPRegen = 0.5f;
        [SerializeField] private float _baseArmor = 0f;
        [SerializeField] private float _baseMoveSpeedPx = 350f;
        [SerializeField] private float _baseATK = 20f;
        [SerializeField] private float _baseCritChance = 0.05f;
        [SerializeField] private float _baseCritDamage = 1.50f;
        [SerializeField] private float _baseMaxInk = 100f;
        [SerializeField] private float _baseInkRegen = 10f;
        [SerializeField] private float _baseSkillPower = 1.00f;
        [SerializeField] private float _baseCooldownReduction = 0f;

        [Header("Tăng trưởng mỗi Cấp")]
        [SerializeField] private float _growthMaxHP = 5f;
        [SerializeField] private float _growthHPRegen = 0.05f;
        [SerializeField] private float _growthArmor = 0.5f;
        [SerializeField] private float _growthMoveSpeedPx = 0f;
        [SerializeField] private float _growthATK = 1.5f;
        [SerializeField] private float _growthCritChance = 0.002f;
        [SerializeField] private float _growthCritDamage = 0f;
        [SerializeField] private float _growthMaxInk = 1.5f;
        [SerializeField] private float _growthInkRegen = 0.25f;
        [SerializeField] private float _growthSkillPower = 0.015f;
        [SerializeField] private float _growthCooldownReduction = 0f;

        [Header("Trần cứng (Hard Caps)")]
        [SerializeField] private float _maxCritChance = 1.00f;
        [SerializeField] private float _maxCooldownReduction = 0.50f;

        public float PixelsPerUnit => Mathf.Max(1f, _pixelsPerUnit);
        public float MaxCritChance => _maxCritChance;
        public float MaxCooldownReduction => _maxCooldownReduction;

        public float GetBaseAtLevel(StatType statType, int level)
        {
            // Bước 1: Tính số bậc tăng trưởng từ Level 1
            int steps = Mathf.Max(0, level - 1);

            // Bước 2: Trả về giá trị gốc ở cấp độ tương ứng
            switch (statType)
            {
                case StatType.MaxHP:
                    return _baseMaxHP + _growthMaxHP * steps;
                case StatType.HPRegen:
                    return _baseHPRegen + _growthHPRegen * steps;
                case StatType.Armor:
                    return Mathf.Floor(_baseArmor + _growthArmor * steps);
                case StatType.MoveSpeed:
                    return _baseMoveSpeedPx + _growthMoveSpeedPx * steps;
                case StatType.ATK:
                    return _baseATK + _growthATK * steps;
                case StatType.CritChance:
                    return _baseCritChance + _growthCritChance * steps;
                case StatType.CritDamage:
                    return _baseCritDamage + _growthCritDamage * steps;
                case StatType.MaxInk:
                    return _baseMaxInk + _growthMaxInk * steps;
                case StatType.InkRegen:
                    return _baseInkRegen + _growthInkRegen * steps;
                case StatType.SkillPower:
                    return _baseSkillPower + _growthSkillPower * steps;
                case StatType.CooldownReduction:
                    return _baseCooldownReduction + _growthCooldownReduction * steps;
                default:
                    return 0f;
            }
        }
    }
}
