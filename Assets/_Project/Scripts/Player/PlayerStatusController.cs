using System.Collections.Generic;
using Swiping.Audio;
using Swiping.Combat;
using Swiping.Core;
using UnityEngine;

namespace Swiping.Player
{
    public class PlayerStatusController : MonoBehaviour, IStatusReceiver
    {
        [Header("References")]
        [SerializeField] private MatchStateController _matchStateController;
        [SerializeField] private PlayerHealthAndShield _playerHealth;

        [Header("Status Settings")]
        [SerializeField] private float _knockbackDamping = 10f;
        [SerializeField] private float _textSpawnHeightOffset = 1.2f;
        [SerializeField] private float _pullTextCooldown = 0.45f;

        [Header("Audio")]
        [SerializeField] private AudioSource _audioSource;
        [SerializeField] private AudioClip _statusDebuffClip;

        private readonly Dictionary<AudioClip, float> _lastPlayedSfxTimes = new Dictionary<AudioClip, float>();
        private float _stunTimer;
        private float _slowTimer;
        private float _pullTextTimer;

        public bool IsStunned => _stunTimer > 0f;
        public bool IsCrowdControlled => IsStunned;
        public float SlowRatio { get; private set; }
        public Vector3 KnockbackVelocity { get; private set; }

        private void Awake()
        {
            // Bước 1: Kiểm tra tham chiếu bắt buộc từ Inspector
            if (_matchStateController == null || _playerHealth == null || _audioSource == null)
            {
                Debug.LogError($"[{nameof(PlayerStatusController)}] Thiếu tham chiếu (_matchStateController, _playerHealth hoặc _audioSource) trên {gameObject.name}. Hãy gán đầy đủ trong Inspector.", this);
                enabled = false;
                return;
            }
        }

        private void Update()
        {
            // Bước 1: Bỏ qua khi trận đấu tạm dừng hoặc nhân vật đã tử vong
            if (_matchStateController.IsSimulationPaused || _playerHealth.IsDead)
            {
                return;
            }

            // Bước 2: Giảm dần thời gian Choáng (Stun)
            if (_stunTimer > 0f)
            {
                _stunTimer = Mathf.Max(0f, _stunTimer - Time.deltaTime);
            }

            // Bước 3: Giảm dần thời gian Làm chậm (Slow)
            if (_slowTimer > 0f)
            {
                _slowTimer = Mathf.Max(0f, _slowTimer - Time.deltaTime);
                if (_slowTimer <= 0f)
                {
                    SlowRatio = 0f;
                }
            }

            // Bước 4: Giảm thời gian giãn cách hiển thị chữ Hút
            if (_pullTextTimer > 0f)
            {
                _pullTextTimer = Mathf.Max(0f, _pullTextTimer - Time.deltaTime);
            }

            // Bước 5: Tắt dần vận tốc đẩy lùi trên mặt phẳng XZ
            if (KnockbackVelocity.sqrMagnitude > 0.001f)
            {
                KnockbackVelocity = Vector3.MoveTowards(KnockbackVelocity, Vector3.zero, _knockbackDamping * Time.deltaTime);
            }
            else
            {
                KnockbackVelocity = Vector3.zero;
            }
        }

        public void ApplyKnockback(Vector3 directionXZ, float force)
        {
            // Bước 1: Áp dụng lực đẩy lùi trên mặt phẳng XZ cho nhân vật
            if (_playerHealth == null || _playerHealth.IsDead || force <= 0f)
            {
                return;
            }

            Vector3 flatDir = new Vector3(directionXZ.x, 0f, directionXZ.z);
            if (flatDir.sqrMagnitude <= 0.0001f)
            {
                return;
            }

            KnockbackVelocity += flatDir.normalized * force;
            if (TextValueManager.Instance != null)
            {
                TextValueManager.Instance.ShowStatusKnockback(GetTextSpawnPosition());
            }
        }

        public void ApplyStun(float duration, bool resetTimer = false)
        {
            // Bước 1: Gán thời gian Choáng cho nhân vật và hiển thị thông báo nổi nếu mới dính choáng
            if (_playerHealth == null || _playerHealth.IsDead || duration <= 0f)
            {
                return;
            }

            bool isNewStun = _stunTimer <= 0f;
            _stunTimer = resetTimer ? duration : Mathf.Max(_stunTimer, duration);
            if (isNewStun)
            {
                if (TextValueManager.Instance != null)
                {
                    TextValueManager.Instance.ShowStatusStun(GetTextSpawnPosition());
                }

                LocalAudioUtility.TryPlayThrottled(_audioSource, _statusDebuffClip, _lastPlayedSfxTimes, 0.2f, 0.8f, 0.95f, 1.05f);
            }
        }

        public void ApplySlow(float slowRatio, float duration)
        {
            // Bước 1: Áp dụng hiệu ứng Làm chậm và giữ mức chậm lớn nhất đang có hiệu lực
            if (_playerHealth == null || _playerHealth.IsDead || slowRatio <= 0f || duration <= 0f)
            {
                return;
            }

            bool isNewSlow = _slowTimer <= 0f;
            SlowRatio = Mathf.Max(SlowRatio, Mathf.Clamp(slowRatio, 0f, 0.9f));
            _slowTimer = Mathf.Max(_slowTimer, duration);
            if (isNewSlow)
            {
                if (TextValueManager.Instance != null)
                {
                    TextValueManager.Instance.ShowStatusSlow(GetTextSpawnPosition(), slowRatio);
                }

                LocalAudioUtility.TryPlayThrottled(_audioSource, _statusDebuffClip, _lastPlayedSfxTimes, 0.2f, 0.75f, 0.9f, 1.0f);
            }
        }

        public void ApplyPull(Vector3 targetCenterXZ, float pullSpeed, float deltaTime)
        {
            // Bước 1: Hỗ trợ hiệu ứng hút về tâm trên mặt phẳng XZ
            if (_playerHealth == null || _playerHealth.IsDead || pullSpeed <= 0f || deltaTime <= 0f)
            {
                return;
            }

            Vector3 toCenter = new Vector3(targetCenterXZ.x - transform.position.x, 0f, targetCenterXZ.z - transform.position.z);
            if (toCenter.sqrMagnitude > 0.01f)
            {
                KnockbackVelocity += toCenter.normalized * (pullSpeed * deltaTime);
            }

            // Bước 2: Hiển thị chữ Hút theo nhịp cooldown để tránh spam
            if (_pullTextTimer <= 0f && TextValueManager.Instance != null)
            {
                _pullTextTimer = _pullTextCooldown;
                TextValueManager.Instance.ShowStatusPull(GetTextSpawnPosition());
            }
        }

        private Vector3 GetTextSpawnPosition()
        {
            return transform.position + Vector3.up * _textSpawnHeightOffset;
        }
    }
}
