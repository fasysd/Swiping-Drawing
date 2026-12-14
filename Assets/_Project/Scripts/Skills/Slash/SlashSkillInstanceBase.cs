using System.Collections.Generic;
using Swiping.Audio;
using Swiping.Combat;
using Swiping.Core;
using UnityEngine;

namespace Swiping.Skills.Slash
{
    public abstract class SlashSkillInstanceBase : MonoBehaviour
    {
        [Header("Base Skill Audio")]
        [SerializeField] protected AudioSource _audioSource;
        [SerializeField] [Range(0f, 1f)] protected float _sfxVolume = 0.75f;

        protected SlashSkillContext Context { get; private set; }
        protected int CurrentLevel { get; private set; }
        protected bool IsInitialized { get; private set; }

        public virtual float CooldownRemaining => 0f;
        public virtual float TotalCooldown => 0f;

        private readonly Dictionary<Component, Stack<Component>> _subHitboxPools = new Dictionary<Component, Stack<Component>>();
        private readonly Dictionary<AudioClip, float> _lastPlayedSfxTimes = new Dictionary<AudioClip, float>();
        private bool _isSubscribedToHitbox;

        protected virtual void Awake()
        {
            // Bước 1: Kiểm tra AudioSource riêng của kỹ năng chém từ Inspector
            if (_audioSource == null)
            {
                Debug.LogError($"[{GetType().Name}] Thiếu tham chiếu _audioSource trên {gameObject.name}. Hãy gán AudioSource trong Inspector.", this);
                enabled = false;
            }
        }

        public virtual void Initialize(SlashSkillContext context)
        {
            // Bước 1: Lưu ngữ cảnh thi triển và cấp độ ban đầu của kỹ năng
            Context = context;
            CurrentLevel = Mathf.Clamp(context.InitialLevel, 1, 5);
            IsInitialized = true;

            // Bước 2: Đăng ký lắng nghe các sự kiện từ SlashHitbox
            SubscribeToSlashHitbox();
            OnLevelUpdated(CurrentLevel);
        }

        public void UpdateLevel(int newLevel)
        {
            // Bước 1: Cập nhật cấp độ mới (1..5) và thông báo cho lớp con điều chỉnh logic/thông số
            int clamped = Mathf.Clamp(newLevel, 1, 5);
            if (clamped == CurrentLevel)
            {
                return;
            }

            CurrentLevel = clamped;
            OnLevelUpdated(CurrentLevel);
        }

        protected void PlaySkillSfx(
            AudioClip clip,
            float volumeMultiplier = 1f,
            float pitchMin = 0.95f,
            float pitchMax = 1.05f,
            float minInterval = 0.1f)
        {
            // Bước 1: Phát SFX trực tiếp trên AudioSource của chính kỹ năng chém kèm giãn cách chống spam
            LocalAudioUtility.TryPlayThrottled(_audioSource, clip, _lastPlayedSfxTimes, minInterval, _sfxVolume * volumeMultiplier, pitchMin, pitchMax);
        }

        protected virtual void OnDestroy()
        {
            // Bước 1: Hủy đăng ký sự kiện SlashHitbox để tránh rò rỉ tham chiếu khi hủy đối tượng
            UnsubscribeFromSlashHitbox();
        }

        protected virtual void OnLevelUpdated(int newLevel)
        {
        }

        protected virtual void HandleStrokeStarted(Vector3 startPosXZ)
        {
        }

        protected virtual void HandleStrokeMoved(Vector3 posXZ)
        {
        }

        protected virtual void HandleStrokeEnded()
        {
        }

        protected virtual void HandleTargetHit(IDamageable target, Vector3 hitWorldPos, DamageResult result)
        {
        }

        protected bool IsMatchPlaying()
        {
            return IsInitialized
                && Context.MatchStateController != null
                && Context.MatchStateController.CurrentState == MatchState.Playing;
        }

        protected bool IsValidEnemyTarget(IDamageable target)
        {
            return target != null && !ReferenceEquals(target, Context.PlayerHealth);
        }

        protected DamagePayload CreateSkillDamagePayload(float skillCoeff, float extraCritChance = 0f, float armorPenRatio = 0f)
        {
            // Bước 1: Tung xác suất chí mạng theo chỉ số hiện tại của nhân vật
            float totalCritChance = Mathf.Clamp01(Context.PlayerStats.CritChance + extraCritChance);
            bool isCrit = Random.value < totalCritChance;
            float critMultiplier = isCrit ? Context.PlayerStats.CritDamage : 1f;

            // Bước 2: Tính sát thương kỹ năng = ATK * SkillPower * skillCoeff * critMultiplier (hưởng buff tăng sát thương kỹ năng)
            float rawDamage = Context.PlayerStats.ATK
                              * Context.PlayerStats.SkillPower
                              * skillCoeff
                              * critMultiplier;

            return new DamagePayload
            {
                RawDamage = rawDamage,
                AttackerLevel = Context.PlayerExperience != null ? Context.PlayerExperience.Level : 1,
                IsCritical = isCrit,
                ArmorPenetrationRatio = Mathf.Clamp01(armorPenRatio)
            };
        }

        protected T AcquireSubHitbox<T>(T template, Vector3 spawnPosXZ) where T : Component
        {
            // Bước 1: Kiểm tra template hợp lệ
            if (template == null)
            {
                return null;
            }

            Vector3 flatPos = new Vector3(spawnPosXZ.x, 0f, spawnPosXZ.z);

            // Bước 2: Lấy instance đang rảnh từ Pool theo đúng template nếu có
            if (_subHitboxPools.TryGetValue(template, out Stack<Component> pool))
            {
                while (pool.Count > 0)
                {
                    if (pool.Pop() is T pooled && pooled != null)
                    {
                        pooled.transform.SetPositionAndRotation(flatPos, Quaternion.identity);
                        pooled.gameObject.SetActive(true);
                        return pooled;
                    }
                }
            }

            // Bước 3: Tạo mới từ template gắn sẵn trong Prefab và đặt dưới WorldEffectContainer (tránh di chuyển theo SlashHitbox)
            Transform parent = Context.WorldEffectContainer;
            T created = Instantiate(template, flatPos, Quaternion.identity, parent);
            created.transform.localScale = template.transform.lossyScale;
            created.gameObject.SetActive(true);
            return created;
        }

        protected void ReturnSubHitbox<T>(T template, T instance) where T : Component
        {
            // Bước 1: Bỏ qua nếu template hoặc instance null
            if (template == null || instance == null)
            {
                return;
            }

            // Bước 2: Nếu là SlashSkillSubHitbox thì xả sạch danh sách mục tiêu bên trong trước khi tắt
            if (instance is SlashSkillSubHitbox subHitbox)
            {
                subHitbox.DeactivateAndFlush();
            }
            else
            {
                instance.gameObject.SetActive(false);
            }

            // Bước 3: Đưa instance về lại Pool của đúng template
            if (!_subHitboxPools.TryGetValue(template, out Stack<Component> pool))
            {
                pool = new Stack<Component>();
                _subHitboxPools[template] = pool;
            }

            pool.Push(instance);
        }

        protected static Vector3 GetTargetPositionXZ(IDamageable target, Vector3 fallback)
        {
            if (target is Component comp && comp != null)
            {
                Vector3 pos = comp.transform.position;
                return new Vector3(pos.x, 0f, pos.z);
            }

            return new Vector3(fallback.x, 0f, fallback.z);
        }

        private void SubscribeToSlashHitbox()
        {
            if (_isSubscribedToHitbox || Context.SlashHitbox == null)
            {
                return;
            }

            Context.SlashHitbox.OnStrokeStarted += HandleStrokeStarted;
            Context.SlashHitbox.OnStrokeMoved += HandleStrokeMoved;
            Context.SlashHitbox.OnStrokeEnded += HandleStrokeEnded;
            Context.SlashHitbox.OnTargetHit += HandleTargetHit;
            _isSubscribedToHitbox = true;
        }

        private void UnsubscribeFromSlashHitbox()
        {
            if (!_isSubscribedToHitbox || Context.SlashHitbox == null)
            {
                return;
            }

            Context.SlashHitbox.OnStrokeStarted -= HandleStrokeStarted;
            Context.SlashHitbox.OnStrokeMoved -= HandleStrokeMoved;
            Context.SlashHitbox.OnStrokeEnded -= HandleStrokeEnded;
            Context.SlashHitbox.OnTargetHit -= HandleTargetHit;
            _isSubscribedToHitbox = false;
        }
    }
}
