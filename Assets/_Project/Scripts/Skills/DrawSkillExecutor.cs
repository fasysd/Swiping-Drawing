using System;
using System.Collections.Generic;
using Swiping.Core;
using Swiping.Drawing;
using Swiping.Player;
using UnityEngine;

namespace Swiping.Skills
{
    public struct UnlockedSkillSnapshot
    {
        public DrawSkillDataSO SkillData;
        public int CardCount;
        public float CooldownRemaining;
        public float TotalCooldown;
    }

    public class DrawSkillExecutor : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private MatchStateController _matchStateController;
        [SerializeField] private PlayerStats _playerStats;
        [SerializeField] private PlayerHealthAndShield _playerHealth;
        [SerializeField] private PlayerExperience _playerExperience;

        [Header("Starting Loadout")]
        [SerializeField] private StartingLoadoutSO _startingLoadout;

        [Header("Optional Initial Unlocked Skills (Debug / Testing)")]
        [SerializeField] private List<DrawSkillDataSO> _initialUnlockedSkills = new List<DrawSkillDataSO>();

        private readonly List<DrawSkillDataSO> _unlockedSkillOrder = new List<DrawSkillDataSO>();
        private readonly Dictionary<DrawSkillDataSO, int> _skillCardCounts = new Dictionary<DrawSkillDataSO, int>();
        private readonly Dictionary<DrawSkillDataSO, float> _cooldownRemaining = new Dictionary<DrawSkillDataSO, float>();
        private readonly Dictionary<DrawSkillDataSO, float> _cooldownTotals = new Dictionary<DrawSkillDataSO, float>();
        private readonly List<UnlockedSkillSnapshot> _snapshotCache = new List<UnlockedSkillSnapshot>();
        private readonly Dictionary<DrawSkillInstanceBase, Stack<DrawSkillInstanceBase>> _skillPools = new Dictionary<DrawSkillInstanceBase, Stack<DrawSkillInstanceBase>>();
        private readonly Dictionary<DrawSkillInstanceBase, DrawSkillInstanceBase> _instanceToPrefab = new Dictionary<DrawSkillInstanceBase, DrawSkillInstanceBase>();

        public event Action<IReadOnlyList<UnlockedSkillSnapshot>> OnSkillsUpdated;
        public event Action<DrawSkillDataSO, int> OnSkillCast;

        private void Awake()
        {
            // Bước 1: Kiểm tra các tham chiếu bắt buộc từ Inspector
            if (_matchStateController == null || _playerStats == null || _playerHealth == null || _playerExperience == null)
            {
                Debug.LogError($"[{nameof(DrawSkillExecutor)}] Thiếu tham chiếu bắt buộc trên {gameObject.name}. Hãy gán đầy đủ trong Inspector.", this);
                enabled = false;
                return;
            }

            // Bước 2: Mở khóa ngay thẻ kỹ năng Vẽ khởi đầu (số lượng 1) được chọn từ MainMenu nếu có
            if (_startingLoadout != null && _startingLoadout.SelectedDrawSkillData != null)
            {
                AddSkillCard(_startingLoadout.SelectedDrawSkillData);
            }

            // Bước 3: Đăng ký các kỹ năng mở khóa sẵn (nếu có cấu hình để test và chưa mở từ StartingLoadout)
            for (int i = 0; i < _initialUnlockedSkills.Count; i++)
            {
                if (_initialUnlockedSkills[i] != null && GetSkillCardCount(_initialUnlockedSkills[i]) == 0)
                {
                    AddSkillCard(_initialUnlockedSkills[i]);
                }
            }
        }

        private void Start()
        {
            // Bước 1: Phát danh sách kỹ năng ban đầu cho HUD
            NotifySkillsUpdated();
        }

        private void Update()
        {
            // Bước 1: Chỉ đếm giảm thời gian hồi chiêu khi trận đấu đang ở trạng thái Playing
            if (_matchStateController.CurrentState != MatchState.Playing || _unlockedSkillOrder.Count == 0)
            {
                return;
            }

            bool anyChanged = false;
            for (int i = 0; i < _unlockedSkillOrder.Count; i++)
            {
                DrawSkillDataSO skill = _unlockedSkillOrder[i];
                if (_cooldownRemaining.TryGetValue(skill, out float remaining) && remaining > 0f)
                {
                    _cooldownRemaining[skill] = Mathf.Max(0f, remaining - Time.deltaTime);
                    anyChanged = true;
                }
            }

            if (anyChanged)
            {
                NotifySkillsUpdated();
            }
        }

        public void AddSkillCard(DrawSkillDataSO skill)
        {
            // Bước 1: Bỏ qua nếu dữ liệu kỹ năng null
            if (skill == null)
            {
                return;
            }

            // Bước 2: Mở khóa mới hoặc cộng dồn cấp thẻ tối đa 5
            if (!_skillCardCounts.ContainsKey(skill))
            {
                _unlockedSkillOrder.Add(skill);
                _skillCardCounts[skill] = 1;
                _cooldownRemaining[skill] = 0f;
                _cooldownTotals[skill] = skill.BaseCooldown;
            }
            else
            {
                _skillCardCounts[skill] = Mathf.Min(5, _skillCardCounts[skill] + 1);
            }

            NotifySkillsUpdated();
        }

        public int GetSkillCardCount(DrawSkillDataSO skill)
        {
            // Bước 1: Trả về số thẻ hiện có của kỹ năng (0 nếu chưa mở khóa)
            if (skill == null)
            {
                return 0;
            }

            return _skillCardCounts.TryGetValue(skill, out int count) ? count : 0;
        }

        public bool TryCastFromCandidates(
            IReadOnlyList<GestureMatchResult> candidates,
            Vector3 worldCenterXZ,
            float drawnWorldSize,
            out string feedbackMessage)
        {
            feedbackMessage = string.Empty;

            // Bước 1: Kiểm tra trạng thái trận đấu và danh sách ứng viên từ thuật toán $1
            if (_matchStateController.CurrentState != MatchState.Playing || candidates == null || candidates.Count == 0)
            {
                return false;
            }

            // Bước 2: Duyệt theo thứ tự độ chính xác giảm dần để chọn kỹ năng đầu tiên đã mở khóa và hết hồi chiêu
            for (int i = 0; i < candidates.Count; i++)
            {
                GestureMatchResult match = candidates[i];
                DrawSkillDataSO matchedSkill = FindReadySkillForTemplate(match.Template);
                if (matchedSkill == null)
                {
                    continue;
                }

                if (matchedSkill.SkillPrefab == null)
                {
                    Debug.LogError($"[{nameof(DrawSkillExecutor)}] SkillPrefab bị thiếu trên {matchedSkill.name}.", matchedSkill);
                    return false;
                }

                // Bước 3: Giới hạn kích cỡ vẽ trong [MinWorldSize, MaxWorldSize] và tính Scale_Bonus
                float clampedSize = Mathf.Clamp(drawnWorldSize, matchedSkill.MinWorldSize, matchedSkill.MaxWorldSize);
                float scaleBonus = CombatFormula.CalculateScaleBonus(clampedSize, matchedSkill.MinWorldSize, matchedSkill.MaxWorldSize);
                int cardCount = _skillCardCounts[matchedSkill];

                // Bước 4: Lấy instance kỹ năng từ Pool (hoặc Instantiate mới) tại tâm hình vẽ trên mặt phẳng XZ và truyền SkillCastContext
                Vector3 spawnPosXZ = new Vector3(worldCenterXZ.x, 0f, worldCenterXZ.z);
                DrawSkillInstanceBase instance = AcquireSkillInstance(matchedSkill.SkillPrefab, spawnPosXZ);

                SkillCastContext context = new SkillCastContext
                {
                    SkillData = matchedSkill,
                    CardCount = cardCount,
                    ClampedWorldSize = clampedSize,
                    ScaleBonus = scaleBonus,
                    CenterXZ = worldCenterXZ,
                    PlayerStats = _playerStats,
                    PlayerHealth = _playerHealth,
                    AttackerLevel = _playerExperience.Level
                };

                instance.OnSkillFinished += HandleSkillFinished;
                instance.Initialize(context);

                // Bước 5: Đặt hồi chiêu mới theo chỉ số CDR hiện tại và kết thúc duyệt
                float effectiveCooldown = Mathf.Max(0.25f, matchedSkill.BaseCooldown * (1f - _playerStats.CooldownReduction));
                _cooldownTotals[matchedSkill] = effectiveCooldown;
                _cooldownRemaining[matchedSkill] = effectiveCooldown;

                feedbackMessage = $"Thi triển {matchedSkill.DisplayName} Lv.{cardCount} ({match.Score * 100f:F0}%, Size {clampedSize:F1}, Scale x{scaleBonus:F2})";
                OnSkillCast?.Invoke(matchedSkill, cardCount);
                NotifySkillsUpdated();
                return true;
            }

            return false;
        }

        private DrawSkillInstanceBase AcquireSkillInstance(DrawSkillInstanceBase prefab, Vector3 spawnPosXZ)
        {
            // Bước 1: Kiểm tra Pool theo đúng Prefab gốc xem có instance đang rảnh để tái sử dụng không
            if (_skillPools.TryGetValue(prefab, out Stack<DrawSkillInstanceBase> pool))
            {
                while (pool.Count > 0)
                {
                    DrawSkillInstanceBase pooledInstance = pool.Pop();
                    if (pooledInstance != null)
                    {
                        pooledInstance.transform.SetPositionAndRotation(spawnPosXZ, Quaternion.identity);
                        pooledInstance.gameObject.SetActive(true);
                        return pooledInstance;
                    }
                }
            }

            // Bước 2: Tạo mới nếu Pool trống và ghi nhận ánh xạ về Prefab gốc
            DrawSkillInstanceBase newInstance = Instantiate(prefab, spawnPosXZ, Quaternion.identity);
            _instanceToPrefab[newInstance] = prefab;
            return newInstance;
        }

        private void HandleSkillFinished(DrawSkillInstanceBase finishedSkill)
        {
            // Bước 1: Hủy đăng ký sự kiện, tắt GameObject và trả instance về đúng Pool của Prefab gốc
            if (finishedSkill == null)
            {
                return;
            }

            finishedSkill.OnSkillFinished -= HandleSkillFinished;
            finishedSkill.gameObject.SetActive(false);

            if (_instanceToPrefab.TryGetValue(finishedSkill, out DrawSkillInstanceBase prefab) && prefab != null)
            {
                if (!_skillPools.TryGetValue(prefab, out Stack<DrawSkillInstanceBase> pool))
                {
                    pool = new Stack<DrawSkillInstanceBase>();
                    _skillPools[prefab] = pool;
                }

                pool.Push(finishedSkill);
            }
        }

        private DrawSkillDataSO FindReadySkillForTemplate(GestureTemplateSO template)
        {
            // Bước 1: Tìm kỹ năng đã mở khóa có GestureTemplate khớp và Cooldown <= 0
            if (template == null)
            {
                return null;
            }

            for (int i = 0; i < _unlockedSkillOrder.Count; i++)
            {
                DrawSkillDataSO skill = _unlockedSkillOrder[i];
                if (skill.GestureTemplate != template)
                {
                    continue;
                }

                if (_skillCardCounts.TryGetValue(skill, out int count) && count >= 1
                    && _cooldownRemaining.TryGetValue(skill, out float cd) && cd <= 0f)
                {
                    return skill;
                }
            }

            return null;
        }

        private void NotifySkillsUpdated()
        {
            // Bước 1: Đóng gói snapshot các kỹ năng đã mở khóa gửi cho HUD
            _snapshotCache.Clear();
            for (int i = 0; i < _unlockedSkillOrder.Count; i++)
            {
                DrawSkillDataSO skill = _unlockedSkillOrder[i];
                _snapshotCache.Add(new UnlockedSkillSnapshot
                {
                    SkillData = skill,
                    CardCount = _skillCardCounts[skill],
                    CooldownRemaining = _cooldownRemaining[skill],
                    TotalCooldown = _cooldownTotals[skill]
                });
            }

            OnSkillsUpdated?.Invoke(_snapshotCache);
        }
    }
}
