using System.Collections;
using System.Collections.Generic;
using Swiping.Combat;
using UnityEngine;

namespace Swiping.Skills.Slash
{
    public class ChainLightningSlashSkill : SlashSkillInstanceBase
    {
        [Header("Sub-Hitbox Templates")]
        [SerializeField] private SlashSkillSubHitbox _searchSensorTemplate;
        [SerializeField] private SlashSkillSubHitbox _strikeHitboxTemplate;

        [Header("Chain Settings")]
        [SerializeField] [Range(0f, 1f)] private float _triggerChance = 0.15f;
        [SerializeField] private float _spawnCooldown = 0.5f;
        [SerializeField] private int _baseChainTargets = 2;
        [SerializeField] private int _chainTargetsPerLevel = 1;
        [SerializeField] private float _damageDelay = 0.15f;
        [SerializeField] private float _strikeVisualDuration = 0.25f;
        [SerializeField] private float _stunDuration = 1f;

        [Header("Damage Scaling")]
        [SerializeField] private float _baseDamageCoeff = 0.55f;
        [SerializeField] private float _damageCoeffPerLevel = 0.15f;

        [Header("Skill Audio")]
        [SerializeField] private AudioClip _lightningZapClip;

        private float _spawnCooldownTimer;

        public override float CooldownRemaining => _spawnCooldownTimer;
        public override float TotalCooldown => _spawnCooldown;

        protected override void Awake()
        {
            base.Awake();
            if (!enabled)
            {
                return;
            }

            // Bước 1: Kiểm tra 2 template sub-hitbox bắt buộc từ Inspector
            if (_searchSensorTemplate == null || _strikeHitboxTemplate == null)
            {
                Debug.LogError($"[{nameof(ChainLightningSlashSkill)}] Thiếu _searchSensorTemplate hoặc _strikeHitboxTemplate trên {gameObject.name}. Hãy gán đầy đủ trong Inspector.", this);
                enabled = false;
                return;
            }
            _searchSensorTemplate.gameObject.SetActive(false);
            _strikeHitboxTemplate.gameObject.SetActive(false);

            if (_searchSensorTemplate.gameObject.activeSelf || _strikeHitboxTemplate.gameObject.activeSelf)
            {
                Debug.LogWarning($"[{nameof(ChainLightningSlashSkill)}] Các template trên {gameObject.name} nên được tắt sẵn (Inactive) trong Prefab.", this);
            }
        }

        private void Update()
        {
            // Bước 1: Đếm ngược thời gian giãn cách tạo tia sét gốc khi trận đấu đang chạy
            if (!IsMatchPlaying())
            {
                return;
            }

            if (_spawnCooldownTimer > 0f)
            {
                _spawnCooldownTimer = Mathf.Max(0f, _spawnCooldownTimer - Time.deltaTime);
            }
        }

        protected override void HandleTargetHit(IDamageable target, Vector3 hitWorldPos, DamageResult result)
        {
            // Bước 1: Kiểm tra trạng thái hợp lệ, giãn cách tạo tia sét gốc và xác suất 15% giáng sét
            if (!IsMatchPlaying() || !IsValidEnemyTarget(target))
            {
                return;
            }

            if (_spawnCooldownTimer > 0f || Random.value >= _triggerChance)
            {
                return;
            }

            _spawnCooldownTimer = _spawnCooldown;
            Vector3 originPosXZ = GetTargetPositionXZ(target, hitWorldPos);
            PlaySkillSfx(_lightningZapClip, 1.05f, 0.92f, 1.08f, 0.1f);
            StartCoroutine(ChainLightningRoutine(target, originPosXZ));
        }

        private IEnumerator ChainLightningRoutine(IDamageable originTarget, Vector3 originPosXZ)
        {
            // Bước 1: Tạo hitbox sét gốc và cảm biến tìm mục tiêu lan truyền xung quanh mục tiêu gốc
            SlashSkillSubHitbox originStrike = AcquireSubHitbox(_strikeHitboxTemplate, originPosXZ);
            SlashSkillSubHitbox searchSensor = AcquireSubHitbox(_searchSensorTemplate, originPosXZ);

            List<SlashSkillSubHitbox> activeStrikes = new List<SlashSkillSubHitbox>();
            if (originStrike != null)
            {
                activeStrikes.Add(originStrike);
            }

            // Bước 2: Chờ qua pha Physics hiện tại và thêm 1 chu kỳ FixedUpdate để PhysX ghi nhận va chạm cho originStrike và searchSensor
            // (Vì HandleTargetHit được gọi từ OnTriggerEnter trong lúc pha Physics đang kết thúc)
            yield return new WaitForFixedUpdate();
            yield return new WaitForFixedUpdate();

            // Bước 2.1: Gây choáng ngay lập tức cho các kẻ địch trong phạm vi tia sét gốc vừa xuất hiện
            List<IDamageable> hitBuffer = new List<IDamageable>();
            if (IsMatchPlaying() && originStrike != null)
            {
                ApplyStunInHitbox(originStrike, hitBuffer);
            }

            // Bước 3: Chọn tối đa 2 (+1/level) kẻ địch khác trong phạm vi cảm biến gần mục tiêu gốc nhất
            List<IDamageable> candidates = new List<IDamageable>();
            if (searchSensor != null)
            {
                searchSensor.GetAliveTargetsSnapshot(candidates, Context.PlayerHealth);
                ReturnSubHitbox(_searchSensorTemplate, searchSensor);
            }

            int maxChains = _baseChainTargets + Mathf.Max(0, CurrentLevel - 1) * _chainTargetsPerLevel;
            candidates.RemoveAll(t => t == null || t.IsDead || ReferenceEquals(t, originTarget));
            candidates.Sort((a, b) =>
            {
                float distA = (GetTargetPositionXZ(a, originPosXZ) - originPosXZ).sqrMagnitude;
                float distB = (GetTargetPositionXZ(b, originPosXZ) - originPosXZ).sqrMagnitude;
                return distA.CompareTo(distB);
            });

            int chainCount = Mathf.Min(maxChains, candidates.Count);
            int firstChainIndex = activeStrikes.Count;
            for (int i = 0; i < chainCount; i++)
            {
                Vector3 chainPosXZ = GetTargetPositionXZ(candidates[i], originPosXZ);
                SlashSkillSubHitbox chainStrike = AcquireSubHitbox(_strikeHitboxTemplate, chainPosXZ);
                if (chainStrike != null)
                {
                    activeStrikes.Add(chainStrike);
                }
            }

            // Bước 4: Nếu có tia sét lan truyền mới sinh thêm, chờ 1 chu kỳ FixedUpdate để collider lan truyền thu thập đa mục tiêu rồi gây choáng ngay
            if (chainCount > 0)
            {
                yield return new WaitForFixedUpdate();

                if (IsMatchPlaying())
                {
                    for (int i = firstChainIndex; i < activeStrikes.Count; i++)
                    {
                        ApplyStunInHitbox(activeStrikes[i], hitBuffer);
                    }
                }
            }

            // Bước 5: Chờ khoảng thời gian delay sau khi xuất hiện rồi mới gây sát thương
            if (_damageDelay > 0f)
            {
                yield return new WaitForSeconds(_damageDelay);
            }

            // Bước 6: Gây sát thương 55% (+15%/level) ATK cho tất cả mục tiêu trong từng collider tia sét
            if (IsMatchPlaying())
            {
                float coeff = _baseDamageCoeff + Mathf.Max(0, CurrentLevel - 1) * _damageCoeffPerLevel;
                for (int i = 0; i < activeStrikes.Count; i++)
                {
                    activeStrikes[i].GetAliveTargetsSnapshot(hitBuffer, Context.PlayerHealth);
                    for (int j = 0; j < hitBuffer.Count; j++)
                    {
                        IDamageable victim = hitBuffer[j];
                        if (victim != null && !victim.IsDead)
                        {
                            victim.TakeDamage(CreateSkillDamagePayload(coeff));
                        }
                    }
                }
            }

            // Bước 7: Giữ hiệu ứng tia sét thêm một khoảng thời gian rồi thu hồi toàn bộ về Pool
            if (_strikeVisualDuration > 0f)
            {
                yield return new WaitForSeconds(_strikeVisualDuration);
            }

            for (int i = 0; i < activeStrikes.Count; i++)
            {
                ReturnSubHitbox(_strikeHitboxTemplate, activeStrikes[i]);
            }
        }

        private void ApplyStunInHitbox(SlashSkillSubHitbox strikeHitbox, List<IDamageable> buffer)
        {
            // Bước 1: Quét các mục tiêu còn sống trong hitbox tia sét và áp dụng hiệu ứng choáng
            if (strikeHitbox == null || _stunDuration <= 0f)
            {
                return;
            }

            strikeHitbox.GetAliveTargetsSnapshot(buffer, Context.PlayerHealth);
            for (int i = 0; i < buffer.Count; i++)
            {
                IDamageable victim = buffer[i];
                if (victim != null && !victim.IsDead && victim is Component comp && comp.TryGetComponent<IStatusReceiver>(out var receiver))
                {
                    receiver.ApplyStun(_stunDuration);
                }
            }
        }
    }
}
