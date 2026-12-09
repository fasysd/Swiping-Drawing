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

        [Header("Damage, Knockback & Shield Scaling")]
        [SerializeField] private float _baseDamageCoeff = 1.50f;
        [SerializeField] private float _damageCoeffPerLevel = 0.20f;
        [SerializeField] private float _knockbackForce = 7.0f;
        [SerializeField] private float _baseShieldMaxHpRatio = 0.10f;
        [SerializeField] private float _shieldMaxHpRatioPerLevel = 0.02f;

        public override void Initialize(SkillCastContext context)
        {
            // Bước 1: Khởi tạo xoáy nước và bắt đầu đếm trễ phun trào
            base.Initialize(context);
            StartCoroutine(GeyserRoutine());
        }

        private IEnumerator GeyserRoutine()
        {
            // Bước 1: Đợi đủ thời gian trễ _eruptionDelay trước khi kích hoạt phun trào
            float triggerTime = Mathf.Clamp(_eruptionDelay, 0f, _duration);
            if (triggerTime > 0f)
            {
                yield return new WaitForSeconds(triggerTime);
            }

            // Bước 2: Đẩy lùi kẻ địch, gây sát thương và cộng Khiên theo % Máu tối đa cho nhân vật
            ExecuteEruption();

            // Bước 3: Chờ hết phần thời gian tồn tại còn lại của kỹ năng rồi trả về Pool
            float remainingTime = Mathf.Max(0f, _duration - triggerTime);
            if (remainingTime > 0f)
            {
                yield return new WaitForSeconds(remainingTime);
            }

            FinishAndReturnToPool();
        }

        private void ExecuteEruption()
        {
            int levelOffset = Mathf.Max(0, Context.CardCount - 1);
            float coeff = _baseDamageCoeff + levelOffset * _damageCoeffPerLevel;
            float shieldRatio = _baseShieldMaxHpRatio + levelOffset * _shieldMaxHpRatioPerLevel;

            // Bước 1: Cộng Khiên theo % Máu tối đa vào bể Khiên dùng chung của nhân vật
            if (Context.PlayerHealth != null && shieldRatio > 0f)
            {
                Context.PlayerHealth.AddShield(Context.PlayerHealth.MaxHP * shieldRatio);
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
