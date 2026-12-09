using Swiping.Skills;
using Swiping.Skills.Slash;
using UnityEngine;
using UnityEngine.UI;

namespace Swiping.UI
{
    public class SkillSlotView : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private Image _backgroundImage;
        [SerializeField] private Image _cooldownFillImage;
        [SerializeField] private Text _shapeLabelText;
        [SerializeField] private Text _skillLevelText;
        [SerializeField] private Text _cooldownText;

        private void Awake()
        {
            // Bước 1: Kiểm tra các thành phần hiển thị bắt buộc của ô kỹ năng
            if (_backgroundImage == null || _cooldownFillImage == null || _shapeLabelText == null || _skillLevelText == null || _cooldownText == null)
            {
                Debug.LogError($"[{nameof(SkillSlotView)}] Thiếu tham chiếu UI trên {gameObject.name}. Hãy gán đầy đủ trong Inspector.", this);
                enabled = false;
                return;
            }
        }

        public void Bind(UnlockedSkillSnapshot snapshot)
        {
            // Bước 1: Hiển thị ký hiệu hình vẽ, cấp thẻ (1..5) và màu nhận diện của kỹ năng
            if (snapshot.SkillData == null)
            {
                return;
            }

            _shapeLabelText.text = snapshot.SkillData.ShapeLabel;
            _skillLevelText.text = $"Lv.{snapshot.CardCount}";

            Color accent = snapshot.SkillData.AccentColor;
            accent.a = 0.28f;
            _backgroundImage.color = accent;

            // Bước 2: Cập nhật lớp phủ và chữ thời gian hồi chiêu
            bool onCooldown = snapshot.CooldownRemaining > 0.01f;
            _cooldownFillImage.enabled = onCooldown;
            _cooldownFillImage.fillAmount = onCooldown && snapshot.TotalCooldown > 0f
                ? Mathf.Clamp01(snapshot.CooldownRemaining / snapshot.TotalCooldown)
                : 0f;

            _cooldownText.text = onCooldown ? $"{snapshot.CooldownRemaining:F1}s" : "READY";
        }

        public void Bind(UnlockedSlashSkillSnapshot snapshot)
        {
            // Bước 1: Hiển thị ký hiệu, cấp thẻ (1..5) và màu nhận diện của kỹ năng chém
            if (snapshot.SkillData == null)
            {
                return;
            }

            _shapeLabelText.text = snapshot.SkillData.ShapeLabel;
            _skillLevelText.text = $"Lv.{snapshot.CardCount}";

            Color accent = snapshot.SkillData.AccentColor;
            accent.a = 0.28f;
            _backgroundImage.color = accent;

            // Bước 2: Kỹ năng chém tồn tại vĩnh viễn dạng bị động nên không có lớp phủ hồi chiêu
            _cooldownFillImage.enabled = false;
            _cooldownFillImage.fillAmount = 0f;
            _cooldownText.text = "PASSIVE";
        }
    }
}
