using System.Collections;
using System.Collections.Generic;
using Swiping.Combat;
using UnityEngine;

namespace Swiping.Skills
{
    public class SolarPillarSkill : DrawSkillInstanceBase
    {
        [Header("Duration & Timing")]
        [SerializeField] private float _duration = 2.1f;
        [SerializeField] private float _initialDelay = 0.5f;
        [SerializeField] private float _tickInterval = 0.1f;
        [SerializeField] private int _maxHits = 10;

        [Header("Damage & Stun Scaling")]
        [SerializeField] private float _baseDamageCoeff = 0.15f;
        [SerializeField] private float _damageCoeffPerLevel = 0.10f;
        [SerializeField] private float _baseStunDuration = 2.0f;
        [SerializeField] private float _stunDurationPerLevel = 0.2f;

        [Header("Skill Audio")]
        [SerializeField] private AudioClip _castClip;

        public override void Initialize(SkillCastContext context)
        {
            // Bước 1: Khởi tạo cột thánh quang, tự phát SFX và bắt đầu chuỗi đánh đa nhịp
            base.Initialize(context);
            PlaySkillSfx(_castClip, 1f, 0.95f, 1.05f);
            StartCoroutine(PillarRoutine());
        }

        private IEnumerator PillarRoutine()
        {
            // Bước 1: Chờ khung vật lý kế tiếp để Trigger thu thập mục tiêu trong vùng
            yield return new WaitForFixedUpdate();

            int levelOffset = Mathf.Max(0, Context.CardCount - 1);
            float coeff = _baseDamageCoeff + levelOffset * _damageCoeffPerLevel;
            float stunDuration = _baseStunDuration + levelOffset * _stunDurationPerLevel;

            float elapsed = 0f;
            float nextHitTime = _initialDelay;
            int executedHits = 0;

            // Bước 2: Chạy vòng đời kỹ năng tới hết _duration, kích hoạt tối đa _maxHits lần
            while (elapsed < _duration)
            {
                if (executedHits < _maxHits && elapsed >= nextHitTime)
                {
                    bool isFinalHit = executedHits == _maxHits - 1;
                    ExecutePillarHit(coeff, stunDuration, isFinalHit);
                    executedHits++;
                    nextHitTime += _tickInterval;
                }

                elapsed += Time.deltaTime;
                yield return null;
            }

            // Bước 3: Hết thời gian tồn tại, kết thúc kỹ năng và trả về Pool
            FinishAndReturnToPool();
        }

        private void ExecutePillarHit(float coeff, float stunDuration, bool isFinalHit)
        {
            // Bước 1: Gây sát thương cho các mục tiêu trong vùng ảnh hưởng
            IReadOnlyList<IDamageable> targets = GetAliveTargetsInsideSnapshot();
            for (int i = 0; i < targets.Count; i++)
            {
                IDamageable target = targets[i];
                DamageResult result = target.TakeDamage(CreateSkillDamagePayload(coeff));
                if (result.FinalDamage <= 0f)
                {
                    continue;
                }

                // Bước 2: Áp dụng choáng nếu mục tiêu chưa bị choáng, hoặc reset thời gian choáng ở đòn cuối
                if (target is Component comp && comp.TryGetComponent<IStatusReceiver>(out var receiver))
                {
                    if (isFinalHit)
                    {
                        receiver.ApplyStun(stunDuration * Context.ScaleBonus, resetTimer: true);
                    }
                    else if (!receiver.IsStunned)
                    {
                        receiver.ApplyStun(stunDuration * Context.ScaleBonus, resetTimer: false);
                    }
                }
            }
        }
    }
}
