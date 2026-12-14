using System.Collections;
using System.Collections.Generic;
using Swiping.Audio;
using Swiping.Combat;
using UnityEngine;

namespace Swiping.Skills
{
    public class AstralStarfallSkill : DrawSkillInstanceBase
    {
        [Header("Duration & Timing")]
        [SerializeField] private float _duration = 2.0f;
        [SerializeField] private float _initialDelay = 0.5f;
        [SerializeField] private float _tickInterval = 0.35f;
        [SerializeField] private int _maxHits = 5;

        [Header("Damage & Status Scaling")]
        [SerializeField] private float _baseDamageCoeff = 0.50f;
        [SerializeField] private float _damageCoeffPerLevel = 0.20f;
        [SerializeField] private float _finalBaseDamageCoeff = 2.00f;
        [SerializeField] private float _finalDamageCoeffPerLevel = 0.35f;
        [SerializeField] private float _stunDuration = 0.15f;
        [SerializeField] private float _healValuePerWave = 0.2f;

        [Header("Skill Audio")]
        [SerializeField] private AudioSource _loopAudioSource;
        [SerializeField] private AudioClip _loopClip;
        [SerializeField] private AudioClip _finalExplosionClip;
        [SerializeField] [Range(0f, 1f)] private float _loopVolume = 0.75f;

        protected override void Awake()
        {
            base.Awake();
            if (!enabled)
            {
                return;
            }

            // Bước 1: Kiểm tra AudioSource phụ dùng riêng cho vòng lặp giáng sao
            if (_loopAudioSource == null)
            {
                Debug.LogError($"[{nameof(AstralStarfallSkill)}] Thiếu _loopAudioSource trên {gameObject.name}. Hãy gán trong Inspector.", this);
                enabled = false;
            }
        }

        public override void Initialize(SkillCastContext context)
        {
            // Bước 1: Khởi tạo vùng tinh trận, tự phát loop âm thanh giáng sao và bắt đầu chuỗi giáng sao
            base.Initialize(context);
            StartCoroutine(PlayLoopAudioRoutine());
            StartCoroutine(StarfallRoutine());
        }

        protected override void OnPrepareForPoolReturn()
        {
            // Bước 1: Dừng loop âm thanh giáng sao khi kết thúc kỹ năng
            if (_loopAudioSource != null && _loopAudioSource.isPlaying)
            {
                _loopAudioSource.Stop();
            }
        }

        private IEnumerator PlayLoopAudioRoutine()
        {
            if (_loopAudioSource == null || _loopClip == null)
            {
                yield break;
            }

            _loopAudioSource.Stop();
            _loopAudioSource.clip = _loopClip;
            _loopAudioSource.loop = false;
            _loopAudioSource.pitch = GameAudioManager.Instance != null ? GameAudioManager.Instance.SfxPitchMultiplier : 1f;
            _loopAudioSource.volume = _loopVolume * (GameAudioManager.Instance != null ? GameAudioManager.Instance.SfxVolumeMultiplier : 1f);
            _loopAudioSource.Play();

            float fadeDuration = Mathf.Min(0.45f, _duration * 0.25f);
            float holdDuration = Mathf.Max(0f, _duration - fadeDuration);
            float elapsed = 0f;

            while (elapsed < holdDuration)
            {
                if (GameAudioManager.Instance != null)
                {
                    _loopAudioSource.pitch = GameAudioManager.Instance.SfxPitchMultiplier;
                    _loopAudioSource.volume = _loopVolume * GameAudioManager.Instance.SfxVolumeMultiplier;
                }
                elapsed += Time.deltaTime;
                yield return null;
            }

            float fadeElapsed = 0f;
            while (fadeElapsed < fadeDuration)
            {
                fadeElapsed += Time.unscaledDeltaTime;
                float currentBaseVol = _loopVolume * (GameAudioManager.Instance != null ? GameAudioManager.Instance.SfxVolumeMultiplier : 1f);
                if (GameAudioManager.Instance != null)
                {
                    _loopAudioSource.pitch = GameAudioManager.Instance.SfxPitchMultiplier;
                }
                _loopAudioSource.volume = Mathf.Lerp(currentBaseVol, 0f, Mathf.Clamp01(fadeElapsed / Mathf.Max(0.01f, fadeDuration)));
                yield return null;
            }

            _loopAudioSource.Stop();
        }

        private IEnumerator StarfallRoutine()
        {
            // Bước 1: Chờ khung vật lý kế tiếp để Trigger thu thập mục tiêu trong vùng
            yield return new WaitForFixedUpdate();

            int levelOffset = Mathf.Max(0, Context.CardCount - 1);
            float normalCoeff = _baseDamageCoeff + levelOffset * _damageCoeffPerLevel;
            float finalCoeff = _finalBaseDamageCoeff + levelOffset * _finalDamageCoeffPerLevel;

            float elapsed = 0f;
            float nextHitTime = _initialDelay;
            int executedHits = 0;

            // Bước 2: Chạy vòng đời kỹ năng tới hết _duration, kích hoạt tối đa _maxHits lần
            while (elapsed < _duration)
            {
                if (executedHits < _maxHits && elapsed >= nextHitTime)
                {
                    bool isFinalHit = executedHits == _maxHits - 1;
                    if (isFinalHit)
                    {
                        PlaySkillSfx(_finalExplosionClip, 1f, 0.95f, 1.05f);
                    }
                    ExecuteStarfallHit(isFinalHit ? finalCoeff : normalCoeff);
                    executedHits++;
                    nextHitTime += _tickInterval;
                }

                elapsed += Time.deltaTime;
                yield return null;
            }

            // Bước 3: Hết thời gian tồn tại, kết thúc kỹ năng và trả về Pool
            FinishAndReturnToPool();
        }

        private void ExecuteStarfallHit(float coeff)
        {
            // Bước 1: Gây sát thương và làm choáng 0.15s bất kỳ kẻ địch nào nhận sát thương từ kỹ năng
            IReadOnlyList<IDamageable> targets = GetAliveTargetsInsideSnapshot();
            if(targets.Count > 0)
                Context.PlayerHealth.Heal(Context.PlayerStats.MaxHP * _healValuePerWave * Context.ScaleBonus);
            for (int i = 0; i < targets.Count; i++)
            {
                IDamageable target = targets[i];
                DamageResult result = target.TakeDamage(CreateSkillDamagePayload(coeff));
                if (result.FinalDamage > 0f && target is Component comp && comp.TryGetComponent<IStatusReceiver>(out var receiver))
                {
                    receiver.ApplyStun(_stunDuration * Context.ScaleBonus);
                }
            }
        }
    }
}
