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

        [Header("Lifetime")]
        [SerializeField] private float _maxLifetime = 4f;

        private MatchStateController _matchStateController;
        private Vector3 _directionXZ;
        private float _speed;
        private float _rawDamage;
        private int _attackerLevel;
        private float _elapsedLifetime;
        private bool _isInitialized;
        private Transform _homingTarget;
        private float _homingTurnSpeedDeg;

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
            MatchStateController matchStateController,
            Transform homingTarget = null,
            float homingTurnSpeedDeg = 0f)
        {
            // Bước 1: Khởi tạo hướng bay thẳng, vận tốc, thông số sát thương và mục tiêu bám nhẹ (nếu có)
            _directionXZ = new Vector3(directionXZ.x, 0f, directionXZ.z).normalized;
            if (_directionXZ.sqrMagnitude < 0.001f)
            {
                _directionXZ = Vector3.forward;
            }

            _speed = speed;
            _rawDamage = rawDamage;
            _attackerLevel = attackerLevel;
            _matchStateController = matchStateController;
            _homingTarget = homingTarget;
            _homingTurnSpeedDeg = Mathf.Max(0f, homingTurnSpeedDeg);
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

            // Bước 2: Nếu bật bám mục tiêu nhẹ thì xoay dần hướng bay trên mặt phẳng XZ về phía mục tiêu
            if (_homingTarget != null && _homingTurnSpeedDeg > 0f)
            {
                Vector3 toTargetXZ = _homingTarget.position - transform.position;
                toTargetXZ.y = 0f;
                if (toTargetXZ.sqrMagnitude > 0.001f)
                {
                    float maxRadiansDelta = _homingTurnSpeedDeg * Mathf.Deg2Rad * Time.fixedDeltaTime;
                    _directionXZ = Vector3.RotateTowards(_directionXZ, toTargetXZ.normalized, maxRadiansDelta, 0f).normalized;
                }
            }

            _rb.linearVelocity = _directionXZ * _speed;
        }

        private void OnTriggerEnter(Collider other)
        {
            if (!_isInitialized)
            {
                return;
            }

            // Bước 1: Lọc Layer (Player | Obstacle) đã được cấu hình sẵn trên Collider (Include/Exclude Layers)
            // Nếu chạm mục tiêu nhận sát thương (IDamageable) thì gây sát thương Damage_taken rồi hủy đạn
            if (other.TryGetComponent<IDamageable>(out var target) && !target.IsDead)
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
                return;
            }

            // Bước 2: Đối tượng còn lại lọt qua Include Layers của Collider là vật cản (Obstacle) -> hủy đạn ngay
            Destroy(gameObject);
        }
    }
}
