using System;
using System.Collections.Generic;
using Swiping.Combat;
using UnityEngine;

namespace Swiping.Enemies.Bosses
{
    public struct BossTriggerTarget
    {
        public Collider Collider;
        public IDamageable Damageable;
        public IStatusReceiver StatusReceiver;
        public Transform Transform;
    }

    public class BossTriggerZone : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private Collider _triggerCollider;
        [SerializeField] private LayerMask _targetLayerMask;

        private readonly Dictionary<Collider, BossTriggerTarget> _targetsInside = new Dictionary<Collider, BossTriggerTarget>();

        public bool HasTargetInRange
        {
            get
            {
                foreach (BossTriggerTarget entry in _targetsInside.Values)
                {
                    if (entry.Collider != null && entry.Damageable != null && !entry.Damageable.IsDead)
                    {
                        return true;
                    }
                }

                return false;
            }
        }

        public event Action<BossTriggerTarget> OnTargetEntered;

        private void Awake()
        {
            // Bước 1: Kiểm tra Collider Trigger bắt buộc từ Inspector
            if (_triggerCollider == null)
            {
                Debug.LogError($"[{nameof(BossTriggerZone)}] Thiếu _triggerCollider trên {gameObject.name}. Hãy gán trong Inspector.", this);
                enabled = false;
                return;
            }

            if (!_triggerCollider.isTrigger)
            {
                Debug.LogWarning($"[{nameof(BossTriggerZone)}] Collider trên {gameObject.name} phải bật Is Trigger.", this);
            }
        }

        private void OnDisable()
        {
            // Bước 1: Xóa danh sách mục tiêu đang lưu khi vùng va chạm bị tắt
            _targetsInside.Clear();
        }

        public void GetAliveTargetsSnapshot(List<BossTriggerTarget> output)
        {
            // Bước 1: Ghi nhận toàn bộ mục tiêu còn sống đang đứng trong vùng Trigger vào danh sách đầu ra
            output.Clear();
            foreach (BossTriggerTarget entry in _targetsInside.Values)
            {
                if (entry.Collider != null && entry.Damageable != null && !entry.Damageable.IsDead)
                {
                    output.Add(entry);
                }
            }
        }

        private void OnTriggerEnter(Collider other)
        {
            // Bước 1: Lọc đúng Layer mục tiêu (Player)
            if ((_targetLayerMask.value & (1 << other.gameObject.layer)) == 0)
            {
                return;
            }

            // Bước 2: Tìm IDamageable và IStatusReceiver trên đối tượng va chạm (hoặc cha gắn Rigidbody)
            IDamageable damageable = other.GetComponent<IDamageable>() ?? other.GetComponentInParent<IDamageable>();
            if (damageable == null || damageable.IsDead)
            {
                return;
            }

            IStatusReceiver statusReceiver = other.GetComponent<IStatusReceiver>() ?? other.GetComponentInParent<IStatusReceiver>();
            BossTriggerTarget entry = new BossTriggerTarget
            {
                Collider = other,
                Damageable = damageable,
                StatusReceiver = statusReceiver,
                Transform = other.transform
            };

            _targetsInside[other] = entry;
            OnTargetEntered?.Invoke(entry);
        }

        private void OnTriggerExit(Collider other)
        {
            // Bước 1: Loại bỏ đối tượng khi rời khỏi vùng Trigger
            _targetsInside.Remove(other);
        }
    }
}
