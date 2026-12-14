using System;
using System.Collections.Generic;
using Swiping.Audio;
using UnityEngine;

namespace Swiping.Combat
{
    public class SlashHitbox : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private Collider _triggerCollider;
        [SerializeField] private Rigidbody _rb;
        [SerializeField] private TrailRenderer _trailRenderer;
        [SerializeField] private SpriteRenderer _visualIndicator;

        [Header("Audio")]
        [SerializeField] private AudioSource _audioSource;
        [SerializeField] private AudioClip[] _slashClips;
        [SerializeField] private AudioClip[] _enemyHitClips;
        [SerializeField] private AudioClip _critHitClip;

        private readonly Dictionary<AudioClip, float> _lastPlayedSfxTimes = new Dictionary<AudioClip, float>();
        private float _atk;
        private float _critChance;
        private float _critDamage;
        private int _attackerLevel;
        private bool _isStrokeActive;
        private Vector3 _lastSlashAudioPos;

        public bool IsStrokeActive => _isStrokeActive;

        public event Action<Vector3> OnStrokeStarted;
        public event Action<Vector3> OnStrokeMoved;
        public event Action OnStrokeEnded;
        public event Action<IDamageable, Vector3, DamageResult> OnTargetHit;

        private void Awake()
        {
            // Bước 1: Kiểm tra các tham chiếu bắt buộc từ Inspector
            if (_triggerCollider == null || _rb == null || _audioSource == null)
            {
                Debug.LogError($"[{nameof(SlashHitbox)}] Thiếu _triggerCollider, _rb hoặc _audioSource trên {gameObject.name}. Hãy gán đầy đủ trong Inspector.", this);
                enabled = false;
                return;
            }

            // Bước 2: Cảnh báo nếu cấu hình Collider/Rigidbody chưa đúng chuẩn Trigger 3D
            if (!_triggerCollider.isTrigger)
            {
                Debug.LogWarning($"[{nameof(SlashHitbox)}] Collider trên {gameObject.name} phải bật Is Trigger.", this);
            }

            if (!_rb.isKinematic || _rb.useGravity)
            {
                Debug.LogWarning($"[{nameof(SlashHitbox)}] Rigidbody trên {gameObject.name} nên bật Is Kinematic và tắt Use Gravity.", this);
            }

            // Bước 3: Tắt vùng va chạm và hiển thị lúc mới khởi tạo
            _isStrokeActive = false;
            _triggerCollider.enabled = false;
            if (_visualIndicator != null)
            {
                _visualIndicator.enabled = false;
            }

            if (_trailRenderer != null)
            {
                _trailRenderer.emitting = false;
            }
        }

        public void BeginStroke(Vector3 startPositionXZ, float atk, float critChance, float critDamage, int attackerLevel)
        {
            // Bước 1: Lưu thông số đòn đánh của nhát vuốt hiện tại
            _atk = atk;
            _critChance = critChance;
            _critDamage = critDamage;
            _attackerLevel = attackerLevel;

            // Bước 2: Đặt vị trí ban đầu và bật Trigger + TrailRenderer
            transform.position = startPositionXZ;
            _lastSlashAudioPos = startPositionXZ;
            _isStrokeActive = true;
            _triggerCollider.enabled = true;

            if (_visualIndicator != null)
            {
                _visualIndicator.gameObject.SetActive(true);
            }

            if (_trailRenderer != null)
            {
                _trailRenderer.Clear();
                _trailRenderer.emitting = true;
            }

            // Bước 3: Phát sự kiện bắt đầu nhát chém cho các kỹ năng chém lắng nghe
            OnStrokeStarted?.Invoke(startPositionXZ);
        }

        public void MoveStroke(Vector3 positionXZ)
        {
            // Bước 1: Di chuyển hitbox vuốt theo tọa độ con trỏ chiếu lên mặt phẳng XZ
            if (_isStrokeActive)
            {
                transform.position = positionXZ;
                if ((positionXZ - _lastSlashAudioPos).sqrMagnitude >= 0.35f * 0.35f)
                {
                    _lastSlashAudioPos = positionXZ;
                    LocalAudioUtility.PlayRandomOneShot(_audioSource, _slashClips, _lastPlayedSfxTimes, 0.22f, 0.7f, 0.92f, 1.08f);
                }
                OnStrokeMoved?.Invoke(positionXZ);
            }
        }

        public void EndStroke()
        {
            // Bước 1: Tắt Trigger và ngừng phát vệt chém khi kết thúc nhát vuốt
            bool wasActive = _isStrokeActive;
            _isStrokeActive = false;

            if (_triggerCollider != null)
            {
                _triggerCollider.enabled = false;
            }

            if (_visualIndicator != null)
            {
                _visualIndicator.gameObject.SetActive(false);
            }

            if (_trailRenderer != null)
            {
                _trailRenderer.emitting = false;
            }

            // Bước 2: Phát sự kiện kết thúc nhát chém nếu trước đó đang hoạt động
            if (wasActive)
            {
                OnStrokeEnded?.Invoke();
            }
        }

        private void OnTriggerEnter(Collider other)
        {
            // Bước 1: Chỉ xử lý va chạm khi nhát vuốt đang kích hoạt
            if (!_isStrokeActive)
            {
                return;
            }

            // Bước 2: Kiểm tra mục tiêu có cài đặt IDamageable và còn sống hay không
            if (!other.TryGetComponent<IDamageable>(out var target) || target.IsDead)
            {
                return;
            }

            // Bước 3: Tung xác suất chí mạng và tính sát thương Vuốt theo công thức CombatFormula
            bool isCrit = UnityEngine.Random.value < _critChance;
            float critMultiplier = isCrit ? _critDamage : 1f;
            float rawSlashDamage = _atk * critMultiplier;

            DamagePayload payload = new DamagePayload
            {
                RawDamage = rawSlashDamage,
                AttackerLevel = _attackerLevel,
                IsCritical = isCrit,
                ArmorPenetrationRatio = 0f
            };

            DamageResult result = target.TakeDamage(payload);

            // Bước 3.1: Phát SFX trúng đòn thường hoặc chí mạng trực tiếp trên AudioSource của SlashHitbox
            if (result.FinalDamage > 0f)
            {
                if (isCrit)
                {
                    LocalAudioUtility.TryPlayThrottled(_audioSource, _critHitClip, _lastPlayedSfxTimes, 0.06f, 0.9f, 0.95f, 1.05f);
                }
                else
                {
                    LocalAudioUtility.PlayRandomOneShot(_audioSource, _enemyHitClips, _lastPlayedSfxTimes, 0.05f, 0.75f, 0.92f, 1.08f);
                }
            }

            // Bước 4: Thông báo mục tiêu vừa trúng đòn kèm kết quả sát thương cho các kỹ năng chém
            OnTargetHit?.Invoke(target, other.transform.position, result);
        }
    }
}
