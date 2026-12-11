using UnityEngine;

namespace Swiping.Buffs
{
    [CreateAssetMenu(fileName = "BuffCardTheme", menuName = "Swiping/Buffs/Buff Card Theme")]
    public class BuffCardThemeSO : ScriptableObject
    {
        [Header("Card Sprites")]
        [SerializeField] private Sprite _cardBackSprite;
        [SerializeField] private Sprite _statFrontSprite;
        [SerializeField] private Sprite _slashSkillFrontSprite;
        [SerializeField] private Sprite _drawSkillFrontSprite;
        [SerializeField] private Sprite _utilityFrontSprite;

        public Sprite CardBackSprite => _cardBackSprite;

        public Sprite GetFrontSprite(BuffCardVisualType visualType)
        {
            // Bước 1: Trả về sprite mặt trước tương ứng với loại hiển thị của thẻ buff
            switch (visualType)
            {
                case BuffCardVisualType.Stat:
                    return _statFrontSprite;
                case BuffCardVisualType.SlashSkill:
                    return _slashSkillFrontSprite;
                case BuffCardVisualType.DrawSkill:
                    return _drawSkillFrontSprite;
                case BuffCardVisualType.Utility:
                    return _utilityFrontSprite;
                default:
                    return _statFrontSprite;
            }
        }
    }
}
