using System.Collections.Generic;
using Swiping.Enemies;
using UnityEngine;
using UnityEngine.UI;

namespace Swiping.UI.Encyclopedia
{
    public class EncyclopediaEnemiesTabView : MonoBehaviour
    {
        [Header("Scroll & Content")]
        [SerializeField] private ScrollRect _verticalScrollRect;
        [SerializeField] private RectTransform _contentRoot;

        [Header("Section Containers")]
        [SerializeField] private RectTransform _normalEnemiesGridContainer;
        [SerializeField] private RectTransform _bossEnemiesGridContainer;

        [Header("Prefab")]
        [SerializeField] private CardDisplayView _cardPrefab;

        private bool _isBuilt;

        private void Awake()
        {
            // Bước 1: Kiểm tra đầy đủ tham chiếu UI và Prefab từ Inspector
            if (_verticalScrollRect == null || _contentRoot == null
                || _normalEnemiesGridContainer == null || _bossEnemiesGridContainer == null
                || _cardPrefab == null)
            {
                Debug.LogError($"[{nameof(EncyclopediaEnemiesTabView)}] Thiếu tham chiếu UI hoặc Prefab trên {gameObject.name}. Hãy gán đầy đủ trong Inspector.", this);
                enabled = false;
                return;
            }
        }

        public void BuildIfNeeded(EncyclopediaDatabaseSO database)
        {
            // Bước 1: Chỉ khởi tạo danh sách kẻ địch một lần duy nhất
            if (_isBuilt || database == null)
            {
                return;
            }

            _isBuilt = true;
            IReadOnlyList<EnemyBaseStatsSO> enemies = database.Enemies;

            // Bước 2: Sinh thẻ cho từng kẻ địch, phân tách Quái thường (Card_1) và Boss (Card_2)
            for (int i = 0; i < enemies.Count; i++)
            {
                EnemyBaseStatsSO enemy = enemies[i];
                if (enemy == null)
                {
                    continue;
                }

                RectTransform targetContainer = enemy.IsBoss ? _bossEnemiesGridContainer : _normalEnemiesGridContainer;
                Sprite frameSprite = database.GetEnemyCardSprite(enemy.IsBoss);

                CardDisplayView cardView = Instantiate(_cardPrefab, targetContainer);
                cardView.BindEnemyCard(enemy, frameSprite);
                cardView.SetClickCallback(null);
                cardView.SetSelectedHighlight(false);
            }

            // Bước 3: Tính lại bố cục và cuộn về đầu trang
            RefreshLayoutAndResetScroll();
        }

        public void RefreshLayoutAndResetScroll()
        {
            // Bước 1: Cập nhật lại kích thước các nhóm lưới và đưa thanh cuộn về trên cùng
            LayoutRebuilder.ForceRebuildLayoutImmediate(_normalEnemiesGridContainer);
            LayoutRebuilder.ForceRebuildLayoutImmediate(_bossEnemiesGridContainer);
            LayoutRebuilder.ForceRebuildLayoutImmediate(_contentRoot);
            _verticalScrollRect.verticalNormalizedPosition = 1f;
        }
    }
}
