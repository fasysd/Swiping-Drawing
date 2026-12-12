using System;
using System.Collections.Generic;
using Swiping.Combat;
using Swiping.Core;
using Swiping.Player;
using UnityEngine;

namespace Swiping.Skills.Slash
{
    public struct UnlockedSlashSkillSnapshot
    {
        public SlashSkillDataSO SkillData;
        public int CardCount;
        public float CooldownRemaining;
        public float TotalCooldown;
    }

    public class SlashSkillExecutor : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private MatchStateController _matchStateController;
        [SerializeField] private PlayerStats _playerStats;
        [SerializeField] private PlayerHealthAndShield _playerHealth;
        [SerializeField] private PlayerExperience _playerExperience;
        [SerializeField] private SlashHitbox _slashHitbox;
        [SerializeField] private Transform _worldEffectContainer;

        [Header("Starting Loadout")]
        [SerializeField] private StartingLoadoutSO _startingLoadout;

        [Header("Optional Initial Unlocked Skills (Debug / Testing)")]
        [SerializeField] private List<SlashSkillDataSO> _initialUnlockedSkills = new List<SlashSkillDataSO>();

        private readonly List<SlashSkillDataSO> _unlockedSkillOrder = new List<SlashSkillDataSO>();
        private readonly Dictionary<SlashSkillDataSO, int> _skillCardCounts = new Dictionary<SlashSkillDataSO, int>();
        private readonly Dictionary<SlashSkillDataSO, SlashSkillInstanceBase> _activeInstances = new Dictionary<SlashSkillDataSO, SlashSkillInstanceBase>();
        private readonly List<UnlockedSlashSkillSnapshot> _snapshotCache = new List<UnlockedSlashSkillSnapshot>();
        private bool _hadActiveCooldown;

        public event Action<IReadOnlyList<UnlockedSlashSkillSnapshot>> OnSlashSkillsUpdated;

        private void Awake()
        {
            // Bước 1: Kiểm tra các tham chiếu bắt buộc từ Inspector
            if (_matchStateController == null || _playerStats == null || _playerHealth == null
                || _playerExperience == null || _slashHitbox == null)
            {
                Debug.LogError($"[{nameof(SlashSkillExecutor)}] Thiếu tham chiếu bắt buộc trên {gameObject.name}. Hãy gán đầy đủ trong Inspector.", this);
                enabled = false;
                return;
            }

            if(_worldEffectContainer == null)
            {
                _worldEffectContainer = new GameObject("WorldEffectContainer").transform;
            }

            // Bước 2: Mở khóa ngay thẻ kỹ năng Chém khởi đầu (số lượng 1) được chọn từ MainMenu nếu có
            if (_startingLoadout != null && _startingLoadout.SelectedSlashSkillData != null)
            {
                AddSkillCard(_startingLoadout.SelectedSlashSkillData);
            }

            // Bước 3: Mở khóa sẵn các kỹ năng chém cấu hình để test (nếu có và chưa được mở từ StartingLoadout)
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
            // Bước 1: Phát danh sách kỹ năng chém ban đầu cho HUD
            NotifySkillsUpdated();
        }

        private void Update()
        {
            // Bước 1: Chỉ cập nhật hiển thị thời gian hồi chiêu khi trận đấu đang ở trạng thái Playing
            if (_matchStateController.CurrentState != MatchState.Playing || _unlockedSkillOrder.Count == 0)
            {
                return;
            }

            bool anyOnCooldown = false;
            for (int i = 0; i < _unlockedSkillOrder.Count; i++)
            {
                SlashSkillDataSO skill = _unlockedSkillOrder[i];
                if (_activeInstances.TryGetValue(skill, out SlashSkillInstanceBase instance) && instance != null && instance.CooldownRemaining > 0f)
                {
                    anyOnCooldown = true;
                    break;
                }
            }

            if (anyOnCooldown || _hadActiveCooldown)
            {
                _hadActiveCooldown = anyOnCooldown;
                NotifySkillsUpdated();
            }
        }

        public void AddSkillCard(SlashSkillDataSO skill)
        {
            // Bước 1: Bỏ qua nếu dữ liệu kỹ năng null hoặc prefab chưa được gán
            if (skill == null)
            {
                return;
            }

            if (skill.SkillPrefab == null)
            {
                Debug.LogError($"[{nameof(SlashSkillExecutor)}] SkillPrefab bị thiếu trên {skill.name}.", skill);
                return;
            }

            // Bước 2: Nếu là thẻ đầu tiên thì tạo đối tượng vĩnh viễn làm child của SlashHitbox
            if (!_skillCardCounts.ContainsKey(skill))
            {
                _unlockedSkillOrder.Add(skill);
                _skillCardCounts[skill] = 1;

                SlashSkillInstanceBase instance = Instantiate(skill.SkillPrefab, _slashHitbox.transform);
                instance.transform.localPosition = Vector3.zero;
                instance.transform.localRotation = Quaternion.identity;

                SlashSkillContext context = new SlashSkillContext
                {
                    SkillData = skill,
                    SlashHitbox = _slashHitbox,
                    PlayerStats = _playerStats,
                    PlayerHealth = _playerHealth,
                    PlayerExperience = _playerExperience,
                    MatchStateController = _matchStateController,
                    WorldEffectContainer = _worldEffectContainer,
                    InitialLevel = 1
                };

                instance.Initialize(context);
                _activeInstances[skill] = instance;
            }
            else
            {
                // Bước 3: Nếu đã sở hữu thì tăng cấp tối đa 5 và thông báo cho lớp xử lý logic cập nhật
                int newLevel = Mathf.Min(5, _skillCardCounts[skill] + 1);
                _skillCardCounts[skill] = newLevel;

                if (_activeInstances.TryGetValue(skill, out SlashSkillInstanceBase instance) && instance != null)
                {
                    instance.UpdateLevel(newLevel);
                }
            }

            NotifySkillsUpdated();
        }

        public int GetSkillCardCount(SlashSkillDataSO skill)
        {
            // Bước 1: Trả về số thẻ hiện có của kỹ năng chém (0 nếu chưa mở khóa)
            if (skill == null)
            {
                return 0;
            }

            return _skillCardCounts.TryGetValue(skill, out int count) ? count : 0;
        }

        private void NotifySkillsUpdated()
        {
            // Bước 1: Đóng gói snapshot các kỹ năng chém đã mở khóa gửi cho HUD
            _snapshotCache.Clear();
            for (int i = 0; i < _unlockedSkillOrder.Count; i++)
            {
                SlashSkillDataSO skill = _unlockedSkillOrder[i];
                _activeInstances.TryGetValue(skill, out SlashSkillInstanceBase instance);
                _snapshotCache.Add(new UnlockedSlashSkillSnapshot
                {
                    SkillData = skill,
                    CardCount = _skillCardCounts[skill],
                    CooldownRemaining = instance != null ? instance.CooldownRemaining : 0f,
                    TotalCooldown = instance != null ? instance.TotalCooldown : 0f
                });
            }

            OnSlashSkillsUpdated?.Invoke(_snapshotCache);
        }
    }
}
