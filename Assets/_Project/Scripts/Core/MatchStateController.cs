using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace Swiping.Core
{
    public class MatchStateController : MonoBehaviour
    {
        [Header("Input")]
        [SerializeField] private InputActionReference _pauseAction;

        private bool _isDrawingPaused;

        public MatchState CurrentState { get; private set; } = MatchState.Playing;
        public bool IsSimulationPaused => CurrentState != MatchState.Playing || _isDrawingPaused;
        public float ElapsedMatchTime { get; private set; }
        public int TotalKills { get; private set; }

        public event Action<MatchState> OnStateChanged;
        public event Action<float, int> OnMatchStatsChanged;

        private void Awake()
        {
            // Bước 1: Kiểm tra tham chiếu Input Action Pause bắt buộc từ Inspector
            if (_pauseAction == null || _pauseAction.action == null)
            {
                Debug.LogError($"[{nameof(MatchStateController)}] Thiếu tham chiếu Pause InputActionReference trên {gameObject.name}. Hãy gán trong Inspector.", this);
                enabled = false;
                return;
            }

            // Bước 2: Khởi tạo trạng thái ban đầu là Playing và đồng bộ Time.timeScale
            CurrentState = MatchState.Playing;
            _isDrawingPaused = false;
            ElapsedMatchTime = 0f;
            TotalKills = 0;
            SyncTimeScale();
        }

        private void OnEnable()
        {
            // Bước 1: Kích hoạt và lắng nghe phím Pause từ Unity Input System
            if (_pauseAction != null && _pauseAction.action != null)
            {
                _pauseAction.action.performed += HandlePausePerformed;
                _pauseAction.action.Enable();
            }
        }

        private void OnDisable()
        {
            // Bước 1: Hủy đăng ký sự kiện input khi component bị tắt
            if (_pauseAction != null && _pauseAction.action != null)
            {
                _pauseAction.action.performed -= HandlePausePerformed;
            }
        }

        private void OnDestroy()
        {
            // Bước 1: Đảm bảo Time.timeScale trở về 1 khi hủy scene
            Time.timeScale = 1f;
        }

        private void Update()
        {
            // Bước 1: Chỉ cộng dồn thời gian sống sót khi trận đấu đang ở trạng thái Playing
            if (CurrentState != MatchState.Playing)
            {
                return;
            }

            ElapsedMatchTime += Time.deltaTime;
            OnMatchStatsChanged?.Invoke(ElapsedMatchTime, TotalKills);
        }

        public bool TrySetState(MatchState newState)
        {
            // Bước 1: Chặn mọi chuyển trạng thái nếu trận đấu đã kết thúc (GameOver)
            if (CurrentState == MatchState.GameOver)
            {
                return false;
            }

            // Bước 2: Bỏ qua nếu trạng thái mới trùng với trạng thái hiện tại
            if (CurrentState == newState)
            {
                return true;
            }

            // Bước 3: Cập nhật trạng thái, điều chỉnh Time.timeScale và phát sự kiện cho UI/hệ thống khác
            CurrentState = newState;
            SyncTimeScale();
            OnStateChanged?.Invoke(CurrentState);
            return true;
        }

        public void SetDrawingPaused(bool isPaused)
        {
            // Bước 1: Bật/tắt tạm dừng thời gian khi người chơi đang vẽ mà không làm đổi MatchState
            if (_isDrawingPaused == isPaused)
            {
                return;
            }

            _isDrawingPaused = isPaused;
            SyncTimeScale();
        }

        public void SetGameOver()
        {
            // Bước 1: Chuyển thẳng sang GameOver và đóng băng thời gian trận đấu
            if (CurrentState == MatchState.GameOver)
            {
                return;
            }

            CurrentState = MatchState.GameOver;
            _isDrawingPaused = false;
            SyncTimeScale();
            OnStateChanged?.Invoke(CurrentState);
        }

        public void TogglePause()
        {
            // Bước 1: Chỉ cho phép bật/tắt Paused khi đang ở Playing hoặc Paused
            if (CurrentState == MatchState.Playing)
            {
                TrySetState(MatchState.Paused);
            }
            else if (CurrentState == MatchState.Paused)
            {
                TrySetState(MatchState.Playing);
            }
        }

        public void RegisterEnemyKill()
        {
            // Bước 1: Tăng số lượng quái tiêu diệt và thông báo cập nhật HUD
            if (CurrentState == MatchState.GameOver)
            {
                return;
            }

            TotalKills++;
            OnMatchStatsChanged?.Invoke(ElapsedMatchTime, TotalKills);
        }

        public void RestartMatch()
        {
            // Bước 1: Khôi phục Time.timeScale trước khi tải lại scene hiện tại
            _isDrawingPaused = false;
            Time.timeScale = 1f;
            Scene activeScene = SceneManager.GetActiveScene();
            SceneManager.LoadScene(activeScene.buildIndex);
        }

        private void SyncTimeScale()
        {
            // Bước 1: Chỉ cho thời gian chạy khi ở trạng thái Playing và không đang tạm dừng để vẽ
            Time.timeScale = (CurrentState == MatchState.Playing && !_isDrawingPaused) ? 1f : 0f;
        }

        private void HandlePausePerformed(InputAction.CallbackContext context)
        {
            // Bước 1: Chuyển đổi trạng thái tạm dừng khi người chơi nhấn phím Pause
            TogglePause();
        }
    }
}
