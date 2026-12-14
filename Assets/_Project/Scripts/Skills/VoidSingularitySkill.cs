using System.Collections;
using System.Collections.Generic;
using Swiping.Combat;
using UnityEngine;

namespace Swiping.Skills
{
    public class VoidSingularitySkill : DrawSkillInstanceBase
    {
        [Header("Duration & Timing")]
        [SerializeField] private float _duration = 2.5f;
        [SerializeField] private float _initialDelay = 0.3f;
        [SerializeField] private float _tickInterval = 0.25f;
        [SerializeField] private int _maxTicks = 7;

        [Header("Damage & Status Scaling")]
        [SerializeField] private float _baseDamageCoeff = 0.25f;
        [SerializeField] private float _damageCoeffPerLevel = 0.15f;
        [SerializeField] private float _pullSpeed = 4.0f;
        [SerializeField] [Range(0f, 1f)] private float _slowRatio = 0.30f;
        [SerializeField] private float _slowDuration = 0.5f;

        [Header("Skill Audio")]
        [SerializeField] private AudioClip _absorbClip;

        public override void Initialize(SkillCastContext context)
        {
            // Bước 1: Khởi tạo vị trí, kích thước, tự phát SFX và bắt đầu chu kỳ hút + gây sát thương
            base.Initialize(context);
            PlaySkillSfx(_absorbClip, 1f, 0.95f, 1.05f);
            StartCoroutine(SingularityRoutine());
        }

        private IEnumerator SingularityRoutine()
        {
            // Bước 1: Chờ khung vật lý kế tiếp để Trigger thu thập mục tiêu trong vùng
            yield return new WaitForFixedUpdate();

            float levelBonus = Mathf.Max(0, Context.CardCount - 1) * _damageCoeffPerLevel;
            float coeff = _baseDamageCoeff + levelBonus;

            float elapsed = 0f;
            float nextTickTime = _initialDelay;
            int executedTicks = 0;

            // Bước 2: Chạy vòng đời kỹ năng tới hết _duration, kích hoạt tối đa _maxTicks lần
            while (elapsed < _duration)
            {
                if (executedTicks < _maxTicks && elapsed >= nextTickTime)
                {
                    ExecuteSingularityTick(coeff);
                    executedTicks++;
                    nextTickTime += _tickInterval;
                }

                elapsed += Time.deltaTime;
                yield return null;
            }

            // Bước 3: Hết thời gian tồn tại, kết thúc kỹ năng và trả về Pool
            FinishAndReturnToPool();
        }

        private void ExecuteSingularityTick(float coeff)
        {
            // Bước 1: Gây sát thương cho toàn bộ mục tiêu còn sống trong vùng ảnh hưởng
            IReadOnlyList<IDamageable> targets = GetAliveTargetsInsideSnapshot();
            for (int i = 0; i < targets.Count; i++)
            {
                IDamageable target = targets[i];
                DamageResult result = target.TakeDamage(CreateSkillDamagePayload(coeff));

                // Bước 2: Kẻ địch nhận sát thương sẽ bị hút vào tâm kỹ năng và làm chậm 30% tốc độ
                if (result.FinalDamage > 0f && target is Component comp && comp.TryGetComponent<IStatusReceiver>(out var receiver))
                {
                    receiver.ApplyPull(Context.CenterXZ, _pullSpeed, _tickInterval);
                    receiver.ApplySlow(_slowRatio, _slowDuration);
                }
            }
        }
    }
}
