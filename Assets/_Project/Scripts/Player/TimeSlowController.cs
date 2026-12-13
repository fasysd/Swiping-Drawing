using Swiping.Core;
using Swiping.Drawing;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Swiping.Player
{
    public class TimeSlowController : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private MatchStateController _matchStateController;
        [SerializeField] private PlayerInk _playerInk;
        [SerializeField] private PlayerHealthAndShield _playerHealth;
        [SerializeField] private DrawingController _drawingController;

        [Header("Input")]
        [SerializeField] private InputActionReference _timeSlowAction;

        [Header("Time Slow Settings")]
        [SerializeField] [Range(0.01f, 1f)] private float _slowTimeScale = 0.1f;
        [SerializeField] [Min(0f)] private float _inkCostPerSecond = 20f;
        [SerializeField] [Min(0f)] private float _minInkToActivate = 1f;
        [SerializeField] [Min(0.1f)] private float _rampIntervalSeconds = 5f;
        [SerializeField] [Min(1f)] private float _rampMultiplierPerStep = 1.25f;

        private bool _isHoldInputActive;
        private bool _isSlowingTime;
        private float _activeSlowElapsed;

        public bool IsSlowingTime => _isSlowingTime;
        public float CurrentInkCostPerSecond
        {
            get
            {
                // Bước 1: Tính số chu kỳ 5s đã trôi qua và nhân lũy tiến x1.25 mỗi chu kỳ
                int steps = _rampIntervalSeconds > 0f
                    ? Mathf.FloorToInt(_activeSlowElapsed / _rampIntervalSeconds)
                    : 0;
                return _inkCostPerSecond * Mathf.Pow(_rampMultiplierPerStep, steps);
            }
        }

        private void Awake()
        {
            // Bước 1: Kiểm tra các tham chiếu hệ thống và Input bắt buộc từ Inspector
            if (_matchStateController == null || _playerInk == null || _playerHealth == null || _drawingController == null)
            {
                Debug.LogError($"[{nameof(TimeSlowController)}] Thiếu tham chiếu (_matchStateController, _playerInk, _playerHealth hoặc _drawingController) trên {gameObject.name}. Hãy gán đầy đủ trong Inspector.", this);
                enabled = false;
                return;
            }

            if (_timeSlowAction == null || _timeSlowAction.action == null)
            {
                Debug.LogError($"[{nameof(TimeSlowController)}] Thiếu _timeSlowAction (InputActionReference) trên {gameObject.name}. Hãy gán trong Inspector.", this);
                enabled = false;
                return;
            }
        }

        private void OnEnable()
        {
            // Bước 1: Đăng ký sự kiện nhấn/thả phím Space và trạng thái trận đấu / vẽ
            _timeSlowAction.action.started += HandleTimeSlowStarted;
            _timeSlowAction.action.canceled += HandleTimeSlowCanceled;
            _timeSlowAction.action.Enable();

            _matchStateController.OnStateChanged += HandleMatchStateChanged;
            _drawingController.OnDrawingStateChanged += HandleDrawingStateChanged;
        }

        private void OnDisable()
        {
            // Bước 1: Hủy đăng ký sự kiện và tắt giảm tốc thời không an toàn
            if (_timeSlowAction != null && _timeSlowAction.action != null)
            {
                _timeSlowAction.action.started -= HandleTimeSlowStarted;
                _timeSlowAction.action.canceled -= HandleTimeSlowCanceled;
            }

            if (_matchStateController != null)
            {
                _matchStateController.OnStateChanged -= HandleMatchStateChanged;
            }

            if (_drawingController != null)
            {
                _drawingController.OnDrawingStateChanged -= HandleDrawingStateChanged;
            }

            _isHoldInputActive = false;
            DeactivateTimeSlow();
        }

        private void Update()
        {
            // Bước 1: Nếu không giữ phím Space hoặc không ở điều kiện hợp lệ thì tắt giảm tốc
            if (!_isHoldInputActive || !CanMaintainTimeSlow())
            {
                DeactivateTimeSlow();
                return;
            }

            // Bước 2: Nếu đang giữ phím Space nhưng chưa bật giảm tốc (ví dụ vừa vẽ xong) thì kiểm tra đủ mực để bật lại
            if (!_isSlowingTime)
            {
                if (_playerInk.CurrentInk >= _minInkToActivate)
                {
                    ActivateTimeSlow();
                }
                else
                {
                    return;
                }
            }

            // Bước 3: Tính mức tiêu hao mực hiện tại (mỗi 5s tăng x1.25) và trừ mực theo thời gian thực
            float currentCostPerSec = CurrentInkCostPerSecond;
            _activeSlowElapsed += Time.unscaledDeltaTime;

            float inkToConsume = currentCostPerSec * Time.unscaledDeltaTime;
            if (inkToConsume > 0f && !_playerInk.TryConsumeInk(inkToConsume))
            {
                DeactivateTimeSlow();
            }
        }

        private void HandleTimeSlowStarted(InputAction.CallbackContext context)
        {
            // Bước 1: Ghi nhận người chơi đang giữ phím Space và kích hoạt nếu đủ điều kiện + đủ mực
            _isHoldInputActive = true;
            if (CanMaintainTimeSlow() && _playerInk.CurrentInk >= _minInkToActivate)
            {
                ActivateTimeSlow();
            }
        }

        private void HandleTimeSlowCanceled(InputAction.CallbackContext context)
        {
            // Bước 1: Khi người chơi thả phím Space thì kết thúc giảm tốc thời không ngay
            _isHoldInputActive = false;
            DeactivateTimeSlow();
        }

        private void HandleMatchStateChanged(MatchState newState)
        {
            // Bước 1: Tắt giảm tốc khi rời khỏi trạng thái Playing (Pause / BuffSelection / GameOver)
            if (newState != MatchState.Playing)
            {
                if (newState == MatchState.GameOver)
                {
                    _isHoldInputActive = false;
                }

                DeactivateTimeSlow();
            }
        }

        private void HandleDrawingStateChanged(bool isDrawing)
        {
            // Bước 1: Tạm ngắt giảm tốc khi người chơi chuyển sang Vẽ (thời gian dừng hoàn toàn)
            if (isDrawing)
            {
                DeactivateTimeSlow();
            }
        }

        private bool CanMaintainTimeSlow()
        {
            return _matchStateController.CurrentState == MatchState.Playing
                   && !_drawingController.IsDrawing
                   && !_playerHealth.IsDead;
        }

        private void ActivateTimeSlow()
        {
            // Bước 1: Khởi tạo lại bộ đếm thời gian giảm tốc, tạm dừng hồi mực và giảm tốc toàn bộ game xuống 10%
            if (_isSlowingTime)
            {
                return;
            }

            _isSlowingTime = true;
            _activeSlowElapsed = 0f;
            _playerInk.SetRegenPaused(this, true);
            _matchStateController.SetTimeSlow(true, _slowTimeScale);
        }

        private void DeactivateTimeSlow()
        {
            // Bước 1: Đặt lại bộ đếm thời gian (reset mức tiêu hao về gốc), khôi phục tốc độ game và mở lại hồi mực
            _activeSlowElapsed = 0f;
            if (!_isSlowingTime)
            {
                return;
            }

            _isSlowingTime = false;
            _matchStateController.SetTimeSlow(false);
            _playerInk.SetRegenPaused(this, false);
        }
    }
}
