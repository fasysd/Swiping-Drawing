using System.Collections;
using System.Collections.Generic;
using Swiping.Combat;
using UnityEngine;

namespace Swiping.Skills
{
    public class InkWardSkill : DrawSkillInstanceBase
    {
        [Header("References")]
        [SerializeField] private SphereCollider _triggerCollider;
        [SerializeField] private Rigidbody _rb;
        [SerializeField] private Transform _visualRoot;
        [SerializeField] private SpriteRenderer[] _visualRenderers;

        [Header("Cân bằng theo Cấp thẻ (1 -> 5)")]
        [SerializeField] private float[] _skillCoeffByLevel = { 0.80f, 0.90f, 1.00f, 1.10f, 1.20f };
        [SerializeField] private float[] _shieldAmountByLevel = { 18f, 24f, 30f, 38f, 50f };
        [SerializeField] private float[] _knockbackForceByLevel = { 4.5f, 5.5f, 6.5f, 7.5f, 9.5f };
        [SerializeField] private float _level5RadiusMultiplier = 1.25f;
        [SerializeField] private float _activeDuration = 0.45f;

        private readonly HashSet<IDamageable> _hitTargets = new HashSet<IDamageable>();
        private float _currentCoeff;
        private float _currentKnockback;
        private bool _canHit;

        private void Awake()
        {
            // Bước 1: Kiểm tra các tham chiếu bắt buộc từ Inspector
            if (_triggerCollider == null || _rb == null || _visualRoot == null)
            {
                Debug.LogError($"[{nameof(InkWardSkill)}] Thiếu tham chiếu (_triggerCollider, _rb hoặc _visualRoot) trên {gameObject.name}. Hãy gán trong Inspector.", this);
                enabled = false;
                return;
            }

            if (!_triggerCollider.isTrigger)
            {
                Debug.LogWarning($"[{nameof(InkWardSkill)}] SphereCollider trên {gameObject.name} phải bật Is Trigger.", this);
            }
        }

        public override void Initialize(SkillCastContext context)
        {
            // Bước 1: Áp dụng kích thước và vị trí từ ngữ cảnh thi triển
            base.Initialize(context);

            int idx = Mathf.Clamp(context.CardCount - 1, 0, 4);
            _currentCoeff = _skillCoeffByLevel[Mathf.Min(idx, _skillCoeffByLevel.Length - 1)];
            float shieldAmount = _shieldAmountByLevel[Mathf.Min(idx, _shieldAmountByLevel.Length - 1)];
            _currentKnockback = _knockbackForceByLevel[Mathf.Min(idx, _knockbackForceByLevel.Length - 1)];

            // Bước 2: Ở thẻ cấp 5, mở rộng phạm vi đẩy lùi xung kích
            if (context.CardCount >= 5)
            {
                float expandedSize = context.ClampedWorldSize * _level5RadiusMultiplier;
                transform.localScale = new Vector3(expandedSize, 1f, expandedSize);
            }

            // Bước 3: Cộng Khiên trực tiếp vào bể Khiên dùng chung của nhân vật
            if (context.PlayerHealth != null)
            {
                context.PlayerHealth.AddShield(shieldAmount);
            }

            // Bước 4: Bắt đầu vòng đời xung kích và hiệu ứng mờ dần
            _hitTargets.Clear();
            _canHit = true;
            StartCoroutine(LifecycleRoutine());
        }

        private void OnTriggerEnter(Collider other)
        {
            // Bước 1: Gây sát thương 1 lần và đẩy lùi các mục tiêu chạm vào xung kích
            if (!IsInitialized || !_canHit)
            {
                return;
            }

            if (!other.TryGetComponent<IDamageable>(out var target) || target.IsDead)
            {
                return;
            }

            if (!_hitTargets.Add(target))
            {
                return;
            }

            DamagePayload payload = CreateSkillDamagePayload(_currentCoeff);
            target.TakeDamage(payload);

            if (other.TryGetComponent<IStatusReceiver>(out var statusReceiver))
            {
                Vector3 targetPos = GetTargetWorldPosition(target, transform.position);
                Vector3 outDir = targetPos - Context.CenterXZ;
                outDir.y = 0f;
                if (outDir.sqrMagnitude < 0.001f)
                {
                    outDir = Vector3.forward;
                }

                statusReceiver.ApplyKnockback(outDir.normalized, _currentKnockback);
            }
        }

        private IEnumerator LifecycleRoutine()
        {
            // Bước 1: Cho phép trigger hoạt động trong cửa sổ đầu rồi mờ dần hình ảnh phạm vi trên mặt phẳng XZ
            float elapsed = 0f;
            Vector3 targetScale = transform.localScale;
            Vector3 startScale = targetScale * 0.45f;

            while (elapsed < _activeDuration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / _activeDuration);
                transform.localScale = Vector3.Lerp(startScale, targetScale, Mathf.Sqrt(t));

                if (t > 0.55f)
                {
                    _canHit = false;
                }

                SetVisualAlpha(1f - t);
                yield return null;
            }

            Destroy(gameObject);
        }

        private void SetVisualAlpha(float alphaFactor)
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
                    c.a = Mathf.Clamp01(alphaFactor * (i == 0 ? 0.40f : 0.90f));
                    sr.color = c;
                }
            }
        }
    }
}
