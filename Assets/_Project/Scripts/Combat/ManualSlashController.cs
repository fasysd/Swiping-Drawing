using Swiping.Core;
using Swiping.Drawing;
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
        [SerializeField] private DrawingController _drawingController;

        [Header("Input")]
        [SerializeField] private InputActionReference _slashAction;
        [SerializeField] private InputActionReference _toggleAutoSlashAction;
        [SerializeField] private InputActionReference _pointerPositionAction;

        [Header("Settings")]
        [SerializeField] private float _slashHeightOffset = 0.2f;

        private bool _isSlashing;
        private bool _isAutoSlashEnabled;

        private void Awake()
        {
            // Bước 1: Kiểm tra đầy đủ tham chiếu bắt buộc từ Inspector
            if (_matchStateController == null || _playerStats == null || _playerExperience == null
                || _slashHitbox == null || _gameplayCamera == null || _drawingController == null)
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

            _isAutoSlashEnabled = false;
            StopSlash();
        }

        private void Update()
        {
            // Bước 1: Khi đang chém (giữ chuột hoặc AutoSlash) ở trạng thái Playing và không vẽ hình, di chuyển hitbox theo chuột trên XZ
            if (!_isSlashing)
            {
                return;
            }

            if (_matchStateController.CurrentState != MatchState.Playing || _drawingController.IsDrawing)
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
            // Bước 1: Bỏ qua nếu không ở trạng thái Playing, đang vẽ hình, hoặc con trỏ nằm trên UI
            if (_matchStateController.CurrentState != MatchState.Playing || _drawingController.IsDrawing)
            {
                return;
            }

            if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject())
            {
                return;
            }

            // Bước 2: Nếu chưa kích hoạt thì bắt đầu nhát vuốt tại vị trí con trỏ
            if (!_isSlashing)
            {
                StartSlashAtPointer();
            }
        }

        private void HandleSlashCanceled(InputAction.CallbackContext context)
        {
            // Bước 1: Chỉ tắt nhát vuốt khi nhả chuột nếu KHÔNG bật chế độ AutoSlash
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

            // Bước 2: Đảo trạng thái AutoSlash (Double Click để bật, Double Click lại để tắt)
            _isAutoSlashEnabled = !_isAutoSlashEnabled;
            if (_isAutoSlashEnabled)
            {
                if (!_isSlashing)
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
            // Bước 1: Khi bắt đầu vẽ hình thì tạm tắt chém thường (giữ nguyên cờ _isAutoSlashEnabled)
            if (isDrawing)
            {
                StopSlash();
                return;
            }

            // Bước 2: Khi kết thúc vẽ và đang ở trạng thái Playing, nếu trước đó đang bật AutoSlash thì tự động chém tiếp
            if (_isAutoSlashEnabled && _matchStateController.CurrentState == MatchState.Playing)
            {
                StartSlashAtPointer();
            }
        }

        private void HandleMatchStateChanged(MatchState newState)
        {
            // Bước 1: Tạm tắt hitbox nếu rời khỏi trạng thái Playing; tắt hẳn AutoSlash nếu GameOver
            if (newState != MatchState.Playing)
            {
                if (newState == MatchState.GameOver)
                {
                    _isAutoSlashEnabled = false;
                }

                StopSlash();
                return;
            }

            // Bước 2: Khi quay lại Playing, khôi phục chém liên tục nếu AutoSlash đang bật và không ở trạng thái Vẽ
            if (_isAutoSlashEnabled && !_drawingController.IsDrawing && !_isSlashing)
            {
                StartSlashAtPointer();
            }
        }

        private void StartSlashAtPointer()
        {
            // Bước 1: Chiếu tọa độ con trỏ chuột xuống mặt phẳng XZ và kích hoạt SlashHitbox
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
