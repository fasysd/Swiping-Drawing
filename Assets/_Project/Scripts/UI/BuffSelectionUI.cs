using System.Collections.Generic;
using Swiping.Buffs;
using Swiping.Core;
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
        [SerializeField] private Transform _cardsContainer;
        [SerializeField] private BuffCardItemView _cardPrefab;
        [SerializeField] private Text _pendingCountText;
        [SerializeField] private Button _rerollButton;
        [SerializeField] private Text _rerollButtonText;
        [SerializeField] private Button _closeButton;
        [SerializeField] private Text _closeHintText;

        private readonly List<BuffCardItemView> _spawnedCards = new List<BuffCardItemView>();

        private void Awake()
        {
            // Bước 1: Kiểm tra đầy đủ tham chiếu từ Inspector
            if (_matchStateController == null || _buffDeckController == null || _panelRoot == null
                || _cardsContainer == null || _cardPrefab == null || _pendingCountText == null
                || _rerollButton == null || _rerollButtonText == null || _closeButton == null)
            {
                Debug.LogError($"[{nameof(BuffSelectionUI)}] Thiếu tham chiếu trên {gameObject.name}. Hãy gán đầy đủ trong Inspector.", this);
                enabled = false;
                return;
            }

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
        }

        private void OnDisable()
        {
            // Bước 1: Hủy đăng ký sự kiện khi tắt UI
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

        private void HandleMatchStateChanged(MatchState state)
        {
            // Bước 1: Bật/tắt popup Chọn Thẻ theo MatchState
            bool show = state == MatchState.BuffSelection;
            _panelRoot.SetActive(show);

            if (show)
            {
                RefreshView(
                    _buffDeckController.CurrentOfferedCards,
                    _buffDeckController.PendingPicks,
                    _buffDeckController.RemainingRerolls,
                    _buffDeckController.CanCloseSelection);
            }
        }

        private void HandleOfferUpdated(IReadOnlyList<BuffCardSO> cards, int pendingPicks, int remainingRerolls, bool canClose)
        {
            RefreshView(cards, pendingPicks, remainingRerolls, canClose);
        }

        private void RefreshView(IReadOnlyList<BuffCardSO> cards, int pendingPicks, int remainingRerolls, bool canClose)
        {
            // Bước 1: Tạo đủ BuffCardItemView cho số thẻ được đề xuất (tối đa 3)
            while (_spawnedCards.Count < cards.Count)
            {
                BuffCardItemView item = Instantiate(_cardPrefab, _cardsContainer);
                _spawnedCards.Add(item);
            }

            BuffContext context = _buffDeckController.CreateBuffContext();
            for (int i = 0; i < _spawnedCards.Count; i++)
            {
                bool active = i < cards.Count;
                _spawnedCards[i].gameObject.SetActive(active);
                if (active)
                {
                    _spawnedCards[i].Bind(i, cards[i], context, HandleCardSelected);
                }
            }

            // Bước 2: Cập nhật số lượt còn lại, nút Làm mới và trạng thái nút Đóng
            _pendingCountText.text = $"Lượt chọn thẻ còn lại: {pendingPicks}";
            _rerollButton.interactable = remainingRerolls > 0;
            _rerollButtonText.text = $"Làm mới ({remainingRerolls})";

            _closeButton.interactable = canClose;
            if (_closeHintText != null)
            {
                _closeHintText.text = canClose
                    ? "Có thể đóng"
                    : (pendingPicks >= 8
                        ? "Đang ép mở (>=8 lượt): chọn đến khi còn < 8 lượt"
                        : "Chọn ít nhất 1 thẻ để mở khóa nút Đóng");
            }
        }

        private void HandleCardSelected(int slotIndex)
        {
            _buffDeckController.SelectCard(slotIndex);
        }

        private void HandleRerollClicked()
        {
            _buffDeckController.Reroll();
        }

        private void HandleCloseClicked()
        {
            _buffDeckController.TryCloseBuffSelection();
        }
    }
}
