using System.Collections;
using System.Collections.Generic;
using Swiping.Combat;
using UnityEngine;

namespace Swiping.Skills
{
    public class AstralStarfallSkill : DrawSkillInstanceBase
    {
        [Header("References")]
        [SerializeField] private SphereCollider _triggerCollider;
        [SerializeField] private Rigidbody _rb;
        [SerializeField] private Transform _starVisualRoot;
        [SerializeField] private SpriteRenderer[] _starArmRenderers;
        [SerializeField] private SpriteRenderer _centerBurstRenderer;

        [Header("Cân bằng theo Cấp thẻ (1 -> 5)")]
        [SerializeField] private float[] _totalCoeffByLevel = { 2.20f, 2.45f, 2.70f, 2.95f, 3.20f };
        [SerializeField] private int[] _starPulseCountByLevel = { 3, 3, 4, 4, 5 };
        [SerializeField] private float[] _slowRatioByLevel = { 0.25f, 0.30f, 0.35f, 0.40f, 0.45f };
        [SerializeField] private float _finalBurstShare = 0.45f;
        [SerializeField] private float _pulseInterval = 0.24f;

        private void Awake()
        {
            // Bước 1: Kiểm tra các tham chiếu bắt buộc từ Inspector
            if (_triggerCollider == null || _rb == null || _starVisualRoot == null)
            {
                Debug.LogError($"[{nameof(AstralStarfallSkill)}] Thiếu tham chiếu (_triggerCollider, _rb hoặc _starVisualRoot) trên {gameObject.name}. Hãy gán trong Inspector.", this);
                enabled = false;
                return;
            }

            if (!_triggerCollider.isTrigger)
            {
                Debug.LogWarning($"[{nameof(AstralStarfallSkill)}] SphereCollider trên {gameObject.name} phải bật Is Trigger.", this);
            }
        }

        public override void Initialize(SkillCastContext context)
        {
            // Bước 1: Khởi tạo vùng tinh trận và bắt đầu chuỗi nổ sao
            base.Initialize(context);
            StartCoroutine(StarfallRoutine());
        }

        private void OnTriggerEnter(Collider other)
        {
            // Bước 1: Ghi nhận mục tiêu vào vùng sao và áp dụng Slow tức thì
            TrackTriggerEnter(other);
            if (IsInitialized && other.TryGetComponent<IStatusReceiver>(out var receiver))
            {
                int idx = Mathf.Clamp(Context.CardCount - 1, 0, _slowRatioByLevel.Length - 1);
                receiver.ApplySlow(_slowRatioByLevel[idx], 1.5f);
            }
        }

        private void OnTriggerExit(Collider other)
        {
            // Bước 1: Loại bỏ mục tiêu rời khỏi vùng tinh trận
            TrackTriggerExit(other);
        }

        private IEnumerator StarfallRoutine()
        {
            // Bước 1: Đợi bước vật lý kế tiếp để phát hiện mục tiêu trong vùng
            yield return new WaitForFixedUpdate();

            int idx = Mathf.Clamp(Context.CardCount - 1, 0, 4);
            float totalCoeff = _totalCoeffByLevel[Mathf.Min(idx, _totalCoeffByLevel.Length - 1)];
            int pulses = _starPulseCountByLevel[Mathf.Min(idx, _starPulseCountByLevel.Length - 1)];
            float slowRatio = _slowRatioByLevel[Mathf.Min(idx, _slowRatioByLevel.Length - 1)];

            float finalCoeff = totalCoeff * _finalBurstShare;
            float perPulseCoeff = (totalCoeff - finalCoeff) / Mathf.Max(1, pulses);

            // Bước 2: Làm chậm toàn bộ mục tiêu và kích nổ liên hoàn theo các đỉnh sao
            for (int p = 0; p < pulses; p++)
            {
                HighlightArm(p);
                ApplyDamageAndSlowToInsideTargets(perPulseCoeff, slowRatio, _pulseInterval + 0.4f);
                yield return new WaitForSeconds(_pulseInterval);
            }

            // Bước 3: Kích hoạt vụ nổ lớn trung tâm kết thúc kỹ năng
            if (_centerBurstRenderer != null)
            {
                Color c = _centerBurstRenderer.color;
                c.a = 0.95f;
                _centerBurstRenderer.color = c;
                _centerBurstRenderer.transform.localScale *= 1.35f;
            }

            ApplyDamageAndSlowToInsideTargets(finalCoeff, slowRatio, 0.8f);

            float fade = 0f;
            while (fade < 0.3f)
            {
                fade += Time.deltaTime;
                float alpha = 1f - Mathf.Clamp01(fade / 0.3f);
                SetAllAlpha(alpha);
                yield return null;
            }

            Destroy(gameObject);
        }

        private void ApplyDamageAndSlowToInsideTargets(float coeff, float slowRatio, float slowDuration)
        {
            IReadOnlyList<IDamageable> targets = GetAliveTargetsInsideSnapshot();
            for (int i = 0; i < targets.Count; i++)
            {
                IDamageable target = targets[i];
                target.TakeDamage(CreateSkillDamagePayload(coeff));
                if (target is Component comp && comp.TryGetComponent<IStatusReceiver>(out var receiver))
                {
                    receiver.ApplySlow(slowRatio, slowDuration);
                }
            }
        }

        private void HighlightArm(int pulseIndex)
        {
            if (_starArmRenderers == null || _starArmRenderers.Length == 0)
            {
                return;
            }

            int activeArm = pulseIndex % _starArmRenderers.Length;
            for (int i = 0; i < _starArmRenderers.Length; i++)
            {
                if (_starArmRenderers[i] != null)
                {
                    Color c = _starArmRenderers[i].color;
                    c.a = i == activeArm ? 0.95f : 0.45f;
                    _starArmRenderers[i].color = c;
                }
            }
        }

        private void SetAllAlpha(float factor)
        {
            if (_starArmRenderers != null)
            {
                for (int i = 0; i < _starArmRenderers.Length; i++)
                {
                    if (_starArmRenderers[i] != null)
                    {
                        Color c = _starArmRenderers[i].color;
                        c.a = Mathf.Clamp01(factor * 0.7f);
                        _starArmRenderers[i].color = c;
                    }
                }
            }

            if (_centerBurstRenderer != null)
            {
                Color c = _centerBurstRenderer.color;
                c.a = Mathf.Clamp01(factor * 0.9f);
                _centerBurstRenderer.color = c;
            }
        }
    }
}
