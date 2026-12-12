using Swiping.Core.Localization;
using UnityEngine;

namespace Swiping.Enemies
{
    [CreateAssetMenu(fileName = "EnemyBaseStats", menuName = "Swiping/Enemies/Base Stats")]
    public class EnemyBaseStatsSO : ScriptableObject
    {
        [Header("Thông tin Cơ bản")]
        [SerializeField] private string _enemyName = "Dummy Bao Cát";
        [SerializeField] private float _baseHP = 120f;
        [SerializeField] private float _baseATK = 12f;
        [SerializeField] private float _baseArmor = 10f;
        [SerializeField] private float _moveSpeed = 0f;

        [Header("Thông tin Tra cứu")]
        [SerializeField] private Sprite _faceset;
        [SerializeField] private bool _isBoss;
        [SerializeField] [TextArea(3, 6)] private string _combatMechanicDescription;
        [SerializeField] [TextArea(3, 6)] private string _combatMechanicDescriptionEn;

        public string EnemyName => _enemyName;
        public float BaseHP => _baseHP;
        public float BaseATK => _baseATK;
        public float BaseArmor => _baseArmor;
        public float MoveSpeed => _moveSpeed;
        public Sprite Faceset => _faceset;
        public bool IsBoss => _isBoss;
        public string CombatMechanicDescription => LocalizationService.CurrentLanguage == GameLanguage.English && !string.IsNullOrWhiteSpace(_combatMechanicDescriptionEn)
            ? _combatMechanicDescriptionEn
            : _combatMechanicDescription;
    }
}
