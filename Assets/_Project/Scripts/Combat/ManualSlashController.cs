using Swiping.Core;
using Swiping.Drawing;
using Swiping.Player;
using Swiping.WorldCurve;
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
        [SerializeField] private DrawingController _drawingController;
        [SerializeField] private PlayerStatusController _playerStatusController;

        [Header("Input")]
        [SerializeField] private InputActionReference _slashAction;
        [SerializeField] private InputActionReference _toggleAutoSlashAction;
        [SerializeField] private InputActionReference _pointerPositionAction;

        [Header("Settings")]
        [SerializeField] private float _slashHeightOffset = 0.5f;

        private bool _isSlashing;
        private bool _isManualSlashHeld;
        private bool _isAutoSlashEnabled;

        private void Awake()
        {
            // Bước 1: Kiểm tra đầy đủ tham chiếu bắt buộc từ Inspector
            if (_matchStateController == null || _playerStats == null || _playerExperience == null
                || _slashHitbox == null || _gameplayCamera == null || _drawingController == null || _playerStatusController == null)
            {
                Debug.LogError($"[{nameof(ManualSlashController)}] Thiếu tham chiếu trên {gameObject.name}. Hãy gán đầy đủ trong Inspector.", this);
                enabled = false;
                return;
            }

            if (_slashAction == null || _slashAction.action == null
                || _toggleAutoSlashAction == null || _toggleAutoSlashAction.action == null
                || _pointerPositionAction == null || _pointerPositionAction.action == null)
            {
                Debug.LogError($"[{nameof(ManualSlashController)}] Thiếu Slash, ToggleAutoSlash hoặc PointerPosition InputActionReference trên {gameObject.name}. Hãy gán trong Inspector.", this);
                enabled = false;
                return;
            }
        }

        private void OnEnable()
        {
            // Bước 1: Đăng ký sự kiện nhấn/thả nút Vuốt, Double Click AutoSlash, trạng thái Vẽ và trạng thái trận đấu
            _slashAction.action.started += HandleSlashStarted;
            _slashAction.action.canceled += HandleSlashCanceled;
            _slashAction.action.Enable();

            _toggleAutoSlashAction.action.performed += HandleToggleAutoSlashPerformed;
            _toggleAutoSlashAction.action.Enable();

            _pointerPositionAction.action.Enable();

            if (_drawingController != null)
            {
                _drawingController.OnDrawingStateChanged += HandleDrawingStateChanged;
            }

            if (_matchStateController != null)
            {
                _matchStateController.OnStateChanged += HandleMatchStateChanged;
            }
        }

        private void OnDisable()
        {
            // Bước 1: Hủy đăng ký toàn bộ sự kiện và tắt trạng thái chém
            if (_slashAction != null && _slashAction.action != null)
            {
                _slashAction.action.started -= HandleSlashStarted;
                _slashAction.action.canceled -= HandleSlashCanceled;
            }

            if (_toggleAutoSlashAction != null && _toggleAutoSlashAction.action != null)
            {
                _toggleAutoSlashAction.action.performed -= HandleToggleAutoSlashPerformed;
            }

            if (_drawingController != null)
            {
                _drawingController.OnDrawingStateChanged -= HandleDrawingStateChanged;
            }

            if (_matchStateController != null)
            {
                _matchStateController.OnStateChanged -= HandleMatchStateChanged;
            }

            _isManualSlashHeld = false;
            _isAutoSlashEnabled = false;
            StopSlash();
        }

        private void Update()
        {
            // Bước 1: Kiểm tra người chơi có đang yêu cầu chém (giữ chuột hoặc AutoSlash) và điều kiện hợp lệ (không bị khống chế)
            bool wantsSlash = _isManualSlashHeld || _isAutoSlashEnabled;
            bool canSlash = _matchStateController.CurrentState == MatchState.Playing
                            && !_drawingController.IsDrawing
                            && !_playerStatusController.IsCrowdControlled;

            if (!wantsSlash || !canSlash)
            {
                StopSlash();
                return;
            }

            // Bước 2: Nếu đang hợp lệ và chưa bật SlashHitbox (ví dụ vừa hết khống chế) thì tự động bật lại
            if (!_isSlashing)
            {
                StartSlashAtPointer();
                return;
            }

            // Bước 3: Di chuyển hitbox chém theo con trỏ chuột trên mặt phẳng XZ
            Vector2 screenPos = _pointerPositionAction.action.ReadValue<Vector2>();
            if (XZPlanePointerUtility.TryGetWorldPointOnXZ(_gameplayCamera, screenPos, _slashHeightOffset, out Vector3 worldPointXZ))
            {
                _slashHitbox.MoveStroke(worldPointXZ);
            }
        }

        private void HandleSlashStarted(InputAction.CallbackContext context)
        {
            // Bước 1: Bỏ qua nếu không ở trạng thái Playing, đang vẽ hình, hoặc con trỏ nằm trên UI
            if (_matchStateController.CurrentState != MatchState.Playing || _drawingController.IsDrawing)
            {
                return;
            }

            if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject())
            {
                return;
            }

            // Bước 2: Luôn ghi nhận tín hiệu giữ chuột yêu cầu chém của người chơi (kể cả khi đang bị khống chế)
            _isManualSlashHeld = true;

            // Bước 3: Chỉ kích hoạt SlashHitbox khi không bị khống chế
            if (!_isSlashing && !_playerStatusController.IsCrowdControlled)
            {
                StartSlashAtPointer();
            }
        }

        private void HandleSlashCanceled(InputAction.CallbackContext context)
        {
            // Bước 1: Xóa trạng thái giữ chuột; chỉ tắt nhát vuốt nếu KHÔNG bật chế độ AutoSlash
            _isManualSlashHeld = false;
            if (!_isAutoSlashEnabled)
            {
                StopSlash();
            }
        }

        private void HandleToggleAutoSlashPerformed(InputAction.CallbackContext context)
        {
            // Bước 1: Bỏ qua nếu không ở trạng thái Playing, đang vẽ hình, hoặc con trỏ nằm trên UI
            if (_matchStateController.CurrentState != MatchState.Playing || _drawingController.IsDrawing)
            {
                return;
            }

            if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject())
            {
                return;
            }

            // Bước 2: Đảo trạng thái AutoSlash (vẫn ghi nhận tín hiệu bật/tắt ngay cả khi đang bị khống chế)
            _isAutoSlashEnabled = !_isAutoSlashEnabled;
            if (_isAutoSlashEnabled)
            {
                if (!_isSlashing && !_playerStatusController.IsCrowdControlled)
                {
                    StartSlashAtPointer();
                }
            }
            else
            {
                StopSlash();
            }
        }

        private void HandleDrawingStateChanged(bool isDrawing)
        {
            // Bước 1: Khi bắt đầu vẽ hình thì tạm tắt chém thường (giữ nguyên tín hiệu _isAutoSlashEnabled / _isManualSlashHeld)
            if (isDrawing)
            {
                StopSlash();
                return;
            }

            // Bước 2: Khi kết thúc vẽ và đang ở trạng thái Playing, nếu không bị khống chế thì tự động chém tiếp
            if ((_isAutoSlashEnabled || _isManualSlashHeld)
                && _matchStateController.CurrentState == MatchState.Playing
                && !_playerStatusController.IsCrowdControlled)
            {
                StartSlashAtPointer();
            }
        }

        private void HandleMatchStateChanged(MatchState newState)
        {
            // Bước 1: Tạm tắt hitbox nếu rời khỏi trạng thái Playing; tắt hẳn yêu cầu chém nếu GameOver
            if (newState != MatchState.Playing)
            {
                if (newState == MatchState.GameOver)
                {
                    _isAutoSlashEnabled = false;
                    _isManualSlashHeld = false;
                }

                StopSlash();
                return;
            }

            // Bước 2: Khi quay lại Playing, khôi phục chém liên tục nếu có tín hiệu chém và không bị khống chế
            if ((_isAutoSlashEnabled || _isManualSlashHeld)
                && !_drawingController.IsDrawing
                && !_playerStatusController.IsCrowdControlled
                && !_isSlashing)
            {
                StartSlashAtPointer();
            }
        }

        private void StartSlashAtPointer()
        {
            // Bước 1: Chiếu tọa độ con trỏ chuột xuống mặt phẳng XZ tại độ cao _slashHeightOffset và kích hoạt SlashHitbox
            Vector2 screenPos = _pointerPositionAction.action.ReadValue<Vector2>();
            if (!XZPlanePointerUtility.TryGetWorldPointOnXZ(_gameplayCamera, screenPos, _slashHeightOffset, out Vector3 worldPointXZ))
            {
                return;
            }

            _isSlashing = true;
            _slashHitbox.BeginStroke(
                worldPointXZ,
                _playerStats.ATK,
                _playerStats.CritChance,
                _playerStats.CritDamage,
                _playerExperience.Level);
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
