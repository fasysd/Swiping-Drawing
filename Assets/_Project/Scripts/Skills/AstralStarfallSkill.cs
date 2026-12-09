using System.Collections;
using System.Collections.Generic;
using Swiping.Combat;
using UnityEngine;

namespace Swiping.Skills
{
    public class AstralStarfallSkill : DrawSkillInstanceBase
    {
        [Header("Duration & Timing")]
        [SerializeField] private float _duration = 2.0f;
        [SerializeField] private float _initialDelay = 0.5f;
        [SerializeField] private float _tickInterval = 0.35f;
        [SerializeField] private int _maxHits = 5;

        [Header("Damage & Status Scaling")]
        [SerializeField] private float _baseDamageCoeff = 0.50f;
        [SerializeField] private float _damageCoeffPerLevel = 0.20f;
        [SerializeField] private float _finalBaseDamageCoeff = 2.00f;
        [SerializeField] private float _finalDamageCoeffPerLevel = 0.35f;
        [SerializeField] private float _stunDuration = 0.15f;
        [SerializeField] private float _healValuePerWave = 0.2f;

        public override void Initialize(SkillCastContext context)
        {
            // Bước 1: Khởi tạo vùng tinh trận và bắt đầu chuỗi giáng sao
            base.Initialize(context);
            StartCoroutine(StarfallRoutine());
        }

        private IEnumerator StarfallRoutine()
        {
            // Bước 1: Chờ khung vật lý kế tiếp để Trigger thu thập mục tiêu trong vùng
            yield return new WaitForFixedUpdate();

            int levelOffset = Mathf.Max(0, Context.CardCount - 1);
            float normalCoeff = _baseDamageCoeff + levelOffset * _damageCoeffPerLevel;
            float finalCoeff = _finalBaseDamageCoeff + levelOffset * _finalDamageCoeffPerLevel;

            float elapsed = 0f;
            float nextHitTime = _initialDelay;
            int executedHits = 0;

            // Bước 2: Chạy vòng đời kỹ năng tới hết _duration, kích hoạt tối đa _maxHits lần
            while (elapsed < _duration)
            {
                if (executedHits < _maxHits && elapsed >= nextHitTime)
                {
                    bool isFinalHit = executedHits == _maxHits - 1;
                    ExecuteStarfallHit(isFinalHit ? finalCoeff : normalCoeff);
                    executedHits++;
                    nextHitTime += _tickInterval;
                }

                elapsed += Time.deltaTime;
                yield return null;
            }

            // Bước 3: Hết thời gian tồn tại, kết thúc kỹ năng và trả về Pool
            FinishAndReturnToPool();
        }

        private void ExecuteStarfallHit(float coeff)
        {
            // Bước 1: Gây sát thương và làm choáng 0.15s bất kỳ kẻ địch nào nhận sát thương từ kỹ năng
            IReadOnlyList<IDamageable> targets = GetAliveTargetsInsideSnapshot();
            if(targets.Count > 0)
                Context.PlayerHealth.Heal(Context.PlayerStats.MaxHP * _healValuePerWave * Context.ScaleBonus);
            for (int i = 0; i < targets.Count; i++)
            {
                IDamageable target = targets[i];
                DamageResult result = target.TakeDamage(CreateSkillDamagePayload(coeff));
                if (result.FinalDamage > 0f && target is Component comp && comp.TryGetComponent<IStatusReceiver>(out var receiver))
                {
                    receiver.ApplyStun(_stunDuration * Context.ScaleBonus);
                }
            }
        }
    }
}
