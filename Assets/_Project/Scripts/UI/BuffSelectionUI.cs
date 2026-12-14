using System.Collections;
using System.Collections.Generic;
using Swiping.Audio;
using Swiping.Buffs;
using Swiping.Core;
using Swiping.Core.Localization;
using UnityEngine;
using UnityEngine.UI;

namespace Swiping.UI
{
    public class BuffSelectionUI : MonoBehaviour
    {
        [Header("Domain References")]
        [SerializeField] private MatchStateController _matchStateController;
        [SerializeField] private BuffDeckController _buffDeckController;

        [Header("UI References")]
        [SerializeField] private GameObject _panelRoot;
        [SerializeField] private RectTransform[] _cardSlots;
        [SerializeField] private BuffCardItemView _cardPrefab;
        [SerializeField] private Text _pendingCountText;
        [SerializeField] private Button _rerollButton;
        [SerializeField] private Text _rerollButtonText;
        [SerializeField] private Button _closeButton;
        [SerializeField] private Text _closeHintText;

        [Header("Animation Settings")]
        [SerializeField] private float _appearStaggerDelay = 0.12f;
        [SerializeField] private float _slideOutDuration = 0.45f;
        [SerializeField] private float _slideUpDistance = 900f;
        [SerializeField] private float _slideDownDistance = -900f;

        [Header("UI Audio")]
        [SerializeField] private AudioSource _audioSource;
        [SerializeField] private AudioClip _confirmClip;
        [SerializeField] private AudioClip _cancelClip;
        [SerializeField] private AudioClip _cardSlideClip;
        [SerializeField] private AudioClip _buffStatClip;
        [SerializeField] private AudioClip _buffSkillClip;
        [SerializeField] private AudioClip _buffUtilityClip;

        private readonly Dictionary<AudioClip, float> _lastPlayedSfxTimes = new Dictionary<AudioClip, float>();
        private BuffCardItemView[] _setA;
        private BuffCardItemView[] _setB;
        private BuffCardItemView[] _activeSet;
        private BuffCardItemView[] _outgoingSet;
        private int _activeCardCount;
        private bool _isAnimating;
        private bool _hasPlayedOpenDeal;

        private void Awake()
        {
            // Bước 1: Kiểm tra đầy đủ tham chiếu từ Inspector
            if (_matchStateController == null || _buffDeckController == null || _panelRoot == null
                || _cardSlots == null || _cardSlots.Length == 0 || _cardPrefab == null
                || _pendingCountText == null || _rerollButton == null || _rerollButtonText == null
                || _closeButton == null || _audioSource == null)
            {
                Debug.LogError($"[{nameof(BuffSelectionUI)}] Thiếu tham chiếu trên {gameObject.name}. Hãy gán đầy đủ trong Inspector.", this);
                enabled = false;
                return;
            }

            for (int i = 0; i < _cardSlots.Length; i++)
            {
                if (_cardSlots[i] == null)
                {
                    Debug.LogError($"[{nameof(BuffSelectionUI)}] Card Slot phần tử {i} đang trống trên {gameObject.name}. Hãy gán đủ các Slot trong Inspector.", this);
                    enabled = false;
                    return;
                }
            }

            // Bước 2: Khởi tạo sẵn 2 bộ thẻ (Double-Buffering) đặt trong các Slot cố định
            _setA = CreateCardPoolSet();
            _setB = CreateCardPoolSet();
            _activeSet = _setA;
            _outgoingSet = _setB;
            _activeCardCount = 0;
            _isAnimating = false;
            _hasPlayedOpenDeal = false;

            _panelRoot.SetActive(false);
        }

        private void OnEnable()
        {
            // Bước 1: Đăng ký sự kiện đổi trạng thái trận và sự kiện cập nhật bộ 3 thẻ
            _matchStateController.OnStateChanged += HandleMatchStateChanged;
            _buffDeckController.OnOfferUpdated += HandleOfferUpdated;
            _rerollButton.onClick.AddListener(HandleRerollClicked);
            _closeButton.onClick.AddListener(HandleCloseClicked);

            HandleMatchStateChanged(_matchStateController.CurrentState);
            if (_matchStateController.CurrentState == MatchState.BuffSelection
                && _buffDeckController.CurrentOfferedCards.Count > 0
                && !_hasPlayedOpenDeal)
            {
                HandleOfferUpdated(
                    _buffDeckController.CurrentOfferedCards,
                    _buffDeckController.PendingPicks,
                    _buffDeckController.RemainingRerolls,
                    _buffDeckController.CanCloseSelection);
            }
        }

        private void OnDisable()
        {
            // Bước 1: Dừng toàn bộ animation đang chạy và hủy đăng ký sự kiện khi tắt UI
            StopAllAnimationsAndReset();

            if (_matchStateController != null)
            {
                _matchStateController.OnStateChanged -= HandleMatchStateChanged;
            }

            if (_buffDeckController != null)
            {
                _buffDeckController.OnOfferUpdated -= HandleOfferUpdated;
            }

            if (_rerollButton != null)
            {
                _rerollButton.onClick.RemoveListener(HandleRerollClicked);
            }

            if (_closeButton != null)
            {
                _closeButton.onClick.RemoveListener(HandleCloseClicked);
            }
        }

        private BuffCardItemView[] CreateCardPoolSet()
        {
            // Bước 1: Tạo 1 bộ thẻ khớp với số lượng Slot và ẩn sẵn
            BuffCardItemView[] pool = new BuffCardItemView[_cardSlots.Length];
            for (int i = 0; i < _cardSlots.Length; i++)
            {
                BuffCardItemView item = Instantiate(_cardPrefab, _cardSlots[i]);
                RectTransform itemRect = item.transform as RectTransform;
                if (itemRect != null)
                {
                    itemRect.anchoredPosition = Vector2.zero;
                    itemRect.localScale = Vector3.one;
                }

                item.gameObject.SetActive(false);
                pool[i] = item;
            }

            return pool;
        }

        private void HandleMatchStateChanged(MatchState state)
        {
            // Bước 1: Bật/tắt popup Chọn Thẻ theo MatchState
            bool show = state == MatchState.BuffSelection;
            if (!show)
            {
                StopAllAnimationsAndReset();
                _panelRoot.SetActive(false);
                return;
            }

            // Bước 2: Mở panel ở trạng thái khóa input, chờ dữ liệu bộ thẻ từ HandleOfferUpdated
            StopAllAnimationsAndReset();
            _panelRoot.SetActive(true);
            _hasPlayedOpenDeal = false;
            SetAllInteractionsEnabled(false);
        }

        private void HandleOfferUpdated(IReadOnlyList<BuffCardSO> cards, int pendingPicks, int remainingRerolls, bool canClose)
        {
            // Bước 1: Luôn cập nhật thông số lượt chọn, lượt làm mới và gợi ý nút Đóng
            UpdateStatusTexts(pendingPicks, remainingRerolls, canClose);

            // Bước 2: Nếu giao diện vừa mở và chưa chạy animation xuất hiện ban đầu thì khởi chạy ngay
            if (_panelRoot.activeSelf && !_isAnimating && !_hasPlayedOpenDeal && cards != null && cards.Count > 0)
            {
                _hasPlayedOpenDeal = true;
                StartCoroutine(PlayInitialDealSequenceCoroutine(cards));
            }
        }

        private IEnumerator PlayInitialDealSequenceCoroutine(IReadOnlyList<BuffCardSO> cards)
        {
            // Bước 1: Khóa toàn bộ tương tác và chuẩn bị 3 thẻ ở trạng thái mặt sau
            _isAnimating = true;
            SetAllInteractionsEnabled(false);
            HideCardSet(_outgoingSet);

            _activeCardCount = BindCardSetAsBack(_activeSet, cards);

            // Bước 2: Lần lượt từ trái sang phải chạy animation Xuất hiện (lật từ mặt sau -> mặt trước)
            yield return StartCoroutine(PlayStaggeredAppearCoroutine(_activeSet, _activeCardCount));

            // Bước 3: Mở khóa tương tác sau khi cả 3 thẻ đều đã ở mặt trước
            _isAnimating = false;
            SetAllInteractionsEnabled(true);
        }

        private void HandleCardSelected(int slotIndex)
        {
            // Bước 1: Bỏ qua nếu đang chạy animation chuyển cảnh hoặc chỉ số không hợp lệ
            if (_isAnimating || slotIndex < 0 || slotIndex >= _activeCardCount)
            {
                return;
            }

            StartCoroutine(PlaySelectCardSequenceCoroutine(slotIndex));
        }

        private IEnumerator PlaySelectCardSequenceCoroutine(int selectedSlotIndex)
        {
            // Bước 1: Khóa toàn bộ input để bảo toàn chuỗi animation
            _isAnimating = true;
            SetAllInteractionsEnabled(false);

            LocalAudioUtility.TryPlayThrottled(_audioSource, _confirmClip, _lastPlayedSfxTimes, 0.05f, 0.85f, 1f, 1f);

            IReadOnlyList<BuffCardSO> offered = _buffDeckController.CurrentOfferedCards;
            if (offered != null && selectedSlotIndex >= 0 && selectedSlotIndex < offered.Count && offered[selectedSlotIndex] != null)
            {
                AudioClip buffClip = offered[selectedSlotIndex].VisualType switch
                {
                    BuffCardVisualType.Stat => _buffStatClip,
                    BuffCardVisualType.Utility => _buffUtilityClip,
                    _ => _buffSkillClip
                };
                LocalAudioUtility.TryPlayThrottled(_audioSource, buffClip, _lastPlayedSfxTimes, 0.05f, 0.8f, 1f, 1f);
            }

            BuffCardItemView[] currentSet = _activeSet;
            int currentCount = _activeCardCount;

            // Bước 2: 2 thẻ không được chọn chạy animation Thu hồi cùng lúc (thẻ được chọn giữ nguyên mặt trước)
            int remainingRetracts = 0;
            for (int i = 0; i < currentCount; i++)
            {
                if (i == selectedSlotIndex)
                {
                    continue;
                }

                remainingRetracts++;
                StartCoroutine(RunCardRetractCoroutine(currentSet[i], () => remainingRetracts--));
            }

            while (remainingRetracts > 0)
            {
                yield return null;
            }

            // Bước 3: Áp dụng buff và lấy bộ thẻ lượt tiếp theo (chưa tự đóng UI nếu hết lượt để chạy xong animation bay ra)
            _buffDeckController.SelectCard(selectedSlotIndex, autoCloseIfEmpty: false);
            UpdateStatusTexts(
                _buffDeckController.PendingPicks,
                _buffDeckController.RemainingRerolls,
                _buffDeckController.CanCloseSelection);

            // Bước 4: Hoán đổi bộ thẻ Active/Outgoing để 3 thẻ cũ bay ra đồng thời với 3 thẻ mới xuất hiện
            SwapCardSets();
            BuffCardItemView[] outgoingSet = _outgoingSet;
            BuffCardItemView[] incomingSet = _activeSet;

            int remainingTasks = 0;

            // Bước 4a: Cả 3 thẻ cũ bắt đầu di chuyển cùng lúc (thẻ chọn đi lên, 2 thẻ còn lại đi xuống)
            LocalAudioUtility.TryPlayThrottled(_audioSource, _cardSlideClip, _lastPlayedSfxTimes, 0.05f, 0.7f, 0.95f, 1.05f);

            for (int i = 0; i < currentCount; i++)
            {
                float targetOffsetY = i == selectedSlotIndex ? _slideUpDistance : _slideDownDistance;
                outgoingSet[i].transform.SetAsLastSibling();
                remainingTasks++;
                StartCoroutine(RunCardSlideOutAndHideCoroutine(outgoingSet[i], targetOffsetY, () => remainingTasks--));
            }

            // Bước 4b: Đồng thời hiển thị 3 thẻ mới ở mặt sau và chạy animation Xuất hiện từ trái sang phải nếu còn lượt
            IReadOnlyList<BuffCardSO> nextCards = _buffDeckController.CurrentOfferedCards;
            bool hasNextRound = _buffDeckController.PendingPicks > 0 && nextCards != null && nextCards.Count > 0;
            if (hasNextRound)
            {
                _activeCardCount = BindCardSetAsBack(incomingSet, nextCards);
                remainingTasks++;
                StartCoroutine(RunStaggeredAppearWrapperCoroutine(incomingSet, _activeCardCount, () => remainingTasks--));
            }
            else
            {
                _activeCardCount = 0;
                HideCardSet(incomingSet);
            }

            while (remainingTasks > 0)
            {
                yield return null;
            }

            // Bước 5: Mở khóa tương tác cho lượt mới hoặc đóng giao diện nếu đã hết lượt chọn
            _isAnimating = false;
            if (hasNextRound)
            {
                SetAllInteractionsEnabled(true);
            }
            else
            {
                _buffDeckController.TryCloseBuffSelection();
            }
        }

        private void HandleRerollClicked()
        {
            // Bước 1: Chặn bấm làm mới khi đang chạy animation hoặc hết lượt làm mới
            if (_isAnimating || _buffDeckController.RemainingRerolls <= 0)
            {
                return;
            }

            StartCoroutine(PlayRerollSequenceCoroutine());
        }

        private IEnumerator PlayRerollSequenceCoroutine()
        {
            // Bước 1: Khóa toàn bộ input và chạy animation Thu hồi đồng thời trên cả 3 thẻ hiện tại
            _isAnimating = true;
            SetAllInteractionsEnabled(false);

            BuffCardItemView[] currentSet = _activeSet;
            int currentCount = _activeCardCount;

            int remainingRetracts = 0;
            for (int i = 0; i < currentCount; i++)
            {
                remainingRetracts++;
                StartCoroutine(RunCardRetractCoroutine(currentSet[i], () => remainingRetracts--));
            }

            while (remainingRetracts > 0)
            {
                yield return null;
            }

            // Bước 2: Gọi BuffDeckController quay lại 3 thẻ mới
            if (!_buffDeckController.Reroll())
            {
                _isAnimating = false;
                SetAllInteractionsEnabled(true);
                yield break;
            }

            UpdateStatusTexts(
                _buffDeckController.PendingPicks,
                _buffDeckController.RemainingRerolls,
                _buffDeckController.CanCloseSelection);

            // Bước 3: Hoán đổi bộ thẻ để 3 thẻ cũ bay xuống cùng lúc 3 thẻ mới chạy animation Xuất hiện
            SwapCardSets();
            BuffCardItemView[] outgoingSet = _outgoingSet;
            BuffCardItemView[] incomingSet = _activeSet;

            int remainingTasks = 0;
            for (int i = 0; i < currentCount; i++)
            {
                outgoingSet[i].transform.SetAsLastSibling();
                remainingTasks++;
                StartCoroutine(RunCardSlideOutAndHideCoroutine(outgoingSet[i], _slideDownDistance, () => remainingTasks--));
            }

            IReadOnlyList<BuffCardSO> nextCards = _buffDeckController.CurrentOfferedCards;
            _activeCardCount = BindCardSetAsBack(incomingSet, nextCards);
            if (_activeCardCount > 0)
            {
                remainingTasks++;
                StartCoroutine(RunStaggeredAppearWrapperCoroutine(incomingSet, _activeCardCount, () => remainingTasks--));
            }

            while (remainingTasks > 0)
            {
                yield return null;
            }

            // Bước 4: Mở khóa tương tác sau khi hoàn tất làm mới
            _isAnimating = false;
            SetAllInteractionsEnabled(true);
        }

        private void HandleCloseClicked()
        {
            // Bước 1: Chỉ cho phép đóng giao diện khi không đang chạy animation
            if (_isAnimating)
            {
                return;
            }

            LocalAudioUtility.TryPlayThrottled(_audioSource, _cancelClip, _lastPlayedSfxTimes, 0.05f, 0.85f, 1f, 1f);

            _buffDeckController.TryCloseBuffSelection();
        }

        private int BindCardSetAsBack(BuffCardItemView[] cardSet, IReadOnlyList<BuffCardSO> cards)
        {
            // Bước 1: Gán dữ liệu thẻ buff cho từng slot, đặt về trạng thái nghỉ ở mặt sau và khóa bấm chọn
            BuffContext context = _buffDeckController.CreateBuffContext();
            int count = Mathf.Min(cardSet.Length, cards != null ? cards.Count : 0);

            for (int i = 0; i < cardSet.Length; i++)
            {
                bool active = i < count;
                cardSet[i].gameObject.SetActive(active);
                if (active)
                {
                    cardSet[i].Bind(i, cards[i], context, HandleCardSelected);
                    cardSet[i].CardAnimator.ResetToRestBack();
                    cardSet[i].SetInteractable(false);
                }
            }

            return count;
        }

        private IEnumerator PlayStaggeredAppearCoroutine(BuffCardItemView[] cardSet, int count)
        {
            // Bước 1: Lần lượt từ trái sang phải kích hoạt animation Xuất hiện cách nhau _appearStaggerDelay
            int remainingAppears = count;
            for (int i = 0; i < count; i++)
            {
                StartCoroutine(RunCardAppearCoroutine(cardSet[i], () => remainingAppears--));

                if (i < count - 1 && _appearStaggerDelay > 0f)
                {
                    yield return WaitUnscaledSeconds(_appearStaggerDelay);
                }
            }

            // Bước 2: Đợi tất cả các thẻ hoàn tất lật sang mặt trước
            while (remainingAppears > 0)
            {
                yield return null;
            }
        }

        private IEnumerator RunStaggeredAppearWrapperCoroutine(BuffCardItemView[] cardSet, int count, System.Action onComplete)
        {
            yield return StartCoroutine(PlayStaggeredAppearCoroutine(cardSet, count));
            onComplete?.Invoke();
        }

        private IEnumerator RunCardAppearCoroutine(BuffCardItemView cardView, System.Action onComplete)
        {
            yield return StartCoroutine(cardView.CardAnimator.PlayAppearCoroutine());
            onComplete?.Invoke();
        }

        private IEnumerator RunCardRetractCoroutine(BuffCardItemView cardView, System.Action onComplete)
        {
            yield return StartCoroutine(cardView.CardAnimator.PlayRetractCoroutine());
            onComplete?.Invoke();
        }

        private IEnumerator RunCardSlideOutAndHideCoroutine(BuffCardItemView cardView, float targetOffsetY, System.Action onComplete)
        {
            yield return StartCoroutine(cardView.CardAnimator.PlaySlideOutCoroutine(targetOffsetY, _slideOutDuration));
            cardView.gameObject.SetActive(false);
            onComplete?.Invoke();
        }

        private void UpdateStatusTexts(int pendingPicks, int remainingRerolls, bool canClose)
        {
            // Bước 1: Cập nhật text số lượt chọn, nút Làm mới và hướng dẫn nút Đóng theo ngôn ngữ
            _pendingCountText.text = LocalizationService.Get(
                $"Remaining Picks: {pendingPicks}",
                $"Lượt chọn thẻ còn lại: {pendingPicks}");
            _rerollButtonText.text = LocalizationService.Get(
                $"Reroll ({remainingRerolls})",
                $"Làm mới ({remainingRerolls})");

            if (_closeHintText != null)
            {
                _closeHintText.text = canClose
                    ? LocalizationService.Get("Ready to close", "Có thể đóng")
                    : (pendingPicks >= 8
                        ? LocalizationService.Get("Forced open (>=8 picks): pick until < 8 remain", "Đang ép mở (>=8 lượt): chọn đến khi còn < 8 lượt")
                        : LocalizationService.Get("Pick at least 1 card to unlock Close", "Chọn ít nhất 1 thẻ để mở khóa nút Đóng"));
            }

            if (!_isAnimating)
            {
                _rerollButton.interactable = remainingRerolls > 0;
                _closeButton.interactable = canClose;
            }
        }

        private void SetAllInteractionsEnabled(bool enabledState)
        {
            // Bước 1: Bật/tắt toàn bộ nút chọn thẻ trên bộ Active
            if (_activeSet != null)
            {
                for (int i = 0; i < _activeSet.Length; i++)
                {
                    if (_activeSet[i] != null)
                    {
                        _activeSet[i].SetInteractable(enabledState && i < _activeCardCount);
                    }
                }
            }

            // Bước 2: Bật/tắt nút Làm mới và nút Đóng theo điều kiện của BuffDeckController
            if (_rerollButton != null)
            {
                _rerollButton.interactable = enabledState && _buffDeckController != null && _buffDeckController.RemainingRerolls > 0;
            }

            if (_closeButton != null)
            {
                _closeButton.interactable = enabledState && _buffDeckController != null && _buffDeckController.CanCloseSelection;
            }
        }

        private void SwapCardSets()
        {
            BuffCardItemView[] temp = _activeSet;
            _activeSet = _outgoingSet;
            _outgoingSet = temp;
        }

        private void HideCardSet(BuffCardItemView[] cardSet)
        {
            if (cardSet == null)
            {
                return;
            }

            for (int i = 0; i < cardSet.Length; i++)
            {
                if (cardSet[i] != null)
                {
                    cardSet[i].gameObject.SetActive(false);
                }
            }
        }

        private void StopAllAnimationsAndReset()
        {
            // Bước 1: Dừng toàn bộ coroutine đang chạy và ẩn cả 2 bộ thẻ
            StopAllCoroutines();
            _isAnimating = false;
            _hasPlayedOpenDeal = false;
            _activeCardCount = 0;

            HideCardSet(_setA);
            HideCardSet(_setB);
        }

        private static IEnumerator WaitUnscaledSeconds(float seconds)
        {
            float elapsed = 0f;
            while (elapsed < seconds)
            {
                elapsed += Time.unscaledDeltaTime;
                yield return null;
            }
        }
    }
}
