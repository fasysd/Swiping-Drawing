using Swiping.Core;
using Swiping.Core.Localization;
using Swiping.Player;
using UnityEngine;
using UnityEngine.UI;

namespace Swiping.UI
{
    public class GameOverUI : MonoBehaviour
    {
        [Header("Domain References")]
        [SerializeField] private MatchStateController _matchStateController;
        [SerializeField] private PlayerExperience _playerExperience;

        [Header("UI References")]
        [SerializeField] private GameObject _panelRoot;
        [SerializeField] private Text _summaryText;
        [SerializeField] private Button _restartButton;

        private void Awake()
        {
            // Bước 1: Kiểm tra các tham chiếu bắt buộc từ Inspector
            if (_matchStateController == null || _playerExperience == null || _panelRoot == null || _summaryText == null || _restartButton == null)
            {
                Debug.LogError($"[{nameof(GameOverUI)}] Thiếu tham chiếu trên {gameObject.name}. Hãy gán đầy đủ trong Inspector.", this);
                enabled = false;
                return;
            }

            _panelRoot.SetActive(false);
        }

        private void OnEnable()
        {
            // Bước 1: Lắng nghe sự kiện chuyển trạng thái sang GameOver và nút Chơi lại
            _matchStateController.OnStateChanged += HandleMatchStateChanged;
            _restartButton.onClick.AddListener(HandleRestartClicked);
            HandleMatchStateChanged(_matchStateController.CurrentState);
        }

        private void OnDisable()
        {
            // Bước 1: Hủy đăng ký sự kiện khi tắt UI
            if (_matchStateController != null)
            {
                _matchStateController.OnStateChanged -= HandleMatchStateChanged;
            }

            if (_restartButton != null)
            {
                _restartButton.onClick.RemoveListener(HandleRestartClicked);
            }
        }

        private void HandleMatchStateChanged(MatchState state)
        {
            // Bước 1: Hiển thị màn hình tổng kết khi trận đấu kết thúc
            bool isGameOver = state == MatchState.GameOver;
            _panelRoot.SetActive(isGameOver);

            if (isGameOver)
            {
                float elapsed = _matchStateController.ElapsedMatchTime;
                int mins = Mathf.FloorToInt(elapsed / 60f);
                int secs = Mathf.FloorToInt(elapsed % 60f);
                _summaryText.text = LocalizationService.Get(
                    $"GAME OVER\n" +
                    $"Survival Time: {mins:00}:{secs:00}\n" +
                    $"Level Reached: Lv.{_playerExperience.Level}\n" +
                    $"Enemies Defeated: {_matchStateController.TotalKills}",
                    $"TRẬN ĐẤU KẾT THÚC\n" +
                    $"Thời gian sống sót: {mins:00}:{secs:00}\n" +
                    $"Cấp độ đạt được: Lv.{_playerExperience.Level}\n" +
                    $"Quái đã tiêu diệt: {_matchStateController.TotalKills}");
            }
        }

        private void HandleRestartClicked()
        {
            _matchStateController.RestartMatch();
        }
    }
}
