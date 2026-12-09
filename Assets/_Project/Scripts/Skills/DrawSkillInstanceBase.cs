using System;
using System.Collections.Generic;
using Swiping.Combat;
using UnityEngine;

namespace Swiping.Skills
{
    public abstract class DrawSkillInstanceBase : MonoBehaviour
    {
        [Header("Base References")]
        [SerializeField] private SphereCollider _triggerCollider;

        protected SkillCastContext Context { get; private set; }
        protected bool IsInitialized { get; private set; }

        // Theo dõi số lượng collider con đang chạm vào mỗi mục tiêu để hỗ trợ cả collider đơn lẫn compound collider
        private readonly Dictionary<IDamageable, int> _insideTargetCounts = new Dictionary<IDamageable, int>();
        private readonly List<IDamageable> _targetSnapshot = new List<IDamageable>();

        public event Action<DrawSkillInstanceBase> OnSkillFinished;

        protected virtual void Awake()
        {
            // Bước 1: Kiểm tra SphereCollider bắt buộc từ Inspector
            if (_triggerCollider == null)
            {
                Debug.LogError($"[{nameof(DrawSkillInstanceBase)}] Thiếu tham chiếu _triggerCollider trên {gameObject.name}. Hãy gán SphereCollider trong Inspector.", this);
                enabled = false;
                return;
            }

            if (!_triggerCollider.isTrigger)
            {
                Debug.LogWarning($"[{nameof(DrawSkillInstanceBase)}] SphereCollider trên {gameObject.name} phải bật Is Trigger.", this);
            }
        }

        public virtual void Initialize(SkillCastContext context)
        {
            // Bước 1: Đặt lại bộ đệm mục tiêu, lưu ngữ cảnh thi triển và đặt kích thước tổng thể theo ClampedWorldSize
            _insideTargetCounts.Clear();
            _targetSnapshot.Clear();
            Context = context;
            IsInitialized = true;
            transform.position = new Vector3(context.CenterXZ.x, 0f, context.CenterXZ.z);
            transform.localScale = new Vector3(context.ClampedWorldSize, context.ClampedWorldSize, context.ClampedWorldSize);
        }

        protected virtual void OnTriggerEnter(Collider other)
        {
            // Bước 1: Ghi nhận mục tiêu bước vào vùng ảnh hưởng
            TrackTriggerEnter(other);
        }

        protected virtual void OnTriggerExit(Collider other)
        {
            // Bước 1: Loại bỏ mục tiêu rời khỏi vùng ảnh hưởng
            TrackTriggerExit(other);
        }

        protected void FinishAndReturnToPool()
        {
            // Bước 1: Cho phép lớp con giải phóng tài nguyên/sự kiện riêng trước khi trả về Pool
            OnPrepareForPoolReturn();

            // Bước 2: Dừng coroutine, xóa danh sách mục tiêu và đặt lại trạng thái
            StopAllCoroutines();
            _insideTargetCounts.Clear();
            _targetSnapshot.Clear();
            IsInitialized = false;

            // Bước 3: Báo cho DrawSkillExecutor thu hồi instance về Pool
            OnSkillFinished?.Invoke(this);
        }

        protected virtual void OnPrepareForPoolReturn()
        {
        }

        protected void TrackTriggerEnter(Collider other)
        {
            // Bước 1: Kiểm tra đối tượng có cài đặt IDamageable không
            if (!other.TryGetComponent<IDamageable>(out var target))
            {
                return;
            }

            // Bước 2: Tăng bộ đếm chạm cho mục tiêu
            if (_insideTargetCounts.TryGetValue(target, out int count))
            {
                _insideTargetCounts[target] = count + 1;
            }
            else
            {
                _insideTargetCounts[target] = 1;
            }
        }

        protected void TrackTriggerExit(Collider other)
        {
            // Bước 1: Giảm bộ đếm chạm khi mục tiêu rời khỏi một trigger collider
            if (!other.TryGetComponent<IDamageable>(out var target))
            {
                return;
            }

            if (_insideTargetCounts.TryGetValue(target, out int count))
            {
                if (count <= 1)
                {
                    _insideTargetCounts.Remove(target);
                }
                else
                {
                    _insideTargetCounts[target] = count - 1;
                }
            }
        }

        protected IReadOnlyList<IDamageable> GetAliveTargetsInsideSnapshot()
        {
            // Bước 1: Gom danh sách mục tiêu còn sống đang nằm trong vùng ảnh hưởng để duyệt an toàn
            _targetSnapshot.Clear();
            foreach (KeyValuePair<IDamageable, int> pair in _insideTargetCounts)
            {
                if (pair.Key != null && !pair.Key.IsDead)
                {
                    _targetSnapshot.Add(pair.Key);
                }
            }

            return _targetSnapshot;
        }

        protected DamagePayload CreateSkillDamagePayload(float skillCoeff, float extraCritChance = 0f, float armorPenRatio = 0f)
        {
            // Bước 1: Tung xác suất chí mạng (cộng thêm tỉ lệ chí mạng riêng của kỹ năng nếu có)
            float totalCritChance = Mathf.Clamp01(Context.PlayerStats.CritChance + extraCritChance);
            bool isCrit = UnityEngine.Random.value < totalCritChance;
            float critMultiplier = isCrit ? Context.PlayerStats.CritDamage : 1f;

            // Bước 2: Tính RawDamage = ATK * Skill_Power * Skill_Coeff * Scale_Bonus * Crit_Multiplier
            float rawDamage = Context.PlayerStats.ATK
                              * Context.PlayerStats.SkillPower
                              * skillCoeff
                              * Context.ScaleBonus
                              * critMultiplier;

            return new DamagePayload
            {
                RawDamage = rawDamage,
                AttackerLevel = Context.AttackerLevel,
                IsCritical = isCrit,
                ArmorPenetrationRatio = Mathf.Clamp01(armorPenRatio)
            };
        }

        protected static Vector3 GetTargetWorldPosition(IDamageable target, Vector3 fallback)
        {
            // Bước 1: Lấy vị trí Transform của mục tiêu nếu là MonoBehaviour
            if (target is Component component && component != null)
            {
                return component.transform.position;
            }

            return fallback;
        }
    }
}
