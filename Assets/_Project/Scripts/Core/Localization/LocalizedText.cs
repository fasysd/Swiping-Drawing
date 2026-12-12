using UnityEngine;
using UnityEngine.UI;

namespace Swiping.Core.Localization
{
    public class LocalizedText : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private Text _targetText;

        [Header("Localized Strings")]
        [SerializeField] [TextArea(1, 4)] private string _englishText;
        [SerializeField] [TextArea(1, 4)] private string _vietnameseText;

        private void Awake()
        {
            // Bước 1: Kiểm tra tham chiếu Text bắt buộc từ Inspector
            if (_targetText == null)
            {
                Debug.LogError($"[{nameof(LocalizedText)}] Thiếu tham chiếu _targetText trên {gameObject.name}. Hãy gán trong Inspector.", this);
                enabled = false;
                return;
            }
        }

        private void OnEnable()
        {
            // Bước 1: Lắng nghe sự kiện đổi ngôn ngữ và đồng bộ nội dung ngay lập tức
            LocalizationService.OnLanguageChanged += HandleLanguageChanged;
            ApplyCurrentLanguage();
        }

        private void OnDisable()
        {
            // Bước 1: Hủy đăng ký sự kiện khi tắt object
            LocalizationService.OnLanguageChanged -= HandleLanguageChanged;
        }

        public void SetTexts(string englishText, string vietnameseText)
        {
            // Bước 1: Cập nhật cặp chuỗi đa ngôn ngữ từ bên ngoài và làm mới hiển thị
            _englishText = englishText;
            _vietnameseText = vietnameseText;
            if (enabled && _targetText != null)
            {
                ApplyCurrentLanguage();
            }
        }

        private void HandleLanguageChanged(GameLanguage _)
        {
            ApplyCurrentLanguage();
        }

        private void ApplyCurrentLanguage()
        {
            // Bước 1: Hiển thị văn bản tương ứng theo ngôn ngữ hiện tại (dự phòng sang bản còn lại nếu trống)
            if (LocalizationService.CurrentLanguage == GameLanguage.English)
            {
                _targetText.text = !string.IsNullOrEmpty(_englishText) ? _englishText : _vietnameseText;
            }
            else
            {
                _targetText.text = !string.IsNullOrEmpty(_vietnameseText) ? _vietnameseText : _englishText;
            }
        }
    }
}
