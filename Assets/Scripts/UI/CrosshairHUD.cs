using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Bai25.UI
{
    /// <summary>
    /// HUD tối giản: chấm tròn crosshair giữa màn hình, dòng gợi ý tương tác [E] / giữ chuột trái,
    /// và bảng hướng dẫn khi nhìn/bấm E vào bảng đen.
    /// </summary>
    public sealed class CrosshairHUD : MonoBehaviour
    {
        [SerializeField] private Image crosshairDot;
        [SerializeField] private TMP_Text promptText;
        [SerializeField] private GameObject guideOverlay;
        [SerializeField] private TMP_Text guideText;

        public bool IsGuideOpen => guideOverlay != null && guideOverlay.activeSelf;

        public void Configure(Image dot, TMP_Text prompt, GameObject overlay, TMP_Text guide)
        {
            crosshairDot = dot;
            promptText = prompt;
            guideOverlay = overlay;
            guideText = guide;

            SetPrompt(string.Empty);
            SetGuideVisible(false);
        }

        public void SetPrompt(string text)
        {
            if (promptText == null)
            {
                return;
            }

            promptText.text = text ?? string.Empty;
            promptText.enabled = !string.IsNullOrEmpty(text);
        }

        public void ToggleGuide()
        {
            SetGuideVisible(!IsGuideOpen);
        }

        public void SetGuideVisible(bool visible)
        {
            if (guideOverlay != null)
            {
                guideOverlay.SetActive(visible);
            }

            if (visible && guideText != null)
            {
                guideText.text =
                    "HƯỚNG DẪN THÍ NGHIỆM BÀI 25\n\n" +
                    "1. Đo cường độ dòng điện (I):\n" +
                    "   - Chọn pin (1,5 V / 3 V / 6 V) bằng phím [E] hoặc kéo thả vào khe pin.\n" +
                    "   - Đóng công tắc [E] để bật đèn và xem số đo trên Ampe kế (I = U / 12 Ω).\n\n" +
                    "2. Đo hiệu điện thế (U):\n" +
                    "   - Đặt Vôn kế vào ô đo trên bảng mạch và đọc giá trị hiệu điện thế (V).\n\n" +
                    "Điều khiển: WASD di chuyển | Shift chạy | Click để xoay góc nhìn | Esc nhả chuột | Giữ chuột trái để cầm/thả vật | [E] đóng bảng.";
            }
        }
    }
}
