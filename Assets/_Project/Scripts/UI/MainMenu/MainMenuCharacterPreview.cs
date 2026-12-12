using Swiping.Player;
using UnityEngine;

namespace Swiping.UI.MainMenu
{
    public class MainMenuCharacterPreview : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private CharacterAnimatorController _characterAnimator;

        [Header("Cycle Settings")]
        [SerializeField] private float _idleDuration = 2.5f;
        [SerializeField] private float _runDuration = 2.5f;

        private float _stateTimer;
        private bool _isRunningState;

        private void Awake()
        {
            // Bước 1: Kiểm tra tham chiếu CharacterAnimatorController bắt buộc từ Inspector
            if (_characterAnimator == null)
            {
                Debug.LogError($"[{nameof(MainMenuCharacterPreview)}] Thiếu tham chiếu CharacterAnimatorController trên {gameObject.name}. Hãy gán trong Inspector.", this);
                enabled = false;
                return;
            }
        }

        private void OnEnable()
        {
            // Bước 1: Khóa hướng nhìn xuống dưới (Idle_Down / Run_Down) và bắt đầu từ trạng thái Idle
            _isRunningState = false;
            _stateTimer = Mathf.Max(0.1f, _idleDuration);
            _characterAnimator.SetDirection(Vector2.down);
            _characterAnimator.SetAction(CharacterAnimAction.Idle);
        }

        private void Update()
        {
            // Bước 1: Đếm ngược thời gian trạng thái hiện tại
            _stateTimer -= Time.unscaledDeltaTime;
            if (_stateTimer > 0f)
            {
                return;
            }

            // Bước 2: Chuyển luân phiên giữa Idle_Down và Run_Down
            _isRunningState = !_isRunningState;
            _stateTimer = Mathf.Max(0.1f, _isRunningState ? _runDuration : _idleDuration);
            _characterAnimator.SetDirection(Vector2.down);
            _characterAnimator.SetAction(_isRunningState ? CharacterAnimAction.Run : CharacterAnimAction.Idle);
        }
    }
}
