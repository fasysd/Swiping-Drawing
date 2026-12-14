using System.Collections.Generic;
using Swiping.Audio;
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
