using System;
using System.Collections.Generic;
using Swiping.Combat;
using UnityEngine;

namespace Swiping.Skills.Slash
{
    public class SlashSkillSubHitbox : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private Collider _triggerCollider;
        [SerializeField] private Rigidbody _rb;

        private readonly Dictionary<IDamageable, int> _insideTargetCounts = new Dictionary<IDamageable, int>();
        private readonly List<IDamageable> _flushBuffer = new List<IDamageable>();

        public event Action<SlashSkillSubHitbox, IDamageable, Collider> OnTargetEntered;
        public event Action<SlashSkillSubHitbox, IDamageable, Collider> OnTargetExited;

        private void Awake()
        {
            // Bước 1: Kiểm tra các tham chiếu bắt buộc từ Inspector
            if (_triggerCollider == null || _rb == null)
            {
                Debug.LogError($"[{nameof(SlashSkillSubHitbox)}] Thiếu _triggerCollider hoặc _rb trên {gameObject.name}. Hãy gán đầy đủ trong Inspector.", this);
                enabled = false;
                return;
            }

            // Bước 2: Cảnh báo nếu cấu hình Collider/Rigidbody chưa đúng chuẩn Trigger 3D trên mặt phẳng XZ
            if (!_triggerCollider.isTrigger)
            {
                Debug.LogWarning($"[{nameof(SlashSkillSubHitbox)}] Collider trên {gameObject.name} phải bật Is Trigger.", this);
            }

            if (!_rb.isKinematic || _rb.useGravity)
            {
                Debug.LogWarning($"[{nameof(SlashSkillSubHitbox)}] Rigidbody trên {gameObject.name} nên bật Is Kinematic và tắt Use Gravity.", this);
            }
        }

        private void OnTriggerEnter(Collider other)
        {
            // Bước 1: Kiểm tra đối tượng có cài đặt IDamageable hay không
            if (!other.TryGetComponent<IDamageable>(out var target))
            {
                return;
            }

            // Bước 2: Tăng bộ đếm chạm và chỉ phát sự kiện Entered ở lần chạm đầu tiên
            if (_insideTargetCounts.TryGetValue(target, out int count))
            {
                _insideTargetCounts[target] = count + 1;
            }
            else
            {
                _insideTargetCounts[target] = 1;
                OnTargetEntered?.Invoke(this, target, other);
            }
        }

        private void OnTriggerExit(Collider other)
        {
            // Bước 1: Kiểm tra đối tượng có cài đặt IDamageable hay không
            if (!other.TryGetComponent<IDamageable>(out var target))
            {
                return;
            }

            // Bước 2: Giảm bộ đếm chạm và chỉ phát sự kiện Exited khi đối tượng rời hoàn toàn
            if (_insideTargetCounts.TryGetValue(target, out int count))
            {
                if (count <= 1)
                {
                    _insideTargetCounts.Remove(target);
                    OnTargetExited?.Invoke(this, target, other);
                }
                else
                {
                    _insideTargetCounts[target] = count - 1;
                }
            }
        }

        public void GetAliveTargetsSnapshot(List<IDamageable> results, IDamageable ignoreTarget = null)
        {
            // Bước 1: Gom danh sách mục tiêu còn sống đang nằm trong vùng va chạm
            results.Clear();
            foreach (KeyValuePair<IDamageable, int> pair in _insideTargetCounts)
            {
                IDamageable target = pair.Key;
                if (target != null && !target.IsDead && !ReferenceEquals(target, ignoreTarget))
                {
                    results.Add(target);
                }
            }
        }

        public void DeactivateAndFlush()
        {
            // Bước 1: Chủ động báo rời vùng cho toàn bộ mục tiêu đang bên trong trước khi tắt GameObject trả về Pool
            if (_insideTargetCounts.Count > 0)
            {
                _flushBuffer.Clear();
                foreach (KeyValuePair<IDamageable, int> pair in _insideTargetCounts)
                {
                    _flushBuffer.Add(pair.Key);
                }

                _insideTargetCounts.Clear();
                for (int i = 0; i < _flushBuffer.Count; i++)
                {
                    OnTargetExited?.Invoke(this, _flushBuffer[i], null);
                }

                _flushBuffer.Clear();
            }

            // Bước 2: Tắt GameObject để sẵn sàng tái sử dụng trong Pool
            gameObject.SetActive(false);
        }
    }
}
