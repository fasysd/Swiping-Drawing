using System;
using System.Collections.Generic;
using Swiping.Core;
using Swiping.Player;
using Swiping.Skills;
using Swiping.Skills.Slash;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Swiping.Buffs
{
    public class BuffDeckController : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private MatchStateController _matchStateController;
        [SerializeField] private PlayerExperience _playerExperience;
        [SerializeField] private PlayerStats _playerStats;
        [SerializeField] private PlayerHealthAndShield _playerHealth;
        [SerializeField] private DrawSkillExecutor _skillExecutor;
        [SerializeField] private SlashSkillExecutor _slashSkillExecutor;

        [Header("Input")]
        [SerializeField] private InputActionReference _openBuffUIAction;

        [Header("Pool & Weights")]
        [SerializeField] private List<BuffCardSO> _cardPool = new List<BuffCardSO>();
        [SerializeField] private int _startingRerolls = 5;
        [SerializeField] private int _alertPendingThreshold = 5;
        [SerializeField] private int _forceOpenPendingThreshold = 8;
        [SerializeField] private float _statCategoryWeight = 75f;
        [SerializeField] private float _skillCategoryWeight = 20f;
        [SerializeField] private float _utilityCategoryWeight = 5f;

        private readonly List<BuffCardSO> _currentOfferedCards = new List<BuffCardSO>();
        private readonly Dictionary<BuffCardSO, int> _collectedCardCounts = new Dictionary<BuffCardSO, int>();

        public int PendingPicks { get; private set; }
        public int RemainingRerolls { get; private set; }
        public bool HasSpentPickInCurrentSession { get; private set; }
        public IReadOnlyList<BuffCardSO> CardPool => _cardPool;
        public IReadOnlyList<BuffCardSO> CurrentOfferedCards => _currentOfferedCards;
        public bool IsPendingAlertActive => PendingPicks >= _alertPendingThreshold;
        public bool CanOpenSelection => PendingPicks >= 1 && _matchStateController.CurrentState == MatchState.Playing;
        public bool CanCloseSelection => (HasSpentPickInCurrentSession && PendingPicks < _forceOpenPendingThreshold) || PendingPicks <= 0;

        public event Action<int, bool> OnPendingPicksChanged;
        public event Action<bool> OnPendingPicksAlertStateChanged;
        public event Action<IReadOnlyList<BuffCardSO>, int, int, bool> OnOfferUpdated;

        private bool _lastAlertState;

        private void Awake()
        {
            // Bước 1: Kiểm tra các tham chiếu bắt buộc từ Inspector
            if (_matchStateController == null || _playerExperience == null || _playerStats == null || _playerHealth == null || _skillExecutor == null || _slashSkillExecutor == null)
            {
                Debug.LogError($"[{nameof(BuffDeckController)}] Thiếu tham chiếu bắt buộc trên {gameObject.name}. Hãy gán đầy đủ trong Inspector.", this);
                enabled = false;
                return;
            }

            if (_openBuffUIAction == null || _openBuffUIAction.action == null)
            {
                Debug.LogError($"[{nameof(BuffDeckController)}] Thiếu OpenBuffUI InputActionReference trên {gameObject.name}.", this);
                enabled = false;
                return;
            }

            // Bước 2: Khởi tạo số lượt tích lũy và số lượt làm mới đầu trận
            PendingPicks = 0;
            RemainingRerolls = Mathf.Max(0, _startingRerolls);
            HasSpentPickInCurrentSession = false;
            _lastAlertState = false;
            _currentOfferedCards.Clear();
            _collectedCardCounts.Clear();
        }

        private void OnEnable()
        {
            // Bước 1: Lắng nghe sự kiện lên cấp và phím mở giao diện chọn thẻ
            if (_playerExperience != null)
            {
                _playerExperience.OnLevelUp += HandleLevelUp;
            }

            if (_openBuffUIAction != null && _openBuffUIAction.action != null)
            {
                _openBuffUIAction.action.performed += HandleOpenBuffPerformed;
                _openBuffUIAction.action.Enable();
            }
        }

        private void OnDisable()
        {
            // Bước 1: Hủy đăng ký sự kiện khi tắt component
            if (_playerExperience != null)
            {
                _playerExperience.OnLevelUp -= HandleLevelUp;
            }

            if (_openBuffUIAction != null && _openBuffUIAction.action != null)
            {
                _openBuffUIAction.action.performed -= HandleOpenBuffPerformed;
            }
        }

        private void Start()
        {
            // Bước 1: Phát trạng thái PendingPicks ban đầu cho HUD
            NotifyPendingState();
        }

        public int GetCollectedCardCount(BuffCardSO card)
        {
            // Bước 1: Trả về số lần thẻ đã được chọn trong trận đấu hiện tại
            if (card == null)
            {
                return 0;
            }

            return _collectedCardCounts.TryGetValue(card, out int count) ? count : 0;
        }

        public BuffContext CreateBuffContext()
        {
            return new BuffContext
            {
                PlayerStats = _playerStats,
                PlayerHealth = _playerHealth,
                SkillExecutor = _skillExecutor,
                SlashSkillExecutor = _slashSkillExecutor,
                DeckController = this
            };
        }

        public bool OpenBuffSelection(bool forced = false)
        {
            // Bước 1: Kiểm tra điều kiện hợp lệ để mở giao diện Chọn Thẻ
            if (PendingPicks < 1)
            {
                return false;
            }

            if (!forced && _matchStateController.CurrentState != MatchState.Playing)
            {
                return false;
            }

            if (!_matchStateController.TrySetState(MatchState.BuffSelection))
            {
                return false;
            }

            // Bước 2: Reset cờ đã tiêu lượt trong phiên mở này; giữ nguyên 3 thẻ cũ nếu chưa chọn
            HasSpentPickInCurrentSession = false;
            if (_currentOfferedCards.Count == 0)
            {
                RollThreeDistinctCards();
            }

            NotifyOfferUpdated();
            return true;
        }

        public void SelectCard(int slotIndex, bool autoCloseIfEmpty = true)
        {
            // Bước 1: Kiểm tra trạng thái hợp lệ và chỉ số thẻ được chọn
            if (_matchStateController.CurrentState != MatchState.BuffSelection)
            {
                return;
            }

            if (slotIndex < 0 || slotIndex >= _currentOfferedCards.Count || PendingPicks <= 0)
            {
                return;
            }

            BuffCardSO chosenCard = _currentOfferedCards[slotIndex];
            if (chosenCard == null)
            {
                return;
            }

            // Bước 2: Thực thi hiệu ứng thẻ, ghi nhận số lượng thẻ đã sở hữu, trừ 1 lượt PendingPicks và đánh dấu đã tiêu lượt
            chosenCard.Apply(CreateBuffContext());
            _collectedCardCounts[chosenCard] = GetCollectedCardCount(chosenCard) + 1;
            PendingPicks = Mathf.Max(0, PendingPicks - 1);
            HasSpentPickInCurrentSession = true;
            _currentOfferedCards.Clear();
            NotifyPendingState();

            // Bước 3: Nếu còn lượt chọn thì roll tiếp 3 thẻ mới; nếu hết lượt thì đóng ngay hoặc nhường UI đóng sau animation
            if (PendingPicks > 0)
            {
                RollThreeDistinctCards();
                NotifyOfferUpdated();
            }
            else if (autoCloseIfEmpty)
            {
                _matchStateController.TrySetState(MatchState.Playing);
            }
            else
            {
                NotifyOfferUpdated();
            }
        }

        public bool Reroll()
        {
            // Bước 1: Kiểm tra còn lượt làm mới và đang ở giao diện chọn thẻ
            if (_matchStateController.CurrentState != MatchState.BuffSelection || RemainingRerolls <= 0)
            {
                return false;
            }

            // Bước 2: Tiêu 1 lượt làm mới và roll lại 3 thẻ khác nhau
            RemainingRerolls--;
            RollThreeDistinctCards();
            NotifyOfferUpdated();
            return true;
        }

        public bool TryCloseBuffSelection()
        {
            // Bước 1: Kiểm tra điều kiện đóng (phải tiêu >= 1 lượt và PendingPicks < 8, hoặc hết lượt)
            if (_matchStateController.CurrentState != MatchState.BuffSelection || !CanCloseSelection)
            {
                return false;
            }

            return _matchStateController.TrySetState(MatchState.Playing);
        }

        public void AddRerolls(int amount)
        {
            // Bước 1: Cộng lượt làm mới (từ Thẻ Tiện Ích +3)
            if (amount <= 0)
            {
                return;
            }

            RemainingRerolls += amount;
        }

        public void GrantBonusPick(int count = 1)
        {
            // Bước 1: Cộng lượt rút thẻ thưởng (ví dụ khi tiêu diệt Boss thành công) và cập nhật HUD
            if (count <= 0)
            {
                return;
            }

            PendingPicks += count;
            NotifyPendingState();

            // Bước 2: Nếu chạm ngưỡng ép mở (>= 8), tự động tạm dừng trận và bật màn hình chọn thẻ
            if (PendingPicks >= _forceOpenPendingThreshold && _matchStateController.CurrentState == MatchState.Playing)
            {
                OpenBuffSelection(forced: true);
            }
        }

        private void HandleLevelUp(int newLevel)
        {
            // Bước 1: Mỗi cấp tăng cộng +1 lượt chọn thẻ tích lũy
            PendingPicks++;
            NotifyPendingState();

            // Bước 2: Nếu chạm ngưỡng ép mở (>= 8), tự động tạm dừng trận và bật màn hình chọn thẻ
            if (PendingPicks >= _forceOpenPendingThreshold && _matchStateController.CurrentState == MatchState.Playing)
            {
                OpenBuffSelection(forced: true);
            }
        }

        private void HandleOpenBuffPerformed(InputAction.CallbackContext context)
        {
            // Bước 1: Người chơi chủ động mở giao diện chọn thẻ khi PendingPicks >= 1
            if (CanOpenSelection)
            {
                OpenBuffSelection(forced: false);
            }
        }

        private void RollThreeDistinctCards()
        {
            _currentOfferedCards.Clear();
            BuffContext context = CreateBuffContext();

            // Bước 1: Lần lượt quay tối đa 3 ô thẻ khác nhau theo thuật toán 2 tầng (Category -> Uniform)
            for (int slot = 0; slot < 3; slot++)
            {
                List<BuffCardCategory> validCategories = new List<BuffCardCategory>(3);
                List<float> categoryWeights = new List<float>(3);

                CheckAndAddCategory(BuffCardCategory.Stat, _statCategoryWeight, context, validCategories, categoryWeights);
                CheckAndAddCategory(BuffCardCategory.Skill, _skillCategoryWeight, context, validCategories, categoryWeights);
                CheckAndAddCategory(BuffCardCategory.Utility, _utilityCategoryWeight, context, validCategories, categoryWeights);

                if (validCategories.Count == 0)
                {
                    break;
                }

                // Tầng 1: Chọn loại thẻ theo trọng số đã chuẩn hóa trên các nhóm còn hợp lệ
                BuffCardCategory chosenCategory = PickWeightedCategory(validCategories, categoryWeights);

                // Tầng 2: Chọn ngẫu nhiên đồng đều một thẻ hợp lệ trong loại vừa quay
                List<BuffCardSO> eligibleCards = CollectEligibleCards(chosenCategory, context);
                if (eligibleCards.Count > 0)
                {
                    int randomIndex = UnityEngine.Random.Range(0, eligibleCards.Count);
                    _currentOfferedCards.Add(eligibleCards[randomIndex]);
                }
            }
        }

        private void CheckAndAddCategory(
            BuffCardCategory category,
            float weight,
            BuffContext context,
            List<BuffCardCategory> validCategories,
            List<float> weights)
        {
            if (weight <= 0f)
            {
                return;
            }

            List<BuffCardSO> eligible = CollectEligibleCards(category, context);
            if (eligible.Count > 0)
            {
                validCategories.Add(category);
                weights.Add(weight);
            }
        }

        private List<BuffCardSO> CollectEligibleCards(BuffCardCategory category, BuffContext context)
        {
            List<BuffCardSO> eligible = new List<BuffCardSO>();
            for (int i = 0; i < _cardPool.Count; i++)
            {
                BuffCardSO card = _cardPool[i];
                if (card == null || card.Category != category)
                {
                    continue;
                }

                // Đảm bảo 3 thẻ trong cùng 1 lượt luôn khác nhau hoàn toàn
                if (_currentOfferedCards.Contains(card))
                {
                    continue;
                }

                if (card.IsEligible(context))
                {
                    eligible.Add(card);
                }
            }

            return eligible;
        }

        private static BuffCardCategory PickWeightedCategory(List<BuffCardCategory> categories, List<float> weights)
        {
            float totalWeight = 0f;
            for (int i = 0; i < weights.Count; i++)
            {
                totalWeight += weights[i];
            }

            float roll = UnityEngine.Random.Range(0f, totalWeight);
            float cumulative = 0f;
            for (int i = 0; i < categories.Count; i++)
            {
                cumulative += weights[i];
                if (roll <= cumulative)
                {
                    return categories[i];
                }
            }

            return categories[categories.Count - 1];
        }

        private void NotifyPendingState()
        {
            bool isAlert = IsPendingAlertActive;
            OnPendingPicksChanged?.Invoke(PendingPicks, isAlert);
            if (isAlert != _lastAlertState)
            {
                _lastAlertState = isAlert;
                OnPendingPicksAlertStateChanged?.Invoke(isAlert);
            }
        }

        private void NotifyOfferUpdated()
        {
            OnOfferUpdated?.Invoke(_currentOfferedCards, PendingPicks, RemainingRerolls, CanCloseSelection);
        }
    }
}
