using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace Bai25.UI
{
    // Coordinates are relative to the centre of the panel, in canvas units.
    internal static class InspectorLayout
    {
        public static readonly Color Ink = new Color32(13, 30, 46, 255);
        public static readonly Color Slate = new Color32(38, 64, 84, 255);
        public static readonly Color Muted = new Color32(198, 219, 235, 255);
        public static readonly Color Mint = new Color32(98, 240, 201, 255);
        public static readonly Color Gold = new Color32(255, 212, 124, 255);

        public static RectTransform Box(Transform parent, string name, float x, float y, float w, float h)
        {
            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.sizeDelta = new Vector2(w, h);
            rect.anchoredPosition = new Vector2(x, y);
            return rect;
        }

        public static T Fill<T>(Transform parent, string name, Color color) where T : Graphic
        {
            var rect = Box(parent, name, 0, 0, 0, 0);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            var graphic = rect.gameObject.AddComponent<T>();
            graphic.color = color;
            return graphic;
        }

        public static TextMeshProUGUI Label(Transform parent, string text, float x, float y,
            float w, float h, int size, Color color, bool bold = false, TextAlignmentOptions align = TextAlignmentOptions.Left)
        {
            var label = Box(parent, "Text", x, y, w, h).gameObject.AddComponent<TextMeshProUGUI>();
            label.fontSize = size;
            label.color = color;
            label.fontStyle = bold ? FontStyles.Bold : FontStyles.Normal;
            label.alignment = align;
            label.textWrappingMode = TextWrappingModes.Normal;
            label.raycastTarget = false;
            label.text = text;
            return label;
        }

        public static Button Action(Transform parent, string text, float x, float y, float width,
            UnityAction onClick, bool primary = false)
        {
            var rect = Box(parent, text, x, y, width, 48);
            var image = rect.gameObject.AddComponent<Image>();
            image.color = primary ? Mint : Slate;
            var button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            button.onClick.AddListener(onClick);
            Label(rect, text, 0, 0, width - 6, 48, 20, primary ? Ink : Color.white, true, TextAlignmentOptions.Center);
            return button;
        }

        public static Slider Range(Transform parent)
        {
            var area = Box(parent, "Range", 0, 0, 294, 48);
            area.gameObject.AddComponent<Image>().color = Color.clear;
            var track = Box(area, "Track", 0, 0, 294, 9);
            track.gameObject.AddComponent<Image>().color = Slate;
            var fill = Fill<Image>(track, "Fill", Mint);
            var handle = Box(area, "Thumb", 0, 0, 20, 34).gameObject.AddComponent<Image>();
            var slider = area.gameObject.AddComponent<Slider>();
            slider.wholeNumbers = true;
            slider.fillRect = fill.rectTransform;
            slider.handleRect = handle.rectTransform;
            handle.rectTransform.sizeDelta = new Vector2(20, -14);
            slider.targetGraphic = handle;
            return slider;
        }

        public static TMP_InputField Number(Transform parent)
        {
            var rect = Box(parent, "Setting", 107, 61, 122, 48);
            var image = rect.gameObject.AddComponent<Image>();
            image.color = Color.white;
            var field = rect.gameObject.AddComponent<TMP_InputField>();
            var viewport = Box(rect, "Viewport", 0, 0, 112, 46);
            viewport.gameObject.AddComponent<RectMask2D>();
            var label = Label(viewport, "", 0, 0, 112, 46, 25, Ink, true, TextAlignmentOptions.Center);
            label.richText = false;
            field.textViewport = viewport;
            field.textComponent = label;
            field.targetGraphic = image;
            field.lineType = TMP_InputField.LineType.SingleLine;
            field.characterLimit = 6;
            field.keyboardType = TouchScreenKeyboardType.DecimalPad;
            return field;
        }
    }
}
