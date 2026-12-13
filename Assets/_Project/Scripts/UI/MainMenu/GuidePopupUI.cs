using Swiping.Core.Localization;
using UnityEngine;
using UnityEngine.UI;

namespace Swiping.UI.MainMenu
{
    public class GuidePopupUI : MonoBehaviour
    {
        [Header("UI References")]
        [SerializeField] private GameObject _panelRoot;
        [SerializeField] private Text _guideBodyText;
        [SerializeField] private ScrollRect _guideScrollRect;
        [SerializeField] private Button _closeButton;

        [Header("Nội dung Hướng dẫn (English)")]
        [SerializeField] [TextArea(12, 30)] private string _guideContentEn =
            "=== GAMEPLAY GUIDE ===\n\n" +
            "1. BASIC CONTROLS\n" +
            "- Move: Press W / A / S / D or Arrow keys for 8-directional movement.\n" +
            "- Pause: Press Esc to open or close the pause menu.\n\n" +
            "2. SLASH MECHANIC\n" +
            "- Hold Left Mouse Button and swipe in any direction to perform melee slashes.\n" +
            "- Double-click Left Mouse Button to toggle Auto-Slash mode.\n" +
            "- Unlocking Slash Skill Cards grants a chance to trigger bonus skill effects on hit or on enemy kill.\n\n" +
            "3. DRAW SKILL MECHANIC\n" +
            "- Hold Right Mouse Button to slow time (Bullet Time) and draw a gesture shape on screen.\n" +
            "- Available shapes: Circle (O), Triangle (Δ), Z-Shape (Z), Star (★), and Ampersand (&).\n" +
            "- Drawing consumes Ink based on stroke length; failed gestures refund 50% of the Ink spent.\n\n" +
            "4. TIME SLOW MECHANIC\n" +
            "- Hold Space to slow down the entire game (monsters, player, and skills) to 10% speed.\n" +
            "- Sustaining Time Slow drains Ink each real-time second; every 5 seconds held, the Ink drain rate increases by x1.25 from the base rate (e.g., x1.25 after 5s, x1.25 x 1.25 after 10s).\n" +
            "- Releasing Space, running out of Ink, or entering Draw/Pause resets the Ink drain rate back to normal.\n\n" +
            "5. UPGRADE CARDS & LEVELING\n" +
            "- Leveling up or defeating Bosses grants Buff Card picks.\n" +
            "- Press Tab or E when you have pending picks to choose 1 of 3 cards (Stat, Slash Skill, Draw Skill, or Utility).\n" +
            "- Reaching 8 unspent picks automatically opens the card selection screen.\n\n" +
            "6. MAIN MENU PREPARATION\n" +
            "- Click the 2 card slots on the right to choose 1 starting Slash Card and 1 starting Draw Card (at Lv.1), or abandon them.\n" +
            "- Open the Encyclopedia to inspect all cards by level and view enemy/Boss combat mechanics.";

        [Header("Nội dung Hướng dẫn (Tiếng Việt)")]
        [SerializeField] [TextArea(12, 30)] private string _guideContent =
            "=== HƯỚNG DẪN CHƠI GAME ===\n\n" +
            "1. ĐIỀU KHIỂN CƠ BẢN\n" +
            "- Di chuyển: Nhấn W / A / S / D hoặc các phím Mũi tên để di chuyển 8 hướng.\n" +
            "- Tạm dừng: Nhấn phím Esc để mở/đóng tạm dừng.\n\n" +
            "2. CƠ CHẾ CHÉM (SLASH)\n" +
            "- Giữ Chuột trái và vuốt theo hướng mong muốn để tung đòn chém cận chiến.\n" +
            "- Nhấn đúp Chuột trái (Double-click) để bật hoặc tắt chế độ tự động chém (Auto-Slash).\n" +
            "- Khi mở khóa Thẻ Kỹ Năng Chém, các đòn chém trúng mục tiêu hoặc hạ gục kẻ địch sẽ có xác suất kích hoạt hiệu ứng kỹ năng đi kèm.\n\n" +
            "3. CƠ CHẾ VẼ KỸ NĂNG (DRAW)\n" +
            "- Giữ Chuột phải để tạm ngưng thời gian (Bullet Time) và vẽ hình mẫu lên màn hình.\n" +
            "- Các hình mẫu kỹ năng gồm: Tròn (O), Tam Giác (Δ), Chữ Z (Z), Ngôi Sao (★), và Ký tự (&).\n" +
            "- Vẽ tiêu tốn Mực (Ink) theo độ dài nét vẽ; nếu vẽ không khớp hình mẫu sẽ được hoàn lại 50% lượng mực đã dùng.\n\n" +
            "4. CƠ CHẾ GIẢM TỐC THỜI KHÔNG (TIME SLOW)\n" +
            "- Giữ phím Space để làm chậm toàn bộ trận đấu (quái vật, nhân vật và kỹ năng) xuống còn 10% tốc độ.\n" +
            "- Duy trì giảm tốc sẽ tiêu hao Mực mỗi giây thực; cứ mỗi 5 giây giữ liên tục, mức tiêu hao mực tăng x1.25 so với gốc (sau 5s là x1.25, sau 10s là x1.25 x 1.25...).\n" +
            "- Khi thả phím Space, cạn mực hoặc chuyển sang Vẽ/Tạm dừng, mức tiêu hao sẽ reset về ban đầu.\n\n" +
            "5. THẺ NÂNG CẤP & CHỌN THẺ\n" +
            "- Mỗi lần lên cấp hoặc hạ gục Boss, bạn nhận thêm lượt chọn thẻ nâng cấp.\n" +
            "- Nhấn phím Tab hoặc E khi có lượt để mở giao diện chọn 1 trong 3 thẻ (Chỉ số, Kỹ năng Chém, Kỹ năng Vẽ, Tiện ích).\n" +
            "- Nếu tích lũy đạt 8 lượt chọn chưa dùng, giao diện chọn thẻ sẽ tự động ép mở.\n\n" +
            "6. CHUẨN BỊ TRƯỚC TRẬN TẠI MAIN MENU\n" +
            "- Bấm vào 2 ô thẻ bên phải màn hình để chọn sẵn 1 Thẻ Kỹ Năng Chém và 1 Thẻ Kỹ Năng Vẽ khởi đầu (ở Cấp 1) hoặc chọn Từ bỏ.\n" +
            "- Bấm nút Tra cứu để xem toàn bộ danh sách thẻ bài theo từng cấp độ và thông tin cơ chế của từng Quái vật / Boss.";

        public bool IsOpen => _panelRoot != null && _panelRoot.activeSelf;

        private void Awake()
        {
            // Bước 1: Kiểm tra đầy đủ tham chiếu UI bắt buộc từ Inspector
            if (_panelRoot == null || _guideBodyText == null || _guideScrollRect == null || _closeButton == null)
            {
                Debug.LogError($"[{nameof(GuidePopupUI)}] Thiếu tham chiếu UI bắt buộc trên {gameObject.name}. Hãy gán đầy đủ trong Inspector.", this);
                enabled = false;
                return;
            }

            // Bước 2: Ẩn hộp thoại Hướng dẫn khi mới khởi chạy MainMenu
            _panelRoot.SetActive(false);
        }

        private void OnEnable()
        {
            // Bước 1: Đăng ký sự kiện bấm nút Đóng
            if (_closeButton != null)
            {
                _closeButton.onClick.AddListener(Close);
            }
        }

        private void OnDisable()
        {
            // Bước 1: Hủy đăng ký sự kiện khi tắt component
            if (_closeButton != null)
            {
                _closeButton.onClick.RemoveListener(Close);
            }
        }

        public void Open()
        {
            // Bước 1: Hiển thị hộp thoại và gán nội dung văn bản hướng dẫn theo ngôn ngữ hiện tại
            _panelRoot.SetActive(true);
            string selectedGuide = LocalizationService.CurrentLanguage == GameLanguage.English && !string.IsNullOrWhiteSpace(_guideContentEn)
                ? _guideContentEn
                : _guideContent;

            _guideBodyText.text = string.IsNullOrEmpty(selectedGuide)
                ? LocalizationService.Get("No guide content available.", "Chưa có nội dung hướng dẫn.")
                : selectedGuide;

            // Bước 2: Tính lại kích thước Content và đưa thanh cuộn về đầu
            if (_guideScrollRect.content != null)
            {
                LayoutRebuilder.ForceRebuildLayoutImmediate(_guideScrollRect.content);
            }

            _guideScrollRect.verticalNormalizedPosition = 1f;
        }

        public void Close()
        {
            // Bước 1: Đóng hộp thoại Hướng dẫn
            if (_panelRoot != null)
            {
                _panelRoot.SetActive(false);
            }
        }
    }
}
