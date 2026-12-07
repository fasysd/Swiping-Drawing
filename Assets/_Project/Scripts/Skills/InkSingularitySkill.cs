using System.Collections;
using System.Collections.Generic;
using Swiping.Combat;
using UnityEngine;

namespace Swiping.Skills
{
    public class InkSingularitySkill : DrawSkillInstanceBase
    {
        [Header("References")]
        [SerializeField] private SphereCollider _triggerCollider;
        [SerializeField] private Rigidbody _rb;
        [SerializeField] private Transform _vortexVisualRoot;
        [SerializeField] private SpriteRenderer[] _visualRenderers;

        [Header("Cân bằng theo Cấp thẻ (1 -> 5)")]
        [SerializeField] private float[] _totalCoeffByLevel = { 3.00f, 3.35f, 3.70f, 4.10f, 4.50f };
        [SerializeField] private float[] _durationByLevel = { 2.0f, 2.3f, 2.6f, 2.9f, 3.2f };
        [SerializeField] private float[] _pullSpeedByLevel = { 2.2f, 2.6f, 3.0f, 3.5f, 4.2f };
        [SerializeField] private int[] _tickCountByLevel = { 4, 4, 5, 5, 6 };
        [SerializeField] private float _finalImplosionShare = 0.45f;
        [SerializeField] private float _level5ArmorPenetration = 0.35f;
        [SerializeField] private float _spinSpeedDegPerSec = 320f;

        private float _pullSpeed;
        private bool _isPulling;

        private void Awake()
        {
            // Bước 1: Kiểm tra các tham chiếu bắt buộc từ Inspector
            if (_triggerCollider == null || _rb == null || _vortexVisualRoot == null)
            {
                Debug.LogError($"[{nameof(InkSingularitySkill)}] Thiếu tham chiếu (_triggerCollider, _rb hoặc _vortexVisualRoot) trên {gameObject.name}. Hãy gán trong Inspector.", this);
                enabled = false;
                return;
            }

            if (!_triggerCollider.isTrigger)
            {
                Debug.LogWarning($"[{nameof(InkSingularitySkill)}] SphereCollider trên {gameObject.name} phải bật Is Trigger.", this);
            }
        }

        public override void Initialize(SkillCastContext context)
        {
            // Bước 1: Khởi tạo hố đen xoáy mực và kích hoạt chu kỳ hút + nổ kết liễu
            base.Initialize(context);
            _isPulling = true;
            StartCoroutine(SingularityRoutine());
        }

        private void FixedUpdate()
        {
            // Bước 1: Liên tục hút các mục tiêu trong vùng về tâm hố đen trên mặt phẳng XZ
            if (!IsInitialized || !_isPulling)
            {
                return;
            }

            IReadOnlyList<IDamageable> targets = GetAliveTargetsInsideSnapshot();
            for (int i = 0; i < targets.Count; i++)
            {
                if (targets[i] is Component comp && comp.TryGetComponent<IStatusReceiver>(out var receiver))
                {
                    receiver.ApplyPull(Context.CenterXZ, _pullSpeed, Time.fixedDeltaTime);
                }
            }
        }

        private void OnTriggerEnter(Collider other)
        {
            // Bước 1: Ghi nhận mục tiêu vào vùng xoáy mực
            TrackTriggerEnter(other);
        }

        private void OnTriggerExit(Collider other)
        {
            // Bước 1: Loại bỏ mục tiêu rời khỏi vùng xoáy mực
            TrackTriggerExit(other);
        }

        private IEnumerator SingularityRoutine()
        {
            // Bước 1: Đợi bước vật lý kế tiếp để Trigger thu thập mục tiêu trong vùng
            yield return new WaitForFixedUpdate();

            int idx = Mathf.Clamp(Context.CardCount - 1, 0, 4);
            float totalCoeff = _totalCoeffByLevel[Mathf.Min(idx, _totalCoeffByLevel.Length - 1)];
            float duration = _durationByLevel[Mathf.Min(idx, _durationByLevel.Length - 1)];
            _pullSpeed = _pullSpeedByLevel[Mathf.Min(idx, _pullSpeedByLevel.Length - 1)];
            int ticks = _tickCountByLevel[Mathf.Min(idx, _tickCountByLevel.Length - 1)];
            float armorPen = Context.CardCount >= 5 ? _level5ArmorPenetration : 0f;

            float finalCoeff = totalCoeff * _finalImplosionShare;
            float perTickCoeff = (totalCoeff - finalCoeff) / Mathf.Max(1, ticks);
            float tickInterval = duration / Mathf.Max(1, ticks);

            float elapsed = 0f;
            int executedTicks = 0;

            // Bước 2: Xoáy hình ảnh, kéo mục tiêu và gây sát thương theo từng nhịp
            while (elapsed < duration)
            {
                _vortexVisualRoot.Rotate(Vector3.up, _spinSpeedDegPerSec * Time.deltaTime, Space.World);

                if (executedTicks < ticks && elapsed >= executedTicks * tickInterval)
                {
                    DealDamageToInsideTargets(perTickCoeff, armorPen);
                    executedTicks++;
                }

                elapsed += Time.deltaTime;
                yield return null;
            }

            while (executedTicks < ticks)
            {
                DealDamageToInsideTargets(perTickCoeff, armorPen);
                executedTicks++;
            }

            // Bước 3: Ngừng hút và kích hoạt vụ nổ cực đại kết liễu
            _isPulling = false;
            DealDamageToInsideTargets(finalCoeff, armorPen);

            float fade = 0f;
            Vector3 burstStartScale = transform.localScale;
            Vector3 burstEndScale = burstStartScale * 1.25f;
            while (fade < 0.25f)
            {
                fade += Time.deltaTime;
                float t = Mathf.Clamp01(fade / 0.25f);
                transform.localScale = Vector3.Lerp(burstStartScale, burstEndScale, t);
                SetVisualAlpha(1f - t);
                yield return null;
            }

            Destroy(gameObject);
        }

        private void DealDamageToInsideTargets(float coeff, float armorPen)
        {
            IReadOnlyList<IDamageable> targets = GetAliveTargetsInsideSnapshot();
            for (int i = 0; i < targets.Count; i++)
            {
                DamagePayload payload = CreateSkillDamagePayload(coeff, 0f, armorPen);
                targets[i].TakeDamage(payload);
            }
        }

        private void SetVisualAlpha(float factor)
        {
            if (_visualRenderers == null)
            {
                return;
            }

            for (int i = 0; i < _visualRenderers.Length; i++)
            {
                if (_visualRenderers[i] != null)
                {
                    Color c = _visualRenderers[i].color;
                    c.a = Mathf.Clamp01(factor * 0.85f);
                    _visualRenderers[i].color = c;
                }
            }
        }
    }
}
