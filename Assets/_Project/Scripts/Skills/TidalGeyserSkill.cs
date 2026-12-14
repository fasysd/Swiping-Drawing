using System.Collections;
using System.Collections.Generic;
using Swiping.Combat;
using UnityEngine;

namespace Swiping.Skills
{
    public class TidalGeyserSkill : DrawSkillInstanceBase
    {
        [Header("Duration & Timing")]
        [SerializeField] private float _duration = 2.4f;
        [SerializeField] private float _eruptionDelay = 1.2f;

        [Header("Pre-Eruption Pull")]
        [SerializeField] private float _pullInterval = 0.25f;
        [SerializeField] private float _pullSpeed = 4.0f;

        [Header("Damage, Knockback & Shield Scaling")]
        [SerializeField] private float _baseDamageCoeff = 1.50f;
        [SerializeField] private float _damageCoeffPerLevel = 0.20f;
        [SerializeField] private float _knockbackForce = 7.0f;
        [SerializeField] private float _baseShieldMaxHpRatio = 0.10f;
        [SerializeField] private float _shieldMaxHpRatioPerLevel = 0.02f;

        [Header("Skill Audio")]
        [SerializeField] private AudioClip _pullClip;
        [SerializeField] private AudioClip _eruptClip;

        public override void Initialize(SkillCastContext context)
        {
            // Bước 1: Khởi tạo xoáy nước, tự phát SFX hút xoáy và bắt đầu đếm trễ phun trào
            base.Initialize(context);
            PlaySkillSfx(_pullClip, 0.95f, 0.95f, 1.05f);
            StartCoroutine(GeyserRoutine());
        }

        private IEnumerator GeyserRoutine()
        {
            // Bước 1: Chờ khung vật lý kế tiếp để Trigger thu thập mục tiêu trong vùng
            yield return new WaitForFixedUpdate();

            // Bước 2: Từ khi bắt đầu đến _eruptionDelay, liên tục hút kẻ địch về trung tâm mỗi _pullInterval (0.25s)
            float triggerTime = Mathf.Clamp(_eruptionDelay, 0f, _duration);
            float pullStep = Mathf.Max(0.05f, _pullInterval);
            float elapsed = 0f;
            float nextPullTime = 0f;

            while (elapsed < triggerTime)
            {
                if (elapsed >= nextPullTime)
                {
                    PullTargetsToCenter(pullStep);
                    nextPullTime += pullStep;
                }

                elapsed += Time.deltaTime;
                yield return null;
            }

            // Bước 3: Đẩy lùi kẻ địch, gây sát thương và cộng Khiên theo % Máu tối đa cho nhân vật
            ExecuteEruption();

            // Bước 4: Chờ hết phần thời gian tồn tại còn lại của kỹ năng rồi trả về Pool
            float remainingTime = Mathf.Max(0f, _duration - triggerTime);
            if (remainingTime > 0f)
            {
                yield return new WaitForSeconds(remainingTime);
            }

            FinishAndReturnToPool();
        }

        private void PullTargetsToCenter(float pullDeltaTime)
        {
            // Bước 1: Hút toàn bộ mục tiêu còn sống trong phạm vi về tâm kỹ năng trên mặt phẳng XZ
            IReadOnlyList<IDamageable> targets = GetAliveTargetsInsideSnapshot();
            for (int i = 0; i < targets.Count; i++)
            {
                if (targets[i] is Component comp && comp.TryGetComponent<IStatusReceiver>(out var receiver))
                {
                    receiver.ApplyPull(Context.CenterXZ, _pullSpeed, pullDeltaTime);
                }
            }
        }

        private void ExecuteEruption()
        {
            int levelOffset = Mathf.Max(0, Context.CardCount - 1);
            float coeff = _baseDamageCoeff + levelOffset * _damageCoeffPerLevel;
            float shieldRatio = _baseShieldMaxHpRatio + levelOffset * _shieldMaxHpRatioPerLevel;

            // Bước 1: Cộng Khiên theo % Máu tối đa vào bể Khiên dùng chung của nhân vật và tự phát SFX phun trào
            PlaySkillSfx(_eruptClip, 1.1f, 0.95f, 1.05f);

            if (Context.PlayerHealth != null && shieldRatio > 0f)
            {
                Context.PlayerHealth.AddShield(Context.PlayerHealth.MaxHP * shieldRatio * Context.ScaleBonus);
            }

            // Bước 2: Gây sát thương và đẩy lùi các mục tiêu trong phạm vi ra xa tâm kỹ năng
            IReadOnlyList<IDamageable> targets = GetAliveTargetsInsideSnapshot();
            for (int i = 0; i < targets.Count; i++)
            {
                IDamageable target = targets[i];
                target.TakeDamage(CreateSkillDamagePayload(coeff));

                if (target is Component comp && comp.TryGetComponent<IStatusReceiver>(out var receiver))
                {
                    Vector3 targetPos = GetTargetWorldPosition(target, transform.position);
                    Vector3 outDir = targetPos - Context.CenterXZ;
                    outDir.y = 0f;
                    if (outDir.sqrMagnitude < 0.001f)
                    {
                        outDir = Vector3.forward;
                    }

                    receiver.ApplyKnockback(outDir.normalized, _knockbackForce);
                }
            }
        }
    }
}
