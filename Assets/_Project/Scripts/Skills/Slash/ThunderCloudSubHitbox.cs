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

        public void PrepareForReuse()
        {
            // Bước 1: Bật lại cả 2 GameObject vùng va chạm con khi lấy đám mây từ Pool ra tái sử dụng
            if (_damageZone != null && !_damageZone.gameObject.activeSelf)
            {
                _damageZone.gameObject.SetActive(true);
            }

            if (_detectionZone != null && !_detectionZone.gameObject.activeSelf)
            {
                _detectionZone.gameObject.SetActive(true);
            }
        }

        public void DeactivateAndFlush()
        {
            // Bước 1: Xả sạch danh sách mục tiêu đang theo dõi trên cả 2 vùng va chạm trước khi trả về Pool
            if (_damageZone != null)
            {
                _damageZone.DeactivateAndFlush();
            }

            if (_detectionZone != null)
            {
                _detectionZone.DeactivateAndFlush();
            }
        }
    }
}
