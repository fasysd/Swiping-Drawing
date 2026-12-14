using System.Collections.Generic;
using Swiping.Audio;
using Swiping.Combat;
using Swiping.Core;
using UnityEngine;
using UnityEngine.AI;

namespace Swiping.Enemies.Bosses
{
    public abstract class BossCombatBase : MonoBehaviour
    {
        [Header("Base Boss References")]
        [SerializeField] protected EnemyController _enemyController;
        [SerializeField] protected Rigidbody _rb;
        [SerializeField] protected Animator _animator;

        [Header("Base Boss Audio")]
        [SerializeField] protected AudioSource _audioSource;
        [SerializeField] [Range(0f, 1f)] protected float _sfxVolume = 0.9f;

        [Header("Base Boss Animation")]
        [SerializeField] private string _hitTriggerName = "Hit";
        [SerializeField] private float _hitAnimCooldown = 0.6f;

        private readonly Dictionary<AudioClip, float> _lastPlayedSfxTimes = new Dictionary<AudioClip, float>();
        private float _lastHitAnimTime = float.NegativeInfinity;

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
            // Bước 1: Kiểm tra các tham chiếu cốt lõi và AudioSource của Boss từ Inspector
            if (_enemyController == null || _rb == null || _audioSource == null)
            {
                Debug.LogError($"[{GetType().Name}] Thiếu _enemyController, _rb hoặc _audioSource trên {gameObject.name}. Hãy gán đầy đủ trong Inspector.", this);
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
            // Bước 1: Đặt lại bộ đếm giãn cách Hit và đăng ký sự kiện nhận sát thương
            _lastHitAnimTime = float.NegativeInfinity;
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

        protected void ConfigureBossNavAgent(NavMeshAgent navAgent)
        {
            // Bước 1: Tách quyền di chuyển và xoay khỏi NavMeshAgent để Rigidbody và Sprite 2.5D tự kiểm soát giống Monster
            if (navAgent == null)
            {
                return;
            }

            navAgent.updatePosition = false;
            navAgent.updateRotation = false;
            navAgent.autoBraking = false;
        }

        protected void SyncNavAgentTransform(NavMeshAgent navAgent)
        {
            // Bước 1: Đồng bộ vị trí thực tế của Rigidbody vào NavMeshAgent tránh lệch khỏi lưới tìm đường
            if (navAgent != null && navAgent.enabled && navAgent.isOnNavMesh)
            {
                navAgent.nextPosition = transform.position;
            }
        }

        protected Vector3 ResolveNavMeshMoveDirectionXZ(
            NavMeshAgent navAgent,
            Vector3 targetPosition,
            Vector3 directXZ,
            ref float repathTimer,
            float repathInterval)
        {
            // Bước 1: Nếu NavMeshAgent đang bật và nằm trên NavMesh thì tính đường né vật cản theo chu kỳ
            if (navAgent != null && navAgent.enabled && navAgent.isOnNavMesh)
            {
                repathTimer -= Time.deltaTime;
                if (repathTimer <= 0f)
                {
                    repathTimer = Mathf.Max(0.05f, repathInterval);
                    navAgent.SetDestination(targetPosition);
                }

                if (navAgent.hasPath && !navAgent.pathPending)
                {
                    Vector3 toSteering = navAgent.steeringTarget - transform.position;
                    toSteering.y = 0f;
                    if (toSteering.sqrMagnitude > 0.001f)
                    {
                        return toSteering;
                    }
                }
            }
            else if (NavMesh.SamplePosition(transform.position, out NavMeshHit nearestHit, 3f, NavMesh.AllAreas))
            {
                // Bước 2: Nếu Boss bị đẩy lệch khỏi NavMesh (do va chạm/lao), kéo hướng về điểm NavMesh gần nhất
                Vector3 backToNav = nearestHit.position - transform.position;
                backToNav.y = 0f;
                if (backToNav.sqrMagnitude > 0.01f)
                {
                    return backToNav;
                }
            }

            return directXZ.sqrMagnitude > 0.01f ? directXZ : Vector3.zero;
        }

        public virtual void OnTeleported(Vector3 newPosXZ)
        {
            // Bước 1: Đặt lại vị trí Rigidbody/Transform và dọn vận tốc sau khi dịch chuyển Boss
            transform.position = newPosXZ;
            if (_rb != null)
            {
                _rb.position = newPosXZ;
                _rb.linearVelocity = Vector3.zero;
            }
        }

        protected void PlayBossSfx(
            AudioClip clip,
            float volumeMultiplier = 1f,
            float pitchMin = 0.95f,
            float pitchMax = 1.05f,
            float minInterval = 0.2f)
        {
            // Bước 1: Phát SFX trực tiếp trên AudioSource của chính Boss này
            LocalAudioUtility.TryPlayThrottled(_audioSource, clip, _lastPlayedSfxTimes, minInterval, _sfxVolume * volumeMultiplier, pitchMin, pitchMax);
        }

        protected void PlayRandomBossSfx(
            AudioClip[] clips,
            float volumeMultiplier = 1f,
            float pitchMin = 0.95f,
            float pitchMax = 1.05f,
            float minInterval = 0.2f)
        {
            // Bước 1: Chọn ngẫu nhiên clip trong mảng và phát trên AudioSource của chính Boss này
            LocalAudioUtility.PlayRandomOneShot(_audioSource, clips, _lastPlayedSfxTimes, minInterval, _sfxVolume * volumeMultiplier, pitchMin, pitchMax);
        }

        protected virtual void HandleBossDamaged(DamageResult result)
        {
            // Bước 1: Kiểm tra Boss còn sống, có Animator và đủ thời gian giãn cách giữa các lần chạy animation Hit
            if (_animator == null || string.IsNullOrEmpty(_hitTriggerName) || result.TargetKilled)
            {
                return;
            }

            if (_hitAnimCooldown > 0f && Time.time - _lastHitAnimTime < _hitAnimCooldown)
            {
                return;
            }

            // Bước 2: Lưu mốc thời gian và kích hoạt Trigger Hit trên Animator
            _lastHitAnimTime = Time.time;
            _animator.SetTrigger(_hitTriggerName);
        }
    }
}
