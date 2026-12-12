using Swiping.Combat;
using Swiping.Core;
using UnityEngine;

namespace Swiping.Enemies.Bosses
{
    public abstract class BossCombatBase : MonoBehaviour
    {
        [Header("Base Boss References")]
        [SerializeField] protected EnemyController _enemyController;
        [SerializeField] protected Rigidbody _rb;
        [SerializeField] protected Animator _animator;

        [Header("Base Boss Animation")]
        [SerializeField] private string _hitTriggerName = "Hit";

        protected bool IsCombatActive
        {
            get
            {
                MatchStateController matchState = _enemyController != null ? _enemyController.MatchStateController : null;
                return matchState != null
                    && matchState.CurrentState == MatchState.Playing
                    && !_enemyController.IsDead
                    && _enemyController.TargetTransform != null;
            }
        }

        protected virtual void Awake()
        {
            // Bước 1: Kiểm tra các tham chiếu cốt lõi của Boss từ Inspector
            if (_enemyController == null || _rb == null)
            {
                Debug.LogError($"[{GetType().Name}] Thiếu _enemyController hoặc _rb trên {gameObject.name}. Hãy gán trong Inspector.", this);
                enabled = false;
                return;
            }

            if (_rb.useGravity)
            {
                Debug.LogWarning($"[{GetType().Name}] Use Gravity trên Rigidbody của {gameObject.name} nên tắt cho game Top-Down XZ.", this);
            }
        }

        protected virtual void OnEnable()
        {
            // Bước 1: Đăng ký sự kiện nhận sát thương để kích hoạt animation Hit nếu Boss có Animator
            if (_enemyController != null)
            {
                _enemyController.OnDamaged += HandleBossDamaged;
            }
        }

        protected virtual void OnDisable()
        {
            // Bước 1: Hủy đăng ký sự kiện nhận sát thương khi tắt Boss
            if (_enemyController != null)
            {
                _enemyController.OnDamaged -= HandleBossDamaged;
            }
        }

        protected DamagePayload CreateBossDamagePayload(float damageMultiplier)
        {
            // Bước 1: Tạo gói sát thương dựa trên CurrentATK và cấp độ hiện tại của Boss
            return new DamagePayload
            {
                RawDamage = _enemyController.CurrentATK * Mathf.Max(0f, damageMultiplier),
                AttackerLevel = _enemyController.CurrentLevel,
                ArmorPenetrationRatio = 0f,
                IsCritical = false
            };
        }

        protected void StopRigidbodyVelocity()
        {
            if (_rb != null)
            {
                _rb.linearVelocity = Vector3.zero;
            }
        }

        protected virtual void HandleBossDamaged(DamageResult result)
        {
            // Bước 1: Kích hoạt Trigger Hit trên Animator khi Boss còn sống và có cấu hình tên Trigger
            if (_animator != null && !string.IsNullOrEmpty(_hitTriggerName) && !result.TargetKilled)
            {
                _animator.SetTrigger(_hitTriggerName);
            }
        }
    }
}
