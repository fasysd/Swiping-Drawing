using System;
using UnityEngine;

namespace Swiping.Core
{
    public class DayNightCycleManager : MonoBehaviour
    {
        public static DayNightCycleManager Instance { get; private set; }

        [Header("References")]
        [SerializeField] private Light _directionalLight;
        [SerializeField] private GameObject _daySkyRoot;
        [SerializeField] private SpriteRenderer[] _daySkyLayers;
        [SerializeField] private GameObject _nightSkyRoot;
        [SerializeField] private SpriteRenderer[] _nightSkyLayers;

        [Header("Cycle & Sky Settings")]
        [SerializeField] private float _phaseDurationSeconds = 120f;
        [SerializeField] private float _transitionDurationSeconds = 4f;
        [SerializeField] private float _outgoingSkyOffsetZ = -0.05f;

        [Header("Day Lighting (Mặt Trời)")]
        [SerializeField] private Color _dayLightColor = Color.white;
        [SerializeField] private float _dayLightIntensity = 2f;
        [SerializeField] private float _dayShadowStrength = 1f;
        [SerializeField] private Color _dayAmbientColor = new Color(0.24f, 0.26f, 0.30f, 1f);
        [SerializeField] private Vector3 _dayLightEulerStart = new Vector3(50f, 320f, 0f);
        [SerializeField] private Vector3 _dayLightEulerEnd = new Vector3(50f, 345f, 0f);

        [Header("Night Lighting (Mặt Trăng)")]
        [SerializeField] private Color _nightLightColor = new Color(0.50f, 0.65f, 0.95f, 1f);
        [SerializeField] private float _nightLightIntensity = 0.70f;
        [SerializeField] private float _nightShadowStrength = 0.75f;
        [SerializeField] private Color _nightAmbientColor = new Color(0.06f, 0.08f, 0.15f, 1f);
        [SerializeField] private Vector3 _nightLightEulerStart = new Vector3(45f, 20f, 0f);
        [SerializeField] private Vector3 _nightLightEulerEnd = new Vector3(45f, 45f, 0f);

        private Vector3 _daySkyOriginLocalPos;
        private Vector3 _nightSkyOriginLocalPos;
        private float _phaseTimer;
        private bool _isTransitioning;
        private bool _targetIsNight;
        private float _transitionElapsed;

        public bool IsNight { get; private set; }
        public float NightFactor { get; private set; }

        public event Action<bool> OnDayNightChanged;
        public event Action<float> OnNightFactorChanged;

        private void Awake()
        {
            // Bước 1: Thiết lập Singleton cho DayNightCycleManager
            if (Instance != null && Instance != this)
            {
                Debug.LogError($"[{nameof(DayNightCycleManager)}] Phát hiện nhiều hơn 1 DayNightCycleManager trong scene trên {gameObject.name}.", this);
                enabled = false;
                return;
            }

            Instance = this;

            // Bước 2: Kiểm tra đầy đủ tham chiếu từ Inspector
            if (_directionalLight == null || _daySkyRoot == null || _nightSkyRoot == null
                || _daySkyLayers == null || _daySkyLayers.Length == 0
                || _nightSkyLayers == null || _nightSkyLayers.Length == 0)
            {
                Debug.LogError($"[{nameof(DayNightCycleManager)}] Thiếu tham chiếu Light hoặc DaySky/NightSky trên {gameObject.name}. Hãy gán đầy đủ trong Inspector.", this);
                enabled = false;
                return;
            }

            for (int i = 0; i < _daySkyLayers.Length; i++)
            {
                if (_daySkyLayers[i] == null)
                {
                    Debug.LogError($"[{nameof(DayNightCycleManager)}] DaySkyLayers[{i}] đang trống trên {gameObject.name}.", this);
                    enabled = false;
                    return;
                }
            }

            for (int i = 0; i < _nightSkyLayers.Length; i++)
            {
                if (_nightSkyLayers[i] == null)
                {
                    Debug.LogError($"[{nameof(DayNightCycleManager)}] NightSkyLayers[{i}] đang trống trên {gameObject.name}.", this);
                    enabled = false;
                    return;
                }
            }

            // Bước 3: Lưu lại vị trí local gốc của DaySky và NightSky để phục hồi sau mỗi lần chuyển pha
            _daySkyOriginLocalPos = _daySkyRoot.transform.localPosition;
            _nightSkyOriginLocalPos = _nightSkyRoot.transform.localPosition;

            // Bước 4: Khởi tạo trận đấu ở trạng thái Ban ngày
            ApplyImmediatePhase(isNight: false);
        }

        private void OnDestroy()
        {
            // Bước 1: Giải phóng Singleton khi hủy scene
            if (Instance == this)
            {
                Instance = null;
            }
        }

        private void Update()
        {
            // Bước 1: Đếm thời gian chuyển pha theo Time.deltaTime (tự dừng khi game Pause / chọn Buff)
            if (_isTransitioning)
            {
                UpdateTransition(Time.deltaTime);
                return;
            }

            _phaseTimer += Time.deltaTime;

            // Bước 2: Dịch chuyển nhẹ góc chiếu trong pha hiện tại (luôn nằm ở nửa sau camera)
            float phaseDuration = Mathf.Max(1f, _phaseDurationSeconds);
            float phaseProgress = Mathf.Clamp01(_phaseTimer / phaseDuration);
            UpdateInPhaseLightAngle(phaseProgress);

            // Bước 3: Khi hết 2 phút (phaseDurationSeconds) thì bắt đầu chuyển đổi Ngày <-> Đêm
            if (_phaseTimer >= phaseDuration)
            {
                StartTransition(!IsNight);
            }
        }

        [ContextMenu("Switch Phase Now")]
        public void SwitchPhaseNow()
        {
            // Bước 1: Cho phép kiểm thử chuyển đổi Ngày <-> Đêm ngay lập tức trong Play Mode
            if (!Application.isPlaying || !enabled)
            {
                return;
            }

            StartTransition(!IsNight);
        }

        private void ApplyImmediatePhase(bool isNight)
        {
            // Bước 1: Đặt trạng thái và đồng bộ vị trí/alpha của 2 cụm Sky
            IsNight = isNight;
            _targetIsNight = isNight;
            _isTransitioning = false;
            _phaseTimer = 0f;
            NightFactor = isNight ? 1f : 0f;

            _daySkyRoot.transform.localPosition = _daySkyOriginLocalPos;
            _nightSkyRoot.transform.localPosition = _nightSkyOriginLocalPos;

            SetSkyAlpha(_daySkyLayers, 1f);
            SetSkyAlpha(_nightSkyLayers, 1f);

            _daySkyRoot.SetActive(!isNight);
            _nightSkyRoot.SetActive(isNight);

            // Bước 2: Đồng bộ ánh sáng và thông báo cho các hệ thống liên quan
            ApplyLightingByFactor(NightFactor, isNight ? _nightLightEulerStart : _dayLightEulerStart);
            OnDayNightChanged?.Invoke(IsNight);
            OnNightFactorChanged?.Invoke(NightFactor);
        }

        private void StartTransition(bool toNight)
        {
            // Bước 1: Kích hoạt cụm Sky mới ở vị trí gốc với Alpha = 255 (1f) làm nền
            _isTransitioning = true;
            _targetIsNight = toNight;
            _transitionElapsed = 0f;

            GameObject incomingRoot = toNight ? _nightSkyRoot : _daySkyRoot;
            SpriteRenderer[] incomingLayers = toNight ? _nightSkyLayers : _daySkyLayers;
            Vector3 incomingOrigin = toNight ? _nightSkyOriginLocalPos : _daySkyOriginLocalPos;

            incomingRoot.transform.localPosition = incomingOrigin;
            SetSkyAlpha(incomingLayers, 1f);
            incomingRoot.SetActive(true);

            // Bước 2: Đẩy cụm Sky cũ ra phía trước theo trục Z (_outgoingSkyOffsetZ) để giảm dần Alpha từ 255 -> 0
            GameObject outgoingRoot = toNight ? _daySkyRoot : _nightSkyRoot;
            SpriteRenderer[] outgoingLayers = toNight ? _daySkyLayers : _nightSkyLayers;
            Vector3 outgoingOrigin = toNight ? _daySkyOriginLocalPos : _nightSkyOriginLocalPos;

            outgoingRoot.transform.localPosition = new Vector3(
                outgoingOrigin.x,
                outgoingOrigin.y,
                outgoingOrigin.z + _outgoingSkyOffsetZ);
            SetSkyAlpha(outgoingLayers, 1f);
            outgoingRoot.SetActive(true);

            // Bước 3: Cập nhật trạng thái IsNight mới và phát sự kiện
            IsNight = toNight;
            OnDayNightChanged?.Invoke(IsNight);
        }

        private void UpdateTransition(float deltaTime)
        {
            // Bước 1: Tính tiến độ nội suy mượt (0 -> 1)
            float duration = Mathf.Max(0.05f, _transitionDurationSeconds);
            _transitionElapsed += deltaTime;
            float t = Mathf.Clamp01(_transitionElapsed / duration);
            float smoothT = Mathf.SmoothStep(0f, 1f, t);

            // Bước 2: Giảm dần Alpha của cụm Sky cũ từ 1 -> 0 để lộ dần Sky mới phía sau
            SpriteRenderer[] outgoingLayers = _targetIsNight ? _daySkyLayers : _nightSkyLayers;
            SetSkyAlpha(outgoingLayers, 1f - smoothT);

            // Bước 3: Nội suy NightFactor, màu sắc, cường độ và góc ánh sáng Mặt Trời <-> Mặt Trăng
            NightFactor = _targetIsNight ? smoothT : (1f - smoothT);

            Quaternion startRot = Quaternion.Euler(_targetIsNight ? _dayLightEulerEnd : _nightLightEulerEnd);
            Quaternion endRot = Quaternion.Euler(_targetIsNight ? _nightLightEulerStart : _dayLightEulerStart);
            Vector3 blendedEuler = Quaternion.Slerp(startRot, endRot, smoothT).eulerAngles;

            ApplyLightingByFactor(NightFactor, blendedEuler);
            OnNightFactorChanged?.Invoke(NightFactor);

            // Bước 4: Khi chuyển đổi hoàn tất thì ẩn Sky cũ và trả về tọa độ Z gốc
            if (t >= 1f)
            {
                GameObject outgoingRoot = _targetIsNight ? _daySkyRoot : _nightSkyRoot;
                Vector3 outgoingOrigin = _targetIsNight ? _daySkyOriginLocalPos : _nightSkyOriginLocalPos;

                SetSkyAlpha(outgoingLayers, 0f);
                outgoingRoot.SetActive(false);
                outgoingRoot.transform.localPosition = outgoingOrigin;

                _isTransitioning = false;
                _phaseTimer = 0f;
            }
        }

        private void UpdateInPhaseLightAngle(float phaseProgress)
        {
            // Bước 1: Quét nhẹ góc ánh sáng trong khoảng bắt đầu -> kết thúc của pha hiện tại
            Quaternion startRot = Quaternion.Euler(IsNight ? _nightLightEulerStart : _dayLightEulerStart);
            Quaternion endRot = Quaternion.Euler(IsNight ? _nightLightEulerEnd : _dayLightEulerEnd);
            _directionalLight.transform.rotation = Quaternion.Slerp(startRot, endRot, phaseProgress);
        }

        private void ApplyLightingByFactor(float nightFactor, Vector3 lightEuler)
        {
            // Bước 1: Cập nhật màu, cường độ, độ đậm bóng đổ và góc của Directional Light
            _directionalLight.color = Color.Lerp(_dayLightColor, _nightLightColor, nightFactor);
            _directionalLight.intensity = Mathf.Lerp(_dayLightIntensity, _nightLightIntensity, nightFactor);
            _directionalLight.shadowStrength = Mathf.Lerp(_dayShadowStrength, _nightShadowStrength, nightFactor);
            _directionalLight.transform.rotation = Quaternion.Euler(lightEuler);

            // Bước 2: Cập nhật ánh sáng môi trường (Ambient) cho đồng bộ Ngày / Đêm
            RenderSettings.ambientLight = Color.Lerp(_dayAmbientColor, _nightAmbientColor, nightFactor);
        }

        private static void SetSkyAlpha(SpriteRenderer[] layers, float alpha)
        {
            // Bước 1: Đặt giá trị Alpha cho toàn bộ các layer SpriteRenderer trong cụm Sky
            for (int i = 0; i < layers.Length; i++)
            {
                Color c = layers[i].color;
                c.a = alpha;
                layers[i].color = c;
            }
        }
    }
}
