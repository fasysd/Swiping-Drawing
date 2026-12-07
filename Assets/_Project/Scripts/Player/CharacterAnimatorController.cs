using UnityEngine;

namespace Swiping.Player
{
    public enum CharacterAnimAction
    {
        Idle = 0,
        Run = 1
    }

    public class CharacterAnimatorController : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private Animator _animator;

        [Header("Animator Parameter Names")]
        [SerializeField] private string _moveXParam = "MoveX";
        [SerializeField] private string _moveYParam = "MoveY";
        [SerializeField] private string _isMovingParam = "IsMoving";

        [Header("Default Facing")]
        [SerializeField] private Vector2 _initialFacingDirection = Vector2.down;

        private int _moveXHash;
        private int _moveYHash;
        private int _isMovingHash;
        private Vector2 _currentDirection;
        private CharacterAnimAction _currentAction;

        private void Awake()
        {
            // Bước 1: Kiểm tra tham chiếu Animator bắt buộc từ Inspector
            if (_animator == null)
            {
                Debug.LogError($"[{nameof(CharacterAnimatorController)}] Thiếu tham chiếu Animator trên {gameObject.name}. Hãy gán trong Inspector.", this);
                enabled = false;
                return;
            }

            // Bước 2: Chuyển tên tham số sang mã hash để tối ưu hiệu năng cập nhật Animator
            _moveXHash = Animator.StringToHash(_moveXParam);
            _moveYHash = Animator.StringToHash(_moveYParam);
            _isMovingHash = Animator.StringToHash(_isMovingParam);

            // Bước 3: Áp dụng hướng nhìn và trạng thái Idle mặc định ban đầu
            _currentDirection = _initialFacingDirection.sqrMagnitude > 0.001f ? _initialFacingDirection.normalized : Vector2.down;
            _currentAction = CharacterAnimAction.Idle;
            ApplyParametersToAnimator();
        }

        public void SetDirection(Vector2 direction)
        {
            // Bước 1: Bỏ qua nếu vector hướng quá nhỏ để giữ nguyên hướng nhìn cuối cùng
            if (direction.sqrMagnitude <= 0.0001f)
            {
                return;
            }

            // Bước 2: Chuẩn hóa hướng và cập nhật tham số Blend Tree trên Animator
            _currentDirection = direction.normalized;
            if (!enabled || _animator == null)
            {
                return;
            }

            _animator.SetFloat(_moveXHash, _currentDirection.x);
            _animator.SetFloat(_moveYHash, _currentDirection.y);
        }

        public void SetAction(CharacterAnimAction action)
        {
            // Bước 1: Bỏ qua nếu hành động không thay đổi
            if (_currentAction == action)
            {
                return;
            }

            // Bước 2: Cập nhật trạng thái giữa Idle và Run lên Animator
            _currentAction = action;
            if (!enabled || _animator == null)
            {
                return;
            }

            _animator.SetBool(_isMovingHash, _currentAction == CharacterAnimAction.Run);
        }

        public void UpdateLocomotion(Vector2 moveDirection, bool isMoving)
        {
            // Bước 1: Cập nhật hướng nhìn mới nếu nhân vật đang di chuyển
            if (isMoving)
            {
                SetDirection(moveDirection);
            }

            // Bước 2: Chuyển đổi hành động giữa Run và Idle
            SetAction(isMoving ? CharacterAnimAction.Run : CharacterAnimAction.Idle);
        }

        private void ApplyParametersToAnimator()
        {
            // Bước 1: Đồng bộ đồng loạt các giá trị ban đầu vào Animator
            _animator.SetFloat(_moveXHash, _currentDirection.x);
            _animator.SetFloat(_moveYHash, _currentDirection.y);
            _animator.SetBool(_isMovingHash, _currentAction == CharacterAnimAction.Run);
        }
    }
}
