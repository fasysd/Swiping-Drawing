using Swiping.Drawing;
using UnityEngine;

namespace Swiping.Skills
{
    [CreateAssetMenu(fileName = "DrawSkillData", menuName = "Swiping/Skills/Draw Skill Data")]
    public class DrawSkillDataSO : ScriptableObject
    {
        [Header("Định danh & Hiển thị")]
        [SerializeField] private string _skillId = "ink_ward";
        [SerializeField] private string _displayName = "Vòng Hộ Thân";
        [SerializeField] private string _shapeLabel = "O";
        [SerializeField] private Color _accentColor = new Color(0.25f, 0.75f, 1f, 1f);
        [SerializeField] private Sprite _icon;
        [SerializeField] private int _sortOrder;

        [Header("Nhận diện & Thực thi")]
        [SerializeField] private GestureTemplateSO _gestureTemplate;
        [SerializeField] private DrawSkillInstanceBase _skillPrefab;
        [SerializeField] private float _baseCooldown = 4f;
        [SerializeField] private float _minWorldSize = 2f;
        [SerializeField] private float _maxWorldSize = 6f;

        public string SkillId => _skillId;
        public string DisplayName => _displayName;
        public string ShapeLabel => _shapeLabel;
        public Color AccentColor => _accentColor;
        public Sprite Icon => _icon;
        public int SortOrder => _sortOrder;
        public GestureTemplateSO GestureTemplate => _gestureTemplate;
        public DrawSkillInstanceBase SkillPrefab => _skillPrefab;
        public float BaseCooldown => _baseCooldown;
        public float MinWorldSize => _minWorldSize;
        public float MaxWorldSize => _maxWorldSize;
    }
}
