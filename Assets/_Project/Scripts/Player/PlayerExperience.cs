using System;
using Swiping.Core;
using UnityEngine;

namespace Swiping.Player
{
    public class PlayerExperience : MonoBehaviour
    {
        [Header("Settings")]
        [SerializeField] private int _startingLevel = 1;

        public int Level { get; private set; }
        public float CurrentEXP { get; private set; }
        public int ExpToNextLevel => CombatFormula.CalculateExpNext(Level);

        public event Action<float, int, int> OnExpChanged;
        public event Action<int> OnLevelUp;

        private void Awake()
        {
            // Bước 1: Khởi tạo cấp độ và lượng EXP ban đầu hợp lệ
            Level = Mathf.Max(1, _startingLevel);
            CurrentEXP = 0f;
        }

        private void Start()
        {
            // Bước 1: Phát trạng thái EXP ban đầu để HUD đồng bộ ngay khi vào trận
            OnExpChanged?.Invoke(CurrentEXP, ExpToNextLevel, Level);
        }

        public void AddExp(float amount)
        {
            // Bước 1: Bỏ qua nếu lượng EXP cộng thêm không dương
            if (amount <= 0f)
            {
                return;
            }

            // Bước 2: Cộng EXP và xử lý lên nhiều cấp liên tiếp nếu lượng EXP dư lớn
            CurrentEXP += amount;
            while (CurrentEXP >= ExpToNextLevel)
            {
                CurrentEXP -= ExpToNextLevel;
                Level++;
                OnLevelUp?.Invoke(Level);
            }

            // Bước 3: Phát sự kiện cập nhật thanh EXP trên giao diện
            OnExpChanged?.Invoke(CurrentEXP, ExpToNextLevel, Level);
        }

        [ContextMenu("PlusLevel")]
        private void PlusLevel()
        {
            this.AddExp(ExpToNextLevel);
        }

        [ContextMenu("Plus5Level")]
        private void Plus5Level()
        {
            this.AddExp(ExpToNextLevel);
            this.AddExp(ExpToNextLevel);
            this.AddExp(ExpToNextLevel);
            this.AddExp(ExpToNextLevel);
            this.AddExp(ExpToNextLevel);
        }
    }
}
