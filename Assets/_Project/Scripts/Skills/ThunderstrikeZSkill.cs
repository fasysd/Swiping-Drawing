using System.Collections;
using System.Collections.Generic;
using Swiping.Combat;
using UnityEngine;

namespace Swiping.Skills
{
    public class ThunderstrikeZSkill : DrawSkillInstanceBase
    {
        [Header("References")]
        [SerializeField] private Collider[] _zSegmentTriggers;
        [SerializeField] private Rigidbody _rb;
        [SerializeField] private SpriteRenderer[] _visualRenderers;

        [Header("Cân bằng theo Cấp thẻ (1 -> 5)")]
        [SerializeField] private float[] _primaryCoeffByLevel = { 1.60f, 1.80f, 1.95f, 2.15f, 2.40f };
        [SerializeField] private float[] _stunDurationByLevel = { 0.80f, 1.00f, 1.20f, 1.40f, 1.60f };
        [SerializeField] private float _aftershockCoeffRatio = 0.45f;
        [SerializeField] private float _aftershockDelay = 0.45f;
        [SerializeField] private float _fadeOutDuration = 0.35f;

        private void Awake()
        {
            // Bước 1: Kiểm tra mảng trigger của 3 đoạn chữ Z và Rigidbody bắt buộc
            if (_rb == null || _zSegmentTriggers == null || _zSegmentTriggers.Length == 0)
            {
                Debug.LogError($"[{nameof(ThunderstrikeZSkill)}] Thiếu _rb hoặc _zSegmentTriggers trên {gameObject.name}. Hãy gán trong Inspector.", this);
                enabled = false;
                return;
            }

            for (int i = 0; i < _zSegmentTriggers.Length; i++)
            {
                if (_zSegmentTriggers[i] == null || !_zSegmentTriggers[i].isTrigger)
                {
                    Debug.LogWarning($"[{nameof(ThunderstrikeZSkill)}] Collider đoạn chữ Z tại vị trí {i} phải được gán và bật Is Trigger.", this);
                }
            }
        }

        public override void Initialize(SkillCastContext context)
        {
            // Bước 1: Đặt vị trí, kích cỡ chữ Z và chạy chuỗi nổ sét
            base.Initialize(context);
            StartCoroutine(ThunderRoutine());
        }

        private void OnTriggerEnter(Collider other)
        {
            // Bước 1: Ghi nhận mục tiêu nằm trên bất kỳ nhánh nào của chữ Z
            TrackTriggerEnter(other);
        }

        private void OnTriggerExit(Collider other)
        {
            // Bước 1: Cập nhật khi mục tiêu rời khỏi nhánh chữ Z
            TrackTriggerExit(other);
        }

        private IEnumerator ThunderRoutine()
        {
            // Bước 1: Đợi bước vật lý kế tiếp để các BoxCollider chữ Z thu thập mục tiêu
            yield return new WaitForFixedUpdate();

            int idx = Mathf.Clamp(Context.CardCount - 1, 0, 4);
            float primaryCoeff = _primaryCoeffByLevel[Mathf.Min(idx, _primaryCoeffByLevel.Length - 1)];
            float stunDuration = _stunDurationByLevel[Mathf.Min(idx, _stunDurationByLevel.Length - 1)];

            // Bước 2: Giáng đợt sét chính gây sát thương nổ và Làm choáng (Stun)
            ApplyLightningBurst(primaryCoeff, stunDuration);

            // Bước 3: Từ thẻ 3 trở lên, chớp sáng lại và kích hoạt thêm 1 đợt sét dư chấn
            if (Context.CardCount >= 3)
            {
                float waitElapsed = 0f;
                while (waitElapsed < _aftershockDelay)
                {
                    waitElapsed += Time.deltaTime;
                    SetVisualAlpha(Mathf.Lerp(0.85f, 0.25f, waitElapsed / _aftershockDelay));
                    yield return null;
                }

                SetVisualAlpha(1f);
                ApplyLightningBurst(primaryCoeff * _aftershockCoeffRatio, stunDuration * 0.5f);
            }

            // Bước 4: Mờ dần nét sét chữ Z rồi hủy GameObject
            float fadeElapsed = 0f;
            while (fadeElapsed < _fadeOutDuration)
            {
                fadeElapsed += Time.deltaTime;
                SetVisualAlpha(1f - Mathf.Clamp01(fadeElapsed / _fadeOutDuration));
                yield return null;
            }

            Destroy(gameObject);
        }

        private void ApplyLightningBurst(float coeff, float stunDuration)
        {
            IReadOnlyList<IDamageable> targets = GetAliveTargetsInsideSnapshot();
            for (int i = 0; i < targets.Count; i++)
            {
                IDamageable target = targets[i];
                target.TakeDamage(CreateSkillDamagePayload(coeff));

                if (target is Component comp && comp.TryGetComponent<IStatusReceiver>(out var statusReceiver))
                {
                    statusReceiver.ApplyStun(stunDuration);
                }
            }
        }

        private void SetVisualAlpha(float alpha)
        {
            if (_visualRenderers == null)
            {
                return;
            }

            for (int i = 0; i < _visualRenderers.Length; i++)
            {
                SpriteRenderer sr = _visualRenderers[i];
                if (sr != null)
                {
                    Color c = sr.color;
                    c.a = Mathf.Clamp01(alpha * 0.90f);
                    sr.color = c;
                }
            }
        }
    }
}
