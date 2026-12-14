using System.Collections;
using System.Collections.Generic;
using Swiping.Combat;
using UnityEngine;

namespace Swiping.Skills
{
    public class CrimsonConvergenceSkill : DrawSkillInstanceBase
    {
        [Header("Duration & Timing")]
        [SerializeField] private float _duration = 1.8f;
        [SerializeField] private float _initialDelay = 0.6f;
        [SerializeField] private float _tickInterval = 0.1f;
        [SerializeField] private int _maxHits = 10;

        [Header("Damage & Kill Heal Scaling")]
        [SerializeField] private float _baseDamageCoeff = 0.35f;
        [SerializeField] private float _damageCoeffPerLevel = 0.15f;
        [SerializeField] private float _killHealWindowSeconds = 1.0f;
        [SerializeField] [Range(0f, 1f)] private float _killHealMaxHpRatio = 0.01f;

        [Header("Skill Audio")]
        [SerializeField] private AudioClip _castClip;

        private readonly HashSet<IDamageable> _markedTargets = new HashSet<IDamageable>();
        private readonly Dictionary<IDamageable, float> _markExpireTimes = new Dictionary<IDamageable, float>();

        public override void Initialize(SkillCastContext context)
        {
            // Bước 1: Dọn sạch dấu ấn cũ (nếu có), tự phát SFX và bắt đầu chuỗi xích quang hội tụ
            ClearAllMarkedTargets();
            base.Initialize(context);
            PlaySkillSfx(_castClip, 1f, 0.95f, 1.05f);
            StartCoroutine(ConvergenceRoutine());
        }

        private void OnDisable()
        {
            // Bước 1: Đảm bảo hủy đăng ký toàn bộ sự kiện OnDeath nếu GameObject bị tắt đột ngột
            ClearAllMarkedTargets();
        }

        protected override void OnPrepareForPoolReturn()
        {
            // Bước 1: Giải phóng HashSet và hủy đăng ký OnDeath cho toàn bộ kẻ địch còn lại khi kết thúc kỹ năng
            ClearAllMarkedTargets();
        }

        private IEnumerator ConvergenceRoutine()
        {
            // Bước 1: Chờ khung vật lý kế tiếp để Trigger thu thập mục tiêu trong vùng
            yield return new WaitForFixedUpdate();

            int levelOffset = Mathf.Max(0, Context.CardCount - 1);
            float coeff = _baseDamageCoeff + levelOffset * _damageCoeffPerLevel;

            float elapsed = 0f;
            float nextHitTime = _initialDelay;
            int executedHits = 0;

            // Bước 2: Chạy vòng đời kỹ năng tới hết _duration, kích hoạt tối đa _maxHits lần
            while (elapsed < _duration)
            {
                if (executedHits < _maxHits && elapsed >= nextHitTime)
                {
                    ExecuteConvergenceHit(coeff);
                    executedHits++;
                    nextHitTime += _tickInterval;
                }

                elapsed += Time.deltaTime;
                yield return null;
            }

            // Bước 3: Hết thời gian tồn tại, kết thúc kỹ năng và trả về Pool (OnPrepareForPoolReturn sẽ giải phóng HashSet)
            FinishAndReturnToPool();
        }

        private void ExecuteConvergenceHit(float coeff)
        {
            // Bước 1: Gây sát thương cho mục tiêu trong phạm vi và gắn dấu ấn theo dõi tử vong trong _killHealWindowSeconds
            IReadOnlyList<IDamageable> targets = GetAliveTargetsInsideSnapshot();
            for (int i = 0; i < targets.Count; i++)
            {
                IDamageable target = targets[i];
                DamageResult result = target.TakeDamage(CreateSkillDamagePayload(coeff));
                if (result.FinalDamage <= 0f)
                {
                    continue;
                }

                // Bước 2: Nếu đòn đánh này trực tiếp tiêu diệt mục tiêu thì hồi máu ngay, ngược lại lưu HashSet và đăng ký OnDeath
                if (result.TargetKilled)
                {
                    HealPlayerByMaxHpRatio();
                    continue;
                }

                _markExpireTimes[target] = Time.time + _killHealWindowSeconds;
                if (_markedTargets.Add(target))
                {
                    target.OnDeath += HandleMarkedTargetDeath;
                }
            }
        }

        private void HandleMarkedTargetDeath(IDamageable deadTarget)
        {
            // Bước 1: Hủy đăng ký sự kiện OnDeath và gỡ khỏi HashSet ngay khi kích hoạt
            if (deadTarget == null)
            {
                return;
            }

            deadTarget.OnDeath -= HandleMarkedTargetDeath;
            _markedTargets.Remove(deadTarget);

            // Bước 2: Nếu mục tiêu chết trong khoảng thời gian hiệu lực (1s) thì hồi 1% Máu tối đa cho nhân vật
            if (_markExpireTimes.TryGetValue(deadTarget, out float expireTime))
            {
                _markExpireTimes.Remove(deadTarget);
                if (Time.time <= expireTime)
                {
                    HealPlayerByMaxHpRatio();
                }
            }
        }

        private void HealPlayerByMaxHpRatio()
        {
            // Bước 1: Hồi máu theo % Máu tối đa cho nhân vật
            if (Context.PlayerHealth != null && _killHealMaxHpRatio > 0f)
            {
                Context.PlayerHealth.Heal(Context.PlayerHealth.MaxHP * _killHealMaxHpRatio * Context.ScaleBonus);
            }
        }

        private void ClearAllMarkedTargets()
        {
            // Bước 1: Hủy đăng ký OnDeath cho toàn bộ mục tiêu còn lại trong HashSet rồi giải phóng bộ nhớ
            foreach (IDamageable target in _markedTargets)
            {
                if (target != null)
                {
                    target.OnDeath -= HandleMarkedTargetDeath;
                }
            }

            _markedTargets.Clear();
            _markExpireTimes.Clear();
        }
    }
}
