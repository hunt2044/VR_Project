using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Bai25.UI
{
    /// <summary>
    /// Displays the center reticle and the current interaction prompt.
    /// </summary>
    public sealed class CrosshairHUD : MonoBehaviour
    {
        [SerializeField] private Image crosshairDot;
        [SerializeField] private TMP_Text promptText;

        public void Configure(Image dot, TMP_Text prompt)
        {
            crosshairDot = dot;
            promptText = prompt;
            SetPrompt(string.Empty);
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
    }
}
