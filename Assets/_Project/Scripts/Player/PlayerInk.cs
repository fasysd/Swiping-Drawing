using System;
using System.Collections.Generic;
using Swiping.Core;
using UnityEngine;

namespace Swiping.Player
{
    public class PlayerInk : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private PlayerStats _stats;
        [SerializeField] private MatchStateController _matchStateController;

        private readonly HashSet<object> _regenPauseSources = new HashSet<object>();

        public float CurrentInk { get; private set; }
        public float MaxInk => _stats != null ? _stats.MaxInk : 100f;
        public bool IsRegenPaused => _regenPauseSources.Count > 0;

        public event Action<float, float, bool> OnInkChanged;
        public event Action OnInkDepleted;

        private void Awake()
        {
            // Bước 1: Kiểm tra các tham chiếu bắt buộc từ Inspector
            if (_stats == null || _matchStateController == null)
            {
                Debug.LogError($"[{nameof(PlayerInk)}] Thiếu tham chiếu _stats hoặc _matchStateController trên {gameObject.name}. Hãy gán trong Inspector.", this);
                enabled = false;
                return;
            }

            // Bước 2: Khởi tạo bình mực đầy khi vào trận
            CurrentInk = _stats.MaxInk;
            _regenPauseSources.Clear();
        }

        private void OnEnable()
        {
            // Bước 1: Đồng bộ lại giới hạn MaxInk khi chỉ số nhân vật thay đổi
            if (_stats != null)
            {
                _stats.OnStatsChanged += HandleStatsChanged;
            }
        }

        private void OnDisable()
        {
            // Bước 1: Hủy đăng ký sự kiện khi tắt component
            if (_stats != null)
            {
                _stats.OnStatsChanged -= HandleStatsChanged;
            }
        }

        private void Start()
        {
            // Bước 1: Phát trạng thái mực ban đầu cho HUD
            OnInkChanged?.Invoke(CurrentInk, MaxInk, IsRegenPaused);
        }

        private void Update()
        {
            // Bước 1: Chỉ hồi mực khi trận đấu đang Playing và không ở trạng thái đang Vẽ
            if (_matchStateController.CurrentState != MatchState.Playing || IsRegenPaused)
            {
                return;
            }

            if (CurrentInk < MaxInk && _stats.InkRegen > 0f)
            {
                CurrentInk = Mathf.Min(MaxInk, CurrentInk + _stats.InkRegen * Time.deltaTime);
                OnInkChanged?.Invoke(CurrentInk, MaxInk, IsRegenPaused);
            }
        }

        public void SetRegenPaused(bool isPaused)
        {
            // Bước 1: Hỗ trợ gọi tương thích ngược bằng nguồn mặc định là chính PlayerInk
            SetRegenPaused(this, isPaused);
        }

        public void SetRegenPaused(object source, bool isPaused)
        {
            // Bước 1: Ghi nhận hoặc gỡ bỏ nguồn đang tạm dừng hồi mực (tránh xung đột giữa Vẽ và Giảm tốc thời không)
            object key = source ?? this;
            bool wasPaused = IsRegenPaused;

            if (isPaused)
            {
                _regenPauseSources.Add(key);
            }
            else
            {
                _regenPauseSources.Remove(key);
            }

            if (wasPaused != IsRegenPaused)
            {
                OnInkChanged?.Invoke(CurrentInk, MaxInk, IsRegenPaused);
            }
        }

        public bool TryConsumeInk(float amount)
        {
            // Bước 1: Kiểm tra lượng mực cần tiêu thụ có hợp lệ không
            if (amount <= 0f)
            {
                return CurrentInk > 0f;
            }

            // Bước 2: Trừ lượng mực tiêu thụ theo độ dài nét vẽ, báo cạn nếu chạm 0
            CurrentInk = Mathf.Max(0f, CurrentInk - amount);
            OnInkChanged?.Invoke(CurrentInk, MaxInk, IsRegenPaused);

            if (CurrentInk <= 0f)
            {
                OnInkDepleted?.Invoke();
                return false;
            }

            return true;
        }

        public void RestoreInk(float amount)
        {
            // Bước 1: Bỏ qua nếu lượng mực hoàn lại không hợp lệ
            if (amount <= 0f)
            {
                return;
            }

            // Bước 2: Cộng lại mực (không vượt quá MaxInk) và thông báo cho HUD
            CurrentInk = Mathf.Min(MaxInk, CurrentInk + amount);
            OnInkChanged?.Invoke(CurrentInk, MaxInk, IsRegenPaused);
        }

        private void HandleStatsChanged()
        {
            // Bước 1: Kẹp lượng mực hiện tại theo MaxInk mới và cập nhật HUD
            CurrentInk = Mathf.Min(CurrentInk, MaxInk);
            OnInkChanged?.Invoke(CurrentInk, MaxInk, IsRegenPaused);
        }
    }
}
