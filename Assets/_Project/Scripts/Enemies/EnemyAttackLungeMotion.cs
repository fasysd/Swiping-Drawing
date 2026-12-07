using System;
using System.Collections;
using UnityEngine;

namespace Swiping.Enemies
{
    public class EnemyAttackLungeMotion : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private Transform _lungeTransform;

        [Header("Settings")]
        [SerializeField] private float _lungeDuration = 0.14f;
        [SerializeField] private float _returnDuration = 0.18f;
        [SerializeField] private AnimationCurve _lungeCurve = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);

        private Vector3 _originLocalPosition;
        private Coroutine _activeRoutine;

        private void Awake()
        {
            // Bước 1: Kiểm tra Transform thực hiện hiệu ứng lao và lưu vị trí gốc cục bộ
            if (_lungeTransform == null)
            {
                Debug.LogError($"[{nameof(EnemyAttackLungeMotion)}] Thiếu _lungeTransform trên {gameObject.name}. Hãy gán trong Inspector.", this);
                enabled = false;
                return;
            }

            _originLocalPosition = _lungeTransform.localPosition;
        }

        public void PlayLunge(Vector3 targetWorldPointXZ, Action onReachApex, Action onCompleted)
        {
            // Bước 1: Hủy hiệu ứng lao cũ nếu còn chạy và bắt đầu chu kỳ lao mới
            if (_activeRoutine != null)
            {
                StopCoroutine(_activeRoutine);
                _lungeTransform.localPosition = _originLocalPosition;
            }

            _activeRoutine = StartCoroutine(LungeRoutine(targetWorldPointXZ, onReachApex, onCompleted));
        }

        public void CancelLunge()
        {
            // Bước 1: Khôi phục ngay vị trí gốc khi bị hủy (ví dụ khi quái chết)
            if (_activeRoutine != null)
            {
                StopCoroutine(_activeRoutine);
                _activeRoutine = null;
            }

            if (_lungeTransform != null)
            {
                _lungeTransform.localPosition = _originLocalPosition;
            }
        }

        private IEnumerator LungeRoutine(Vector3 targetWorldPointXZ, Action onReachApex, Action onCompleted)
        {
            // Bước 1: Chuyển đích đến thế giới sang tọa độ cục bộ trên mặt phẳng XZ
            Transform parent = _lungeTransform.parent;
            Vector3 targetLocal = parent != null ? parent.InverseTransformPoint(targetWorldPointXZ) : targetWorldPointXZ;
            targetLocal.y = _originLocalPosition.y;

            // Bước 2: Lao nhanh từ vị trí gốc tới điểm đích theo AnimationCurve
            float elapsed = 0f;
            float safeLungeDur = Mathf.Max(0.02f, _lungeDuration);
            while (elapsed < safeLungeDur)
            {
                elapsed += Time.deltaTime;
                float t = _lungeCurve.Evaluate(Mathf.Clamp01(elapsed / safeLungeDur));
                _lungeTransform.localPosition = Vector3.LerpUnclamped(_originLocalPosition, targetLocal, t);
                yield return null;
            }

            _lungeTransform.localPosition = targetLocal;

            // Bước 3: Kích hoạt callback gây sát thương hoặc bắn đạn tại đỉnh cú lao
            onReachApex?.Invoke();

            // Bước 4: Rụt mượt về vị trí gốc ban đầu
            float retElapsed = 0f;
            float safeReturnDur = Mathf.Max(0.02f, _returnDuration);
            while (retElapsed < safeReturnDur)
            {
                retElapsed += Time.deltaTime;
                float t = Mathf.Clamp01(retElapsed / safeReturnDur);
                _lungeTransform.localPosition = Vector3.Lerp(targetLocal, _originLocalPosition, t);
                yield return null;
            }

            _lungeTransform.localPosition = _originLocalPosition;
            _activeRoutine = null;
            onCompleted?.Invoke();
        }
    }
}
