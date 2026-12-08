using Swiping.Combat;
using UnityEngine;

namespace Swiping.Enemies
{
    public class EnemyAttackRangeSensor : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private SphereCollider _rangeCollider;
        [SerializeField] private LayerMask _targetLayerMask;

        public IDamageable CurrentTargetDamageable { get; private set; }
        public Transform CurrentTargetTransform { get; private set; }
        public bool HasTargetInRange => CurrentTargetDamageable != null && !CurrentTargetDamageable.IsDead && CurrentTargetTransform != null;

        private void Awake()
        {
            // Bước 1: Kiểm tra SphereCollider Trigger bắt buộc từ Inspector
            if (_rangeCollider == null)
            {
                Debug.LogError($"[{nameof(EnemyAttackRangeSensor)}] Thiếu _rangeCollider trên {gameObject.name}. Hãy gán trong Inspector.", this);
                enabled = false;
                return;
            }

            if (!_rangeCollider.isTrigger)
            {
                Debug.LogWarning($"[{nameof(EnemyAttackRangeSensor)}] SphereCollider trên {gameObject.name} phải bật Is Trigger.", this);
            }
        }

        private void OnDisable()
        {
            // Bước 1: Xóa mục tiêu đang lưu khi quái bị tắt để trả về Pool
            CurrentTargetDamageable = null;
            CurrentTargetTransform = null;
        }

        private void OnTriggerEnter(Collider other)
        {
            // Bước 1: Lọc đúng Layer mục tiêu (Player) và kiểm tra IDamageable
            if ((_targetLayerMask.value & (1 << other.gameObject.layer)) == 0)
            {
                return;
            }

            if (other.TryGetComponent<IDamageable>(out var damageable) && !damageable.IsDead)
            {
                CurrentTargetDamageable = damageable;
                CurrentTargetTransform = other.transform;
            }
        }

        private void OnTriggerExit(Collider other)
        {
            // Bước 1: Xóa mục tiêu khi đối tượng rời khỏi vùng tầm đánh
            if (CurrentTargetTransform == other.transform)
            {
                CurrentTargetDamageable = null;
                CurrentTargetTransform = null;
            }
        }
    }
}
