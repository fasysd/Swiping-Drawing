using UnityEngine;

namespace Swiping.Core
{
    public class NightEffectLight : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private Light _targetLight;

        [Header("Light Settings")]
        [SerializeField] private float _nightIntensity = 3.5f;
        [SerializeField] private float _nightRange = 6f;
        [SerializeField] private bool _smoothWithTransition = true;

        private DayNightCycleManager _subscribedManager;

        private void Awake()
        {
            // Bước 1: Kiểm tra tham chiếu Light bắt buộc từ Inspector
            if (_targetLight == null)
            {
                Debug.LogError($"[{nameof(NightEffectLight)}] Thiếu tham chiếu Target Light trên {gameObject.name}. Hãy gán trong Inspector.", this);
                enabled = false;
                return;
            }
        }

        private void OnEnable()
        {
            // Bước 1: Kết nối tới Singleton DayNightCycleManager và đồng bộ trạng thái đèn ban đầu
            TrySubscribeManager();
        }

        private void Start()
        {
            // Bước 1: Phòng trường hợp Awake/OnEnable chạy trước DayNightCycleManager
            if (_subscribedManager == null)
            {
                TrySubscribeManager();
            }
        }

        private void OnDisable()
        {
            // Bước 1: Hủy đăng ký sự kiện khi Effect bị tắt hoặc thu hồi về pool
            if (_subscribedManager != null)
            {
                _subscribedManager.OnNightFactorChanged -= HandleNightFactorChanged;
                _subscribedManager = null;
            }
        }

        private void TrySubscribeManager()
        {
            DayNightCycleManager manager = DayNightCycleManager.Instance;
            if (manager == null)
            {
                _targetLight.enabled = false;
                return;
            }

            if (_subscribedManager != manager)
            {
                if (_subscribedManager != null)
                {
                    _subscribedManager.OnNightFactorChanged -= HandleNightFactorChanged;
                }

                _subscribedManager = manager;
                _subscribedManager.OnNightFactorChanged += HandleNightFactorChanged;
            }

            HandleNightFactorChanged(_subscribedManager.NightFactor);
        }

        private void HandleNightFactorChanged(float nightFactor)
        {
            // Bước 1: Chỉ bật phát sáng khi trời tối (NightFactor > 0)
            if (_targetLight == null)
            {
                return;
            }

            bool shouldEnable = _smoothWithTransition
                ? nightFactor > 0.001f
                : (_subscribedManager != null && _subscribedManager.IsNight);

            _targetLight.enabled = shouldEnable;
            if (shouldEnable)
            {
                float factor = _smoothWithTransition ? nightFactor : 1f;
                _targetLight.range = _nightRange;
                _targetLight.intensity = _nightIntensity * factor;
            }
        }
    }
}
