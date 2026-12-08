using Swiping.Core;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Swiping.Player
{
    public class PlayerMovement : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private Rigidbody _rb;
        [SerializeField] private PlayerStats _stats;
        [SerializeField] private MatchStateController _matchStateController;
        [SerializeField] private CharacterAnimatorController _characterAnimator;

        [Header("Input")]
        [SerializeField] private InputActionReference _moveAction;

        private Vector2 _moveInput;

        private void Awake()
        {
            // Bước 1: Kiểm tra các tham chiếu bắt buộc từ Inspector
            if (_rb == null || _stats == null || _matchStateController == null || _characterAnimator == null)
            {
                Debug.LogError($"[{nameof(PlayerMovement)}] Thiếu tham chiếu (_rb, _stats, _matchStateController hoặc _characterAnimator) trên {gameObject.name}. Hãy gán trong Inspector.", this);
                enabled = false;
                return;
            }

            if (_moveAction == null || _moveAction.action == null)
            {
                Debug.LogError($"[{nameof(PlayerMovement)}] Thiếu Move InputActionReference trên {gameObject.name}. Hãy gán trong Inspector.", this);
                enabled = false;
                return;
            }

            // Bước 2: Kiểm tra cấu hình vật lý 3D Top-Down trên mặt phẳng XZ (chỉ cảnh báo, không tự sửa)
            if (_rb.useGravity)
            {
                Debug.LogWarning($"[{nameof(PlayerMovement)}] Use Gravity trên Rigidbody của {gameObject.name} nên được tắt cho game Top-Down XZ.", this);
            }

            if ((_rb.constraints & RigidbodyConstraints.FreezePositionY) == 0)
            {
                Debug.LogWarning($"[{nameof(PlayerMovement)}] Rigidbody của {gameObject.name} nên bật Freeze Position Y để giữ nhân vật trên mặt phẳng XZ.", this);
            }
        }

        private void OnEnable()
        {
            // Bước 1: Kích hoạt Input Action Move
            if (_moveAction != null && _moveAction.action != null)
            {
                _moveAction.action.Enable();
            }
        }

        private void Update()
        {
            // Bước 1: Đọc vector di chuyển 8 hướng từ Unity Input System (khóa khi trận đấu tạm dừng hoặc đang vẽ)
            if (_matchStateController.IsSimulationPaused)
            {
                _moveInput = Vector2.zero;
                _characterAnimator.SetAction(CharacterAnimAction.Idle);
                return;
            }

            _moveInput = _moveAction.action.ReadValue<Vector2>();

            // Bước 2: Truyền hướng và trạng thái di chuyển qua CharacterAnimatorController (không thao tác Animator trực tiếp)
            bool isMoving = _moveInput.sqrMagnitude > 0.0025f;
            _characterAnimator.UpdateLocomotion(_moveInput, isMoving);
        }

        private void FixedUpdate()
        {
            // Bước 1: Dừng vận tốc ngay nếu trận đấu đang tạm dừng (bao gồm lúc đang vẽ)
            if (_matchStateController.IsSimulationPaused)
            {
                _rb.linearVelocity = Vector3.zero;
                return;
            }

            // Bước 2: Quy đổi hướng 2D thành vận tốc 3D trên mặt phẳng XZ theo MoveSpeedUnits (MoveSpeed / PPU)
            Vector3 moveDirectionXZ = new Vector3(_moveInput.x, 0f, _moveInput.y);
            if (moveDirectionXZ.sqrMagnitude > 1f)
            {
                moveDirectionXZ.Normalize();
            }

            _rb.linearVelocity = moveDirectionXZ * _stats.MoveSpeedUnits;
        }
    }
}
