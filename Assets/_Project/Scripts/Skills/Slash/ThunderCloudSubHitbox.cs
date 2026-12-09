using UnityEngine;

namespace Swiping.Skills.Slash
{
    public class ThunderCloudSubHitbox : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private SlashSkillSubHitbox _damageZone;
        [SerializeField] private SlashSkillSubHitbox _detectionZone;

        public SlashSkillSubHitbox DamageZone => _damageZone;
        public SlashSkillSubHitbox DetectionZone => _detectionZone;

        private void Awake()
        {
            // Bước 1: Kiểm tra 2 vùng va chạm (gây sát thương & dò tìm mục tiêu) bắt buộc từ Inspector
            if (_damageZone == null || _detectionZone == null)
            {
                Debug.LogError($"[{nameof(ThunderCloudSubHitbox)}] Thiếu _damageZone hoặc _detectionZone trên {gameObject.name}. Hãy gán đầy đủ trong Inspector.", this);
                enabled = false;
            }
        }
    }
}
