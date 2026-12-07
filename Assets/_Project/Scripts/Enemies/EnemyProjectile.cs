using Swiping.Combat;
using Swiping.Core;
using UnityEngine;

namespace Swiping.Enemies
{
    public class EnemyProjectile : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private Rigidbody _rb;
        [SerializeField] private SphereCollider _triggerCollider;

        [Header("Collision & Lifetime")]
        [SerializeField] private LayerMask _playerLayerMask;
        [SerializeField] private LayerMask _obstacleLayerMask;
        [SerializeField] private float _maxLifetime = 4f;

        private MatchStateController _matchStateController;
        private Vector3 _directionXZ;
        private float _speed;
        private float _rawDamage;
        private int _attackerLevel;
        private float _elapsedLifetime;
        private bool _isInitialized;

        private void Awake()
        {
            // Bước 1: Kiểm tra Rigidbody và SphereCollider Trigger bắt buộc từ Inspector
            if (_rb == null || _triggerCollider == null)
            {
                Debug.LogError($"[{nameof(EnemyProjectile)}] Thiếu _rb hoặc _triggerCollider trên {gameObject.name}. Hãy gán trong Inspector.", this);
                enabled = false;
                return;
            }

            if (_rb.useGravity)
            {
                Debug.LogWarning($"[{nameof(EnemyProjectile)}] Use Gravity trên Rigidbody của {gameObject.name} nên tắt để đạn bay thẳng trên mặt phẳng XZ.", this);
            }

            if (!_triggerCollider.isTrigger)
            {
                Debug.LogWarning($"[{nameof(EnemyProjectile)}] SphereCollider trên {gameObject.name} phải bật Is Trigger.", this);
            }
        }

        public void Initialize(
            Vector3 directionXZ,
            float speed,
            float rawDamage,
            int attackerLevel,
            MatchStateController matchStateController)
        {
            // Bước 1: Khởi tạo hướng bay thẳng, vận tốc và thông số sát thương của viên đạn
            _directionXZ = new Vector3(directionXZ.x, 0f, directionXZ.z).normalized;
            if (_directionXZ.sqrMagnitude < 0.001f)
            {
                _directionXZ = Vector3.forward;
            }

            _speed = speed;
            _rawDamage = rawDamage;
            _attackerLevel = attackerLevel;
            _matchStateController = matchStateController;
            _elapsedLifetime = 0f;
            _isInitialized = true;
        }

        private void Update()
        {
            // Bước 1: Chỉ đếm thời gian tồn tại của viên đạn khi trận đấu đang ở trạng thái Playing
            if (!_isInitialized || _matchStateController == null || _matchStateController.CurrentState != MatchState.Playing)
            {
                return;
            }

            _elapsedLifetime += Time.deltaTime;
            if (_elapsedLifetime >= _maxLifetime)
            {
                Destroy(gameObject);
            }
        }

        private void FixedUpdate()
        {
            // Bước 1: Đạn bay thẳng đều trên mặt phẳng XZ khi Playing; đứng yên khi tạm dừng
            if (!_isInitialized || _matchStateController == null || _matchStateController.CurrentState != MatchState.Playing)
            {
                _rb.linearVelocity = Vector3.zero;
                return;
            }

            _rb.linearVelocity = _directionXZ * _speed;
        }

        private void OnTriggerEnter(Collider other)
        {
            if (!_isInitialized)
            {
                return;
            }

            int otherLayerBit = 1 << other.gameObject.layer;

            // Bước 1: Nếu chạm vật cản (Obstacle) thì hủy đạn ngay
            if ((_obstacleLayerMask.value & otherLayerBit) != 0)
            {
                Destroy(gameObject);
                return;
            }

            // Bước 2: Nếu chạm Player (IDamageable) thì gây sát thương Damage_taken và hủy đạn
            if ((_playerLayerMask.value & otherLayerBit) != 0 && other.TryGetComponent<IDamageable>(out var target) && !target.IsDead)
            {
                DamagePayload payload = new DamagePayload
                {
                    RawDamage = _rawDamage,
                    AttackerLevel = _attackerLevel,
                    IsCritical = false,
                    ArmorPenetrationRatio = 0f
                };
                target.TakeDamage(payload);
                Destroy(gameObject);
            }
        }
    }
}
