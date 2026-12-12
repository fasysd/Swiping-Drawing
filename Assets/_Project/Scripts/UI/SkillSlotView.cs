using Swiping.Skills;
using Swiping.Skills.Slash;
using UnityEngine;
using UnityEngine.UI;

namespace Swiping.UI
{
    public class SkillSlotView : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private Image _frameImage;
        [SerializeField] private Image _iconImage;
        [SerializeField] private Image _cooldownOverlayImage;
        [SerializeField] private Text _cooldownText;
        [SerializeField] private Text _skillLevelText;

        private void Awake()
        {
            // Bước 1: Kiểm tra đầy đủ tham chiếu UI bắt buộc của ô kỹ năng từ Inspector
            if (_frameImage == null || _iconImage == null || _cooldownOverlayImage == null || _cooldownText == null)
            {
                Debug.LogError($"[{nameof(SkillSlotView)}] Thiếu tham chiếu UI bắt buộc trên {gameObject.name}. Hãy gán đầy đủ trong Inspector.", this);
                enabled = false;
                return;
            }
        }

        public void Bind(UnlockedSkillSnapshot snapshot)
        {
            // Bước 1: Hiển thị Icon, cấp thẻ và trạng thái hồi chiêu cho kỹ năng Vẽ
            if (snapshot.SkillData == null)
            {
                return;
            }

            BindCommon(
                snapshot.SkillData.Icon,
                snapshot.CardCount,
                snapshot.CooldownRemaining,
                snapshot.TotalCooldown);
        }

        public void Bind(UnlockedSlashSkillSnapshot snapshot)
        {
            // Bước 1: Hiển thị Icon, cấp thẻ và trạng thái hồi chiêu cho kỹ năng Chém
            if (snapshot.SkillData == null)
            {
                return;
            }

            BindCommon(
                snapshot.SkillData.Icon,
                snapshot.CardCount,
                snapshot.CooldownRemaining,
                snapshot.TotalCooldown);
        }

        private void BindCommon(Sprite icon, int cardCount, float cooldownRemaining, float totalCooldown)
        {
            // Bước 1: Gán biểu tượng kỹ năng (giữ tỉ lệ chuẩn)
            if (icon != null)
            {
                _iconImage.sprite = icon;
                _iconImage.enabled = true;
                _iconImage.preserveAspect = true;
            }
            else
            {
                _iconImage.sprite = null;
                _iconImage.enabled = false;
            }

            // Bước 2: Hiển thị cấp độ thẻ nếu có text cấp độ
            if (_skillLevelText != null)
            {
                _skillLevelText.text = $"Lv.{cardCount}";
            }

            // Bước 3: Bật lớp phủ mờ màu đen và đếm thời gian hồi còn lại khi kỹ năng đang CD
            bool onCooldown = cooldownRemaining > 0.05f;
            _cooldownOverlayImage.enabled = onCooldown;
            _cooldownOverlayImage.fillAmount = onCooldown && totalCooldown > 0f
                ? Mathf.Clamp01(cooldownRemaining / totalCooldown)
                : (onCooldown ? 1f : 0f);

            _cooldownText.enabled = onCooldown;
            _cooldownText.text = onCooldown ? $"{cooldownRemaining:F1}s" : string.Empty;
        }
    }
}
