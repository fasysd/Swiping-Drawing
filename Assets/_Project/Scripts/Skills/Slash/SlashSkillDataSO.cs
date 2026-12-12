using UnityEngine;

namespace Swiping.Skills.Slash
{
    [CreateAssetMenu(fileName = "SlashSkillData", menuName = "Swiping/Skills/Slash Skill Data")]
    public class SlashSkillDataSO : ScriptableObject
    {
        [Header("Định danh & Hiển thị")]
        [SerializeField] private string _skillId = "slash_skill";
        [SerializeField] private string _displayName = "Kỹ Năng Chém";
        [SerializeField] private string _shapeLabel = "S";
        [SerializeField] private Color _accentColor = new Color(1f, 0.45f, 0.2f, 1f);
        [SerializeField] private Sprite _icon;
        [SerializeField] private int _sortOrder;

        [Header("Thực thi")]
        [SerializeField] private SlashSkillInstanceBase _skillPrefab;

        public string SkillId => _skillId;
        public string DisplayName => _displayName;
        public string ShapeLabel => _shapeLabel;
        public Color AccentColor => _accentColor;
        public Sprite Icon => _icon;
        public int SortOrder => _sortOrder;
        public SlashSkillInstanceBase SkillPrefab => _skillPrefab;
    }
}
