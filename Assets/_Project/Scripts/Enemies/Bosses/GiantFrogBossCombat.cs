using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace Swiping.Enemies.Bosses
{
    public class GiantFrogBossCombat : BossCombatBase
    {
        private enum FrogState
        {
            Chasing,
            Charging,
            Attacking,
            Recovering
        }

        [Header("GiantFrog References")]
        [SerializeField] private NavMeshAgent _navAgent;
        [SerializeField] private SpriteRenderer _visualSpriteRenderer;
        [SerializeField] private BossTriggerZone _attackTriggerZone;
        [SerializeField] private BossTriggerZone _roarDamageZone;
        [SerializeField] private GameObject _roarEffectObject;

        [Header("Movement Settings")]
        [SerializeField] private float _repathInterval = 0.35f;

        [Header("Charge & Roar Attack Settings")]
        [SerializeField] private float _attackCooldown = 3.5f;
        [SerializeField] private float _chargeDuration = 1.2f;
        [SerializeField] private float _attackDuration = 0.55f;
        [SerializeField] private float _postAttackIdleDuration = 0.6f;
        [SerializeField] private float _roarDamageMultiplier = 1.6f;
        [SerializeField] [Range(0f, 0.9f)] private float _slowRatio = 0.45f;
        [SerializeField] private float _slowDuration = 2.5f;

        [Header("Animator Parameters")]
        [SerializeField] private string _isMovingBoolName = "IsMoving";
        [SerializeField] private string _isChargingBoolName = "IsCharging";
        [SerializeField] private string _attackTriggerName = "Attack";

        [Header("GiantFrog Audio")]
        [SerializeField] private AudioClip _chargeClip;
        [SerializeField] private AudioClip[] _roarClips;

        private readonly List<BossTriggerTarget> _hitSnapshot = new List<BossTriggerTarget>();

        private FrogState _state;
        private float _stateTimer;
        private float _cooldownTimer;
        private float _repathTimer;
        private Vector3 _moveDirXZ;

        protected override void Awake()
        {
            base.Awake();
            if (!enabled)
            {
                return;
            }

            // Bước 1: Kiểm tra các tham chiếu riêng của GiantFrog từ Inspector
            if (_navAgent == null || _visualSpriteRenderer == null || _attackTriggerZone == null
                || _roarDamageZone == null || _animator == null)
            {
                Debug.LogError($"[{nameof(GiantFrogBossCombat)}] Thiếu tham chiếu (_navAgent, _visualSpriteRenderer, _attackTriggerZone, _roarDamageZone hoặc _animator) trên {gameObject.name}. Hãy gán trong Inspector.", this);
                enabled = false;
                return;
            }

            // Bước 2: Tách điều khiển vị trí/xoay khỏi NavMeshAgent để Rigidbody kiểm soát trên XZ
            _navAgent.updatePosition = false;
            _navAgent.updateRotation = false;
        }

        protected override void OnEnable()
        {
            base.OnEnable();

            // Bước 1: Khởi tạo trạng thái truy đuổi ban đầu
            _state = FrogState.Chasing;
            _stateTimer = 0f;
            _cooldownTimer = 0.5f;
            _repathTimer = 0f;
            _moveDirXZ = Vector3.zero;

            if (_navAgent != null && _navAgent.enabled && _navAgent.isOnNavMesh)
            {
                _navAgent.Warp(transform.position);
            }

            if (_roarEffectObject != null)
            {
                _roarEffectObject.SetActive(false);
            }
        }

        private void Update()
        {
            // Bước 1: Đồng bộ vị trí thực tế của Rigidbody vào NavMeshAgent
            if (_navAgent.enabled && _navAgent.isOnNavMesh)
            {
                _navAgent.nextPosition = transform.position;
            }

            if (!IsCombatActive)
            {
                _moveDirXZ = Vector3.zero;
                SyncAnimatorFlags(isMoving: false, isCharging: false);
                return;
            }

            if (_cooldownTimer > 0f)
            {
                _cooldownTimer = Mathf.Max(0f, _cooldownTimer - Time.deltaTime);
            }

            // Bước 2: Điều phối máy trạng thái Chasing -> Charging -> Attacking -> Recovering
            switch (_state)
            {
                case FrogState.Chasing:
                    UpdateChasingState();
                    break;
                case FrogState.Charging:
                    UpdateChargingState();
                    break;
                case FrogState.Attacking:
                    UpdateAttackingState();
                    break;
                case FrogState.Recovering:
                    UpdateRecoveringState();
                    break;
            }
        }

        private void FixedUpdate()
        {
            // Bước 1: Áp dụng vận tốc lên Rigidbody trên mặt phẳng XZ
            if (!IsCombatActive)
            {
                StopRigidbodyVelocity();
                return;
            }

            Vector3 kb = _enemyController.KnockbackVelocity;
            if (kb.sqrMagnitude > 0.05f)
            {
                _rb.linearVelocity = new Vector3(kb.x, 0f, kb.z);
                return;
            }

            if (_state == FrogState.Chasing && _moveDirXZ.sqrMagnitude > 0.001f && !_enemyController.IsStunned)
            {
                float speed = _enemyController.MoveSpeed * 0.01f * (1f - _enemyController.SlowRatio);
                _rb.linearVelocity = _moveDirXZ * speed;
            }
            else
            {
                _rb.linearVelocity = Vector3.zero;
            }
        }

        private void UpdateChasingState()
        {
            // Bước 1: Nếu bị choáng thì tạm đứng yên
            if (_enemyController.IsStunned)
            {
                _moveDirXZ = Vector3.zero;
                SyncAnimatorFlags(isMoving: false, isCharging: false);
                return;
            }

            // Bước 2: Nếu mục tiêu vào tầm kích hoạt và hết cooldown thì dừng lại bắt đầu Charge
            if (_attackTriggerZone.HasTargetInRange && _cooldownTimer <= 0f)
            {
                StartCharging();
                return;
            }

            // Bước 3: Tính hướng tiếp cận qua NavMesh và lật trái/phải theo trục X (asset Jump gốc hướng trái)
            Transform target = _enemyController.TargetTransform;
            Vector3 directXZ = target.position - transform.position;
            directXZ.y = 0f;

            Vector3 resolvedDir = ResolveMoveDirectionXZ(target.position, directXZ);
            if (resolvedDir.sqrMagnitude > 0.001f)
            {
                _moveDirXZ = resolvedDir.normalized;
                UpdateFacingLeftRight(_moveDirXZ.x);
                SyncAnimatorFlags(isMoving: true, isCharging: false);
            }
            else
            {
                _moveDirXZ = Vector3.zero;
                SyncAnimatorFlags(isMoving: false, isCharging: false);
            }
        }

        private void StartCharging()
        {
            // Bước 1: Dừng di chuyển, quay mặt trái/phải về phía mục tiêu và phát animation Charge
            _state = FrogState.Charging;
            _stateTimer = Mathf.Max(0.1f, _chargeDuration);
            _moveDirXZ = Vector3.zero;
            _enemyController.SetAttacking(true);

            Vector3 toTarget = _enemyController.TargetTransform.position - transform.position;
            UpdateFacingLeftRight(toTarget.x);
            SyncAnimatorFlags(isMoving: false, isCharging: true);

            PlayBossSfx(_chargeClip, 0.95f, 0.95f, 1.05f, 0.2f);
        }

        private void UpdateChargingState()
        {
            // Bước 1: Chờ hết thời gian vận sức Charge rồi tung tiếng kêu Attack
            _stateTimer -= Time.deltaTime;
            if (_stateTimer <= 0f)
            {
                ExecuteRoarAttack();
            }
        }

        private void ExecuteRoarAttack()
        {
            // Bước 1: Chuyển sang trạng thái Attack và kích hoạt animation tiếng kêu lớn
            _state = FrogState.Attacking;
            _stateTimer = Mathf.Max(0.1f, _attackDuration);
            SyncAnimatorFlags(isMoving: false, isCharging: false);
            _animator.SetTrigger(_attackTriggerName);

            // Bước 2: Phát tiếng ếch gầm và bật Effect kỹ năng (Effect sẽ tự SetActive(false) sau thời lượng cấu hình)
            PlayRandomBossSfx(_roarClips, 1.1f, 0.78f, 0.86f, 0.2f);

            if (_roarEffectObject != null)
            {
                _roarEffectObject.SetActive(false);
                _roarEffectObject.SetActive(true);
            }

            // Bước 3: Gây sát thương diện rộng và Làm chậm cho toàn bộ mục tiêu trong RoarDamageZone
            _roarDamageZone.GetAliveTargetsSnapshot(_hitSnapshot);
            for (int i = 0; i < _hitSnapshot.Count; i++)
            {
                BossTriggerTarget target = _hitSnapshot[i];
                target.Damageable.TakeDamage(CreateBossDamagePayload(_roarDamageMultiplier));
                if (target.StatusReceiver != null && _slowRatio > 0f && _slowDuration > 0f)
                {
                    target.StatusReceiver.ApplySlow(_slowRatio, _slowDuration);
                }
            }
        }

        private void UpdateAttackingState()
        {
            _stateTimer -= Time.deltaTime;
            if (_stateTimer <= 0f)
            {
                _state = FrogState.Recovering;
                _stateTimer = Mathf.Max(0f, _postAttackIdleDuration);
                _cooldownTimer = Mathf.Max(0.5f, _attackCooldown);
                _enemyController.SetAttacking(false);
            }
        }

        private void UpdateRecoveringState()
        {
            SyncAnimatorFlags(isMoving: false, isCharging: false);
            _stateTimer -= Time.deltaTime;
            if (_stateTimer <= 0f)
            {
                _state = FrogState.Chasing;
            }
        }

        private Vector3 ResolveMoveDirectionXZ(Vector3 targetPosition, Vector3 directXZ)
        {
            if (_navAgent.enabled && _navAgent.isOnNavMesh)
            {
                _repathTimer -= Time.deltaTime;
                if (_repathTimer <= 0f)
                {
                    _repathTimer = Mathf.Max(0.05f, _repathInterval);
                    _navAgent.SetDestination(targetPosition);
                }

                if (_navAgent.hasPath && !_navAgent.pathPending)
                {
                    Vector3 toSteering = _navAgent.steeringTarget - transform.position;
                    toSteering.y = 0f;
                    if (toSteering.sqrMagnitude > 0.001f)
                    {
                        return toSteering;
                    }
                }
            }

            return directXZ.sqrMagnitude > 0.01f ? directXZ : Vector3.zero;
        }

        private void UpdateFacingLeftRight(float dirX)
        {
            // Bước 1: Asset Jump gốc quay sang trái -> lật flipX = true khi di chuyển sang phải
            if (Mathf.Abs(dirX) > 0.02f)
            {
                _visualSpriteRenderer.flipX = dirX > 0f;
            }
        }

        private void SyncAnimatorFlags(bool isMoving, bool isCharging)
        {
            _animator.SetBool(_isMovingBoolName, isMoving);
            _animator.SetBool(_isChargingBoolName, isCharging);
        }
    }
}
