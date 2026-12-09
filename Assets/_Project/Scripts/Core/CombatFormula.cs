using UnityEngine;

namespace Swiping.Core
{
    public struct EnemyComputedStats
    {
        public float MaxHP;
        public float ATK;
        public float Armor;
        public float MoveSpeed;
    }

    public static class CombatFormula
    {
        public static float CalculateLevelModifier(int attackerLevel, int targetLevel)
        {
            // Bước 1: Tính hệ số chênh lệch cấp độ và kẹp trong khoảng [0.40, 1.80]
            return Mathf.Clamp(1f - 0.03f * (attackerLevel - targetLevel), 0.40f, 1.80f);
        }

        public static float CalculateDamageReduction(float targetArmor, int attackerLevel, int targetLevel, float armorPenetrationRatio = 0f)
        {
            // Bước 1: Áp dụng tỉ lệ xuyên giáp (nếu có) trước khi nhân hệ số cấp độ
            float pen = Mathf.Clamp01(armorPenetrationRatio);
            float armorAfterPen = Mathf.Max(0f, targetArmor * (1f - pen));

            // Bước 2: Tính giáp hiệu dụng theo chênh lệch cấp độ
            float levelMod = CalculateLevelModifier(attackerLevel, targetLevel);
            float armorEffective = armorAfterPen * levelMod;

            // Bước 3: Tính tỉ lệ giảm sát thương theo công thức trần 75%
            if (armorEffective <= 0f)
            {
                return 0f;
            }

            return Mathf.Min(0.75f, armorEffective / (armorEffective + 80f));
        }

        public static float CalculateSlashDamage(float atk, float critMultiplier, float drEnemy)
        {
            // Bước 1: Sát thương Vuốt = ATK * Crit_Multiplier * (1 - DR_enemy)
            return Mathf.Max(0f, atk * critMultiplier * (1f - Mathf.Clamp01(drEnemy)));
        }

        public static float CalculateSkillDamage(
            float atk,
            float skillPower,
            float skillCoeff,
            float scaleBonus,
            float drEnemy,
            float critMultiplier)
        {
            // Bước 1: Sát thương Kỹ năng = ATK * Skill_Power * Skill_Coeff * Scale_Bonus * (1 - DR_enemy) * Crit_Multiplier
            return Mathf.Max(0f, atk * skillPower * skillCoeff * scaleBonus * (1f - Mathf.Clamp01(drEnemy)) * critMultiplier);
        }

        public static float CalculateEnemyDamageToPlayer(float enemyAtk, float drPlayer)
        {
            // Bước 1: Đảm bảo mỗi đòn trúng từ quái gây tối thiểu 1 sát thương
            return Mathf.Max(1f, enemyAtk * (1f - Mathf.Clamp01(drPlayer)));
        }

        public static float CalculateScaleBonus(float drawnSize, float minSize, float maxSize)
        {
            // Bước 1: Chuẩn hóa kích cỡ vẽ trong khoảng [minSize, maxSize]
            if (maxSize <= minSize)
            {
                return 1f;
            }

            float t = Mathf.Clamp01((drawnSize - minSize) / (maxSize - minSize));

            // Bước 2: Cộng tối đa +45% sát thương theo kích cỡ vẽ
            return 1f + 0.45f * t;
        }

        public static int CalculateExpNext(int currentLevel)
        {
            // Bước 1: Tính lượng EXP cần để tăng từ currentLevel lên currentLevel + 1 (mục tiêu ~5 phút đạt Lv.30)
            int lvMinusOne = Mathf.Max(0, currentLevel - 1);
            float rawExp = 65f + 32f * lvMinusOne + 1.15f * lvMinusOne * lvMinusOne;
            return Mathf.FloorToInt(rawExp);
        }

        public static EnemyComputedStats CalculateEnemyStats(float baseHp, float baseAtk, float baseArmor, float baseSpeed, int enemyLevel)
        {
            // Bước 1: Tính chỉ số quái vật theo hàm đa thức bậc 2 (độ dốc tăng mạnh ở level cao)
            int lvMinusOne = Mathf.Max(0, enemyLevel - 1);
            float lvSq = lvMinusOne * lvMinusOne;
            return new EnemyComputedStats
            {
                MaxHP = baseHp * (1f + 0.12f * lvMinusOne + 0.025f * lvSq),
                ATK = baseAtk * (1f + 0.075f * lvMinusOne + 0.022f * lvSq),
                Armor = baseArmor + Mathf.FloorToInt(0.65f * lvMinusOne),
                MoveSpeed = Mathf.Min(345f, 1.8f * lvMinusOne)
            };
        }

        public static float CalculateEnemyExpReward(int enemyLevel, bool isElite)
        {
            // Bước 1: Tính thưởng EXP cơ bản và nhân 5 nếu là quái Tinh nhuệ
            int lvMinusOne = Mathf.Max(0, enemyLevel - 1);
            float normalExp = 15f + 2.5f * lvMinusOne;
            return normalExp * (isElite ? 5f : 1f);
        }
    }
}
