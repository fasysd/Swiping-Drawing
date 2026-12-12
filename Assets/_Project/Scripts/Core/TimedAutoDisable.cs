using UnityEngine;

namespace Swiping.Core
{
    public class TimedAutoDisable : MonoBehaviour
    {
        [Header("Timer Settings")]
        [SerializeField] private float _activeDuration = 0.8f;
        [SerializeField] private bool _useUnscaledTime;

        private float _elapsedTime;

        private void Awake()
        {
            // Bước 1: Đảm bảo thời gian tồn tại không âm
            if (_activeDuration < 0f)
            {
                Debug.LogWarning($"[{nameof(TimedAutoDisable)}] Active Duration trên {gameObject.name} không nên nhỏ hơn 0.", this);
            }
        }

        private void OnEnable()
        {
            // Bước 1: Đặt lại bộ đếm thời gian mỗi khi hiệu ứng được bật lên
            _elapsedTime = 0f;
        }

        private void Update()
        {
            // Bước 1: Đếm thời gian hoạt động và tự tắt GameObject khi hết thời lượng
            _elapsedTime += _useUnscaledTime ? Time.unscaledDeltaTime : Time.deltaTime;
            if (_elapsedTime >= Mathf.Max(0f, _activeDuration))
            {
                gameObject.SetActive(false);
            }
        }
    }
}
