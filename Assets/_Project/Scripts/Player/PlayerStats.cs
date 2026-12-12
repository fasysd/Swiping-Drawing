using System;
using System.Collections.Generic;
using UnityEngine;

namespace Swiping.Player
{
    public class PlayerStats : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private PlayerStatsConfigSO _config;
        [SerializeField] private PlayerExperience _experience;

        private readonly Dictionary<StatType, float> _flatBonuses = new Dictionary<StatType, float>();

        public float MaxHP => GetStat(StatType.MaxHP);
        public float HPRegen => GetStat(StatType.HPRegen);
        public float Armor => GetStat(StatType.Armor);
        public float MoveSpeedPixels => GetStat(StatType.MoveSpeed);
        public float MoveSpeedUnits => _config != null ? MoveSpeedPixels / _config.PixelsPerUnit : 0f;
        public float ATK => GetStat(StatType.ATK);
        public float CritChance => GetStat(StatType.CritChance);
        public float CritDamage => GetStat(StatType.CritDamage);
        public float MaxInk => GetStat(StatType.MaxInk);
        public float InkRegen => GetStat(StatType.InkRegen);
        public float SkillPower => GetStat(StatType.SkillPower);
        public float CooldownReduction => GetStat(StatType.CooldownReduction);

        public event Action OnStatsChanged;

        private void Awake()
        {
            // Bước 1: Kiểm tra cấu hình chỉ số và thành phần kinh nghiệm từ Inspector
            if (_config == null)
            {
                Debug.LogError($"[{nameof(PlayerStats)}] Thiếu PlayerStatsConfigSO trên {gameObject.name}. Hãy gán trong Inspector.", this);
                enabled = false;
                return;
            }

            if (_experience == null)
            {
                Debug.LogError($"[{nameof(PlayerStats)}] Thiếu PlayerExperience trên {gameObject.name}. Hãy gán trong Inspector.", this);
                enabled = false;
                return;
            }

            // Bước 2: Khởi tạo từ điển cộng dồn buff cho toàn bộ 11 chỉ số
            foreach (StatType statType in Enum.GetValues(typeof(StatType)))
            {
                _flatBonuses[statType] = 0f;
            }
        }

        private void OnEnable()
        {
            // Bước 1: Lắng nghe sự kiện lên cấp để cập nhật lại toàn bộ chỉ số
            if (_experience != null)
            {
                _experience.OnLevelUp += HandleLevelUp;
            }
        }

        private void OnDisable()
        {
            // Bước 1: Hủy đăng ký sự kiện khi component bị tắt
            if (_experience != null)
            {
                _experience.OnLevelUp -= HandleLevelUp;
            }
        }

        public float GetBaseStatAtCurrentLevel(StatType statType)
        {
            // Bước 1: Lấy chỉ số gốc theo cấp độ hiện tại của nhân vật (chưa cộng thẻ buff)
            int level = _experience != null ? _experience.Level : 1;
            return _config != null ? _config.GetBaseAtLevel(statType, level) : 0f;
        }

        public float GetFlatBonus(StatType statType)
        {
            // Bước 1: Lấy tổng giá trị cộng thêm từ các thẻ buff chỉ số đã thu thập
            return _flatBonuses.TryGetValue(statType, out float bonus) ? bonus : 0f;
        }

        public float GetStat(StatType statType)
        {
            // Bước 1: Lấy chỉ số gốc theo cấp hiện tại của nhân vật
            int level = _experience != null ? _experience.Level : 1;
            float baseValue = _config.GetBaseAtLevel(statType, level);
            float bonusValue = _flatBonuses.TryGetValue(statType, out float bonus) ? bonus : 0f;
            float rawTotal = baseValue + bonusValue;

            // Bước 2: Áp dụng làm tròn và trần cứng theo quy tắc từng loại chỉ số
            if (statType == StatType.Armor)
            {
                return Mathf.Floor(rawTotal);
            }

            if (statType == StatType.CritChance)
            {
                return Mathf.Clamp(rawTotal, 0f, _config.MaxCritChance);
            }

            if (statType == StatType.CooldownReduction)
            {
                return Mathf.Clamp(rawTotal, 0f, _config.MaxCooldownReduction);
            }

            return Mathf.Max(0f, rawTotal);
        }

        public void AddStatBonus(StatType statType, float amount)
        {
            // Bước 1: Cộng dồn giá trị buff phẳng vào chỉ số tương ứng
            if (!_flatBonuses.ContainsKey(statType))
            {
                _flatBonuses[statType] = 0f;
            }

            _flatBonuses[statType] += amount;

            // Bước 2: Thông báo các hệ thống liên quan (HP, Ink, Movement, UI) cập nhật
            OnStatsChanged?.Invoke();
        }

        public bool IsStatAtCap(StatType statType)
        {
            // Bước 1: Kiểm tra giới hạn cứng riêng của CritChance (100%) và CDR (50%)
            if (statType == StatType.CritChance)
            {
                return CritChance >= _config.MaxCritChance - 0.0001f;
            }

            if (statType == StatType.CooldownReduction)
            {
                return CooldownReduction >= _config.MaxCooldownReduction - 0.0001f;
            }

            return false;
        }

        private void HandleLevelUp(int newLevel)
        {
            // Bước 1: Thông báo chỉ số nhân vật đã thay đổi sau khi lên cấp
            OnStatsChanged?.Invoke();
        }
    }
}
