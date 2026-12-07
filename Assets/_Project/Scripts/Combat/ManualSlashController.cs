using Swiping.Core;
using Swiping.Player;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace Swiping.Combat
{
    public class ManualSlashController : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private MatchStateController _matchStateController;
        [SerializeField] private PlayerStats _playerStats;
        [SerializeField] private PlayerExperience _playerExperience;
        [SerializeField] private SlashHitbox _slashHitbox;
        [SerializeField] private Camera _gameplayCamera;

        [Header("Input")]
        [SerializeField] private InputActionReference _slashAction;
        [SerializeField] private InputActionReference _pointerPositionAction;

        [Header("Settings")]
        [SerializeField] private float _slashHeightOffset = 0.2f;

        private bool _isSlashing;

        private void Awake()
        {
            // Bước 1: Kiểm tra đầy đủ tham chiếu bắt buộc từ Inspector
            if (_matchStateController == null || _playerStats == null || _playerExperience == null || _slashHitbox == null || _gameplayCamera == null)
            {
                Debug.LogError($"[{nameof(ManualSlashController)}] Thiếu tham chiếu trên {gameObject.name}. Hãy gán đầy đủ trong Inspector.", this);
                enabled = false;
                return;
            }

            if (_slashAction == null || _slashAction.action == null || _pointerPositionAction == null || _pointerPositionAction.action == null)
            {
                Debug.LogError($"[{nameof(ManualSlashController)}] Thiếu Slash hoặc PointerPosition InputActionReference trên {gameObject.name}. Hãy gán trong Inspector.", this);
                enabled = false;
                return;
            }
        }

        private void OnEnable()
        {
            // Bước 1: Đăng ký sự kiện nhấn/thả nút Vuốt và chuyển trạng thái trận đấu
            _slashAction.action.started += HandleSlashStarted;
            _slashAction.action.canceled += HandleSlashCanceled;
            _slashAction.action.Enable();
            _pointerPositionAction.action.Enable();

            if (_matchStateController != null)
            {
                _matchStateController.OnStateChanged += HandleMatchStateChanged;
            }
        }

        private void OnDisable()
        {
            // Bước 1: Hủy đăng ký sự kiện và kết thúc nhát vuốt nếu đang hoạt động
            if (_slashAction != null && _slashAction.action != null)
            {
                _slashAction.action.started -= HandleSlashStarted;
                _slashAction.action.canceled -= HandleSlashCanceled;
            }

            if (_matchStateController != null)
            {
                _matchStateController.OnStateChanged -= HandleMatchStateChanged;
            }

            StopSlash();
        }

        private void Update()
        {
            // Bước 1: Khi đang giữ chuột trái ở trạng thái Playing, cập nhật vị trí hitbox theo chuột trên mặt phẳng XZ
            if (!_isSlashing)
            {
                return;
            }

            if (_matchStateController.CurrentState != MatchState.Playing)
            {
                StopSlash();
                return;
            }

            Vector2 screenPos = _pointerPositionAction.action.ReadValue<Vector2>();
            if (XZPlanePointerUtility.TryGetWorldPointOnXZ(_gameplayCamera, screenPos, out Vector3 worldPointXZ))
            {
                worldPointXZ.y = _slashHeightOffset;
                _slashHitbox.MoveStroke(worldPointXZ);
            }
        }

        private void HandleSlashStarted(InputAction.CallbackContext context)
        {
            // Bước 1: Kiểm tra trận đấu đang Playing và con trỏ không nằm trên UI
            if (_matchStateController.CurrentState != MatchState.Playing)
            {
                return;
            }

            if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject())
            {
                return;
            }

            // Bước 2: Chiếu tọa độ chuột xuống mặt phẳng XZ và bắt đầu một nhát vuốt mới
            Vector2 screenPos = _pointerPositionAction.action.ReadValue<Vector2>();
            if (!XZPlanePointerUtility.TryGetWorldPointOnXZ(_gameplayCamera, screenPos, out Vector3 worldPointXZ))
            {
                return;
            }

            worldPointXZ.y = _slashHeightOffset;
            _isSlashing = true;
            _slashHitbox.BeginStroke(
                worldPointXZ,
                _playerStats.ATK,
                _playerStats.CritChance,
                _playerStats.CritDamage,
                _playerExperience.Level);
        }

        private void HandleSlashCanceled(InputAction.CallbackContext context)
        {
            // Bước 1: Kết thúc nhát vuốt khi người chơi thả chuột trái
            StopSlash();
        }

        private void HandleMatchStateChanged(MatchState newState)
        {
            // Bước 1: Tắt hitbox vuốt ngay lập tức nếu trận đấu tạm dừng hoặc kết thúc
            if (newState != MatchState.Playing)
            {
                StopSlash();
            }
        }

        private void StopSlash()
        {
            // Bước 1: Đặt lại cờ trạng thái và tắt SlashHitbox
            if (!_isSlashing)
            {
                return;
            }

            _isSlashing = false;
            _slashHitbox.EndStroke();
        }
    }
}
