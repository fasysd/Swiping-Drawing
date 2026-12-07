using System.Collections;
using System.Collections.Generic;
using Swiping.Combat;
using UnityEngine;

namespace Swiping.Skills
{
    public class TriBladeSealSkill : DrawSkillInstanceBase
    {
        [Header("References")]
        [SerializeField] private SphereCollider _triggerCollider;
        [SerializeField] private Rigidbody _rb;
        [SerializeField] private Transform _rotatingSealVisual;
        [SerializeField] private SpriteRenderer[] _visualRenderers;

        [Header("Cân bằng theo Cấp thẻ (1 -> 5)")]
        [SerializeField] private float[] _totalCoeffByLevel = { 1.20f, 1.35f, 1.50f, 1.65f, 1.80f };
        [SerializeField] private int[] _slashWavesByLevel = { 2, 2, 3, 3, 3 };
        [SerializeField] private float _level5BonusCritChance = 0.25f;
        [SerializeField] private float _totalDuration = 1.20f;
        [SerializeField] private float _spinSpeedDegPerSec = 270f;

        private void Awake()
        {
            // Bước 1: Kiểm tra các tham chiếu bắt buộc từ Inspector
            if (_triggerCollider == null || _rb == null || _rotatingSealVisual == null)
            {
                Debug.LogError($"[{nameof(TriBladeSealSkill)}] Thiếu tham chiếu (_triggerCollider, _rb hoặc _rotatingSealVisual) trên {gameObject.name}. Hãy gán trong Inspector.", this);
                enabled = false;
                return;
            }

            if (!_triggerCollider.isTrigger)
            {
                Debug.LogWarning($"[{nameof(TriBladeSealSkill)}] SphereCollider trên {gameObject.name} phải bật Is Trigger.", this);
            }
        }

        public override void Initialize(SkillCastContext context)
        {
            // Bước 1: Thiết lập vị trí, kích thước và bắt đầu chu kỳ chém đa nhịp
            base.Initialize(context);
            StartCoroutine(SealRoutine());
        }

        private void OnTriggerEnter(Collider other)
        {
            // Bước 1: Ghi nhận mục tiêu đi vào ấn tam giác
            TrackTriggerEnter(other);
        }

        private void OnTriggerExit(Collider other)
        {
            // Bước 1: Loại bỏ mục tiêu rời khỏi ấn tam giác
            TrackTriggerExit(other);
        }

        private IEnumerator SealRoutine()
        {
            // Bước 1: Đợi 1 bước FixedUpdate để Trigger thu thập các mục tiêu đang đứng sẵn trong vùng
            yield return new WaitForFixedUpdate();

            int idx = Mathf.Clamp(Context.CardCount - 1, 0, 4);
            float totalCoeff = _totalCoeffByLevel[Mathf.Min(idx, _totalCoeffByLevel.Length - 1)];
            int waves = _slashWavesByLevel[Mathf.Min(idx, _slashWavesByLevel.Length - 1)];
            float perWaveCoeff = totalCoeff / Mathf.Max(1, waves);
            float extraCrit = Context.CardCount >= 5 ? _level5BonusCritChance : 0f;
            float waveInterval = _totalDuration / Mathf.Max(1, waves);

            float elapsed = 0f;
            int executedWaves = 0;

            // Bước 2: Xoay ấn tam giác liên tục và kích hoạt các đợt chém theo nhịp
            while (elapsed < _totalDuration)
            {
                _rotatingSealVisual.Rotate(Vector3.up, _spinSpeedDegPerSec * Time.deltaTime, Space.World);

                float nextWaveTime = executedWaves * waveInterval;
                if (executedWaves < waves && elapsed >= nextWaveTime)
                {
                    ExecuteSlashWave(perWaveCoeff, extraCrit);
                    executedWaves++;
                }

                elapsed += Time.deltaTime;
                SetVisualAlpha(Mathf.Lerp(0.95f, 0.25f, elapsed / _totalDuration));
                yield return null;
            }

            while (executedWaves < waves)
            {
                ExecuteSlashWave(perWaveCoeff, extraCrit);
                executedWaves++;
            }

            Destroy(gameObject);
        }

        private void ExecuteSlashWave(float waveCoeff, float extraCrit)
        {
            // Bước 1: Gây sát thương cho toàn bộ mục tiêu còn sống đang nằm trong ấn
            IReadOnlyList<IDamageable> targets = GetAliveTargetsInsideSnapshot();
            for (int i = 0; i < targets.Count; i++)
            {
                DamagePayload payload = CreateSkillDamagePayload(waveCoeff, extraCrit);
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
                SpriteRenderer sr = _visualRenderers[i];
                if (sr != null)
                {
                    Color c = sr.color;
                    c.a = Mathf.Clamp01(factor * (i == 0 ? 0.35f : 0.90f));
                    sr.color = c;
                }
            }
        }
    }
}
