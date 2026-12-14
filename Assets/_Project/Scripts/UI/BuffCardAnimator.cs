using System.Collections;
using System.Collections.Generic;
using Swiping.Audio;
using UnityEngine;

namespace Swiping.UI
{
    public class BuffCardAnimator : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private RectTransform _visualRoot;
        [SerializeField] private GameObject _backFaceRoot;
        [SerializeField] private GameObject _frontFaceRoot;

        [Header("Audio")]
        [SerializeField] private AudioSource _audioSource;
        [SerializeField] private AudioClip _flipClip;

        [Header("Flip Settings")]
        [SerializeField] private int _flipHalfTurns = 5;
        [SerializeField] private float _appearDuration = 0.55f;
        [SerializeField] private float _retractDuration = 0.45f;
        [SerializeField] private AnimationCurve _flipEaseCurve = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);

        [Header("Slide Settings")]
        [SerializeField] private AnimationCurve _slideEaseCurve = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);

        private readonly Dictionary<AudioClip, float> _lastPlayedSfxTimes = new Dictionary<AudioClip, float>();

        public float AppearDuration => _appearDuration;
        public float RetractDuration => _retractDuration;

        private void Awake()
        {
            // Bước 1: Kiểm tra đầy đủ tham chiếu cấu trúc 2 mặt của thẻ và AudioSource từ Inspector
            if (_visualRoot == null || _backFaceRoot == null || _frontFaceRoot == null || _audioSource == null)
            {
                Debug.LogError($"[{nameof(BuffCardAnimator)}] Thiếu tham chiếu VisualRoot/BackFaceRoot/FrontFaceRoot hoặc _audioSource trên {gameObject.name}. Hãy gán đầy đủ trong Inspector.", this);
                enabled = false;
                return;
            }

            // Bước 2: Cảnh báo nếu số nửa vòng xoay không phải số lẻ dương (không kết thúc ở mặt đối diện)
            if (_flipHalfTurns <= 0 || _flipHalfTurns % 2 == 0)
            {
                Debug.LogWarning($"[{nameof(BuffCardAnimator)}] Flip Half Turns trên {gameObject.name} nên là số lẻ dương (ví dụ 5 = 2.5 vòng) để lật mượt sang mặt đối diện.", this);
            }
        }

        public void ResetToRestBack()
        {
            // Bước 1: Đưa vị trí, tỉ lệ về trạng thái nghỉ và hiển thị mặt sau
            ResetVisualTransform();
            SetFace(showFront: false);
        }

        public void ResetToRestFront()
        {
            // Bước 1: Đưa vị trí, tỉ lệ về trạng thái nghỉ và hiển thị mặt trước
            ResetVisualTransform();
            SetFace(showFront: true);
        }

        public IEnumerator PlayAppearCoroutine()
        {
            // Bước 1: Chạy hiệu ứng xuất hiện từ mặt sau -> xoay quanh trục Y -> kết thúc ở mặt trước
            yield return PlayFlipCoroutine(startWithFront: false, duration: _appearDuration);
        }

        public IEnumerator PlayRetractCoroutine()
        {
            // Bước 1: Chạy hiệu ứng thu hồi từ mặt trước -> xoay quanh trục Y -> kết thúc ở mặt sau
            yield return PlayFlipCoroutine(startWithFront: true, duration: _retractDuration);
        }

        public IEnumerator PlaySlideOutCoroutine(float offsetY, float duration)
        {
            // Bước 1: Ghi nhận vị trí ban đầu và vị trí đích theo trục Y trên VisualRoot
            Vector2 startPosition = _visualRoot.anchoredPosition;
            Vector2 targetPosition = startPosition + new Vector2(0f, offsetY);

            if (duration <= 0f)
            {
                _visualRoot.anchoredPosition = targetPosition;
                yield break;
            }

            // Bước 2: Nội suy vị trí theo Time.unscaledDeltaTime vì Time.timeScale = 0 khi chọn buff
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float normalizedTime = Mathf.Clamp01(elapsed / duration);
                float easedTime = EvaluateCurve(_slideEaseCurve, normalizedTime);

                _visualRoot.anchoredPosition = Vector2.LerpUnclamped(startPosition, targetPosition, easedTime);
                yield return null;
            }

            // Bước 3: Khóa vị trí đích chính xác sau khi hoàn tất
            _visualRoot.anchoredPosition = targetPosition;
        }

        private IEnumerator PlayFlipCoroutine(bool startWithFront, float duration)
        {
            // Bước 1: Đặt thẻ về đúng mặt bắt đầu và chuẩn bị tổng góc xoay
            SetFace(startWithFront);
            _visualRoot.localScale = Vector3.one;

            LocalAudioUtility.TryPlayThrottled(_audioSource, _flipClip, _lastPlayedSfxTimes, 0.06f, 0.8f, 1.1f, 1.2f);

            int halfTurns = Mathf.Max(1, _flipHalfTurns);
            float totalAngleDegrees = halfTurns * 180f;

            if (duration <= 0f)
            {
                SetFace(!startWithFront);
                yield break;
            }

            // Bước 2: Xoay thẻ theo trục Y giả lập bằng scale.x = |cos(angle)| để chữ và ảnh không bao giờ bị lật ngược gương
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float normalizedTime = Mathf.Clamp01(elapsed / duration);
                float easedTime = EvaluateCurve(_flipEaseCurve, normalizedTime);

                float currentAngleDegrees = totalAngleDegrees * easedTime;
                float cosValue = Mathf.Cos(currentAngleDegrees * Mathf.Deg2Rad);

                bool showFront = cosValue >= 0f ? startWithFront : !startWithFront;
                SetFace(showFront);

                float scaleX = Mathf.Max(0.0001f, Mathf.Abs(cosValue));
                _visualRoot.localScale = new Vector3(scaleX, 1f, 1f);

                yield return null;
            }

            // Bước 3: Chốt trạng thái cuối ở tỉ lệ 1 và đúng mặt đích
            _visualRoot.localScale = Vector3.one;
            SetFace(!startWithFront);
        }

        private void ResetVisualTransform()
        {
            _visualRoot.anchoredPosition = Vector2.zero;
            _visualRoot.localScale = Vector3.one;
        }

        private void SetFace(bool showFront)
        {
            if (_frontFaceRoot.activeSelf != showFront)
            {
                _frontFaceRoot.SetActive(showFront);
            }

            bool showBack = !showFront;
            if (_backFaceRoot.activeSelf != showBack)
            {
                _backFaceRoot.SetActive(showBack);
            }
        }

        private static float EvaluateCurve(AnimationCurve curve, float t)
        {
            if (curve == null || curve.length == 0)
            {
                return t;
            }

            return curve.Evaluate(t);
        }
    }
}
