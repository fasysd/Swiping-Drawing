using System;
using UnityEngine;

namespace Swiping.Core.Localization
{
    public static class LocalizationService
    {
        public const string LanguagePrefKey = "Swiping_GameLanguage";

        private static bool _isInitialized;
        private static GameLanguage _currentLanguage = GameLanguage.English;

        public static GameLanguage CurrentLanguage
        {
            get
            {
                EnsureInitialized();
                return _currentLanguage;
            }
        }

        public static event Action<GameLanguage> OnLanguageChanged;

        public static void SetLanguage(GameLanguage language)
        {
            // Bước 1: Đảm bảo đã tải ngôn ngữ đã lưu trước khi so sánh thay đổi
            EnsureInitialized();
            if (_currentLanguage == language)
            {
                return;
            }

            // Bước 2: Cập nhật ngôn ngữ mới, lưu vào PlayerPrefs và thông báo cho toàn bộ UI
            _currentLanguage = language;
            PlayerPrefs.SetInt(LanguagePrefKey, (int)_currentLanguage);
            PlayerPrefs.Save();
            OnLanguageChanged?.Invoke(_currentLanguage);
        }

        public static void ToggleNextLanguage()
        {
            // Bước 1: Chuyển luân phiên theo thứ tự Tiếng Anh -> Tiếng Việt -> Tiếng Anh
            GameLanguage next = CurrentLanguage == GameLanguage.English
                ? GameLanguage.Vietnamese
                : GameLanguage.English;
            SetLanguage(next);
        }

        public static string Get(string englishText, string vietnameseText)
        {
            // Bước 1: Trả về chuỗi tương ứng với ngôn ngữ hiện tại
            return CurrentLanguage == GameLanguage.English ? englishText : vietnameseText;
        }

        private static void EnsureInitialized()
        {
            if (_isInitialized)
            {
                return;
            }

            // Bước 1: Lần đầu mở game mặc định là Tiếng Anh (0)
            int saved = PlayerPrefs.GetInt(LanguagePrefKey, (int)GameLanguage.English);
            _currentLanguage = Enum.IsDefined(typeof(GameLanguage), saved)
                ? (GameLanguage)saved
                : GameLanguage.English;
            _isInitialized = true;
        }
    }
}
