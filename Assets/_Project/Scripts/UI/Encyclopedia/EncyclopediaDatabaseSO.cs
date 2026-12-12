using System.Collections.Generic;
using Swiping.Buffs;
using Swiping.Enemies;
using UnityEngine;

namespace Swiping.UI.Encyclopedia
{
    [CreateAssetMenu(fileName = "EncyclopediaDatabase", menuName = "Swiping/UI/Encyclopedia Database")]
    public class EncyclopediaDatabaseSO : ScriptableObject
    {
        [Header("Dữ liệu Thẻ & Kẻ địch")]
        [SerializeField] private List<BuffCardSO> _buffCards = new List<BuffCardSO>();
        [SerializeField] private List<EnemyBaseStatsSO> _enemies = new List<EnemyBaseStatsSO>();

        [Header("Giao diện Khung Thẻ")]
        [SerializeField] private BuffCardThemeSO _buffCardTheme;
        [SerializeField] private Sprite _normalEnemyCardSprite;
        [SerializeField] private Sprite _bossEnemyCardSprite;

        public IReadOnlyList<BuffCardSO> BuffCards => _buffCards;
        public IReadOnlyList<EnemyBaseStatsSO> Enemies => _enemies;
        public BuffCardThemeSO BuffCardTheme => _buffCardTheme;
        public Sprite NormalEnemyCardSprite => _normalEnemyCardSprite;
        public Sprite BossEnemyCardSprite => _bossEnemyCardSprite;

        public Sprite GetEnemyCardSprite(bool isBoss)
        {
            // Bước 1: Trả về khung thẻ tương ứng (Card 1 cho quái thường, Card 2 cho Boss)
            return isBoss ? _bossEnemyCardSprite : _normalEnemyCardSprite;
        }

        public List<SlashSkillBuffCardSO> GetSlashSkillCards()
        {
            // Bước 1: Lọc toàn bộ thẻ Kỹ năng Chém theo đúng thứ tự trong danh sách
            List<SlashSkillBuffCardSO> result = new List<SlashSkillBuffCardSO>();
            for (int i = 0; i < _buffCards.Count; i++)
            {
                if (_buffCards[i] is SlashSkillBuffCardSO slashCard)
                {
                    result.Add(slashCard);
                }
            }

            return result;
        }

        public List<SkillBuffCardSO> GetDrawSkillCards()
        {
            // Bước 1: Lọc toàn bộ thẻ Kỹ năng Vẽ theo đúng thứ tự trong danh sách
            List<SkillBuffCardSO> result = new List<SkillBuffCardSO>();
            for (int i = 0; i < _buffCards.Count; i++)
            {
                if (_buffCards[i] is SkillBuffCardSO drawCard)
                {
                    result.Add(drawCard);
                }
            }

            return result;
        }
    }
}
