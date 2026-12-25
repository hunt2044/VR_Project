using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Bai25.UI
{
    public sealed class ChalkboardStyle
    {
        public static readonly Color ChalkWhite = new Color(0.95f, 0.96f, 0.94f, 1f);
        public static readonly Color ChalkGold = new Color(0.97f, 0.85f, 0.42f, 1f);
        public static readonly Color ChalkGreen = new Color(0.43f, 0.92f, 0.61f, 1f);
        public static readonly Color ChalkWarn = new Color(1.00f, 0.82f, 0.40f, 1f);
        public static readonly Color ChalkError = new Color(1.00f, 0.48f, 0.44f, 1f);
        public static readonly Color AccentGreen = new Color(0.18f, 0.56f, 0.36f, 1f);
        public static readonly Color AccentBlue = new Color(0.20f, 0.44f, 0.62f, 1f);
        public static readonly Color AccentAmber = new Color(0.72f, 0.50f, 0.16f, 1f);
        public static readonly Color AccentWood = new Color(0.46f, 0.30f, 0.17f, 1f);
        public static readonly Color RowLabelBg = new Color(0.11f, 0.25f, 0.20f, 0.95f);
        public static readonly Color CellMissing = new Color(0.36f, 0.30f, 0.14f, 0.95f);
        public static readonly Color CellDone = new Color(0.14f, 0.42f, 0.27f, 0.95f);

        private Texture2D _boardTex;
        private Texture2D _cardTex;
        private Texture2D _btnTex;
        private Texture2D _stepDoneTex;
        private Texture2D _stepPendingTex;

        public Sprite BoardSprite { get; }
        public Sprite CardSprite { get; }
        public Sprite ButtonSprite { get; }
        public Sprite StepDoneSprite { get; }
        public Sprite StepPendingSprite { get; }
        public TMP_FontAsset Font { get; }

        public ChalkboardStyle(TMP_FontAsset font)
        {
            Font = font;
            Color boardFill = new Color(0.09f, 0.21f, 0.17f, 0.94f);
            Color woodBorder = new Color(0.49f, 0.31f, 0.18f, 1f);
            Color cardFill = new Color(0.11f, 0.25f, 0.20f, 0.96f);
            Color lightWood = new Color(0.58f, 0.38f, 0.22f, 1f);

            BoardSprite = BuildRoundedSprite(64, 14f, 6f, boardFill, woodBorder, out _boardTex);
            CardSprite = BuildRoundedSprite(64, 12f, 4f, cardFill, lightWood, out _cardTex);
            ButtonSprite = BuildRoundedSprite(32, 7f, 0f, Color.white, Color.white, out _btnTex);
            StepDoneSprite = BuildCheckBadgeSprite(24, out _stepDoneTex);
            StepPendingSprite = BuildRingBadgeSprite(24, out _stepPendingTex);
        }

        public void Dispose()
        {
            DestroySprite(BoardSprite, _boardTex);
            DestroySprite(CardSprite, _cardTex);
            DestroySprite(ButtonSprite, _btnTex);
            DestroySprite(StepDoneSprite, _stepDoneTex);
            DestroySprite(StepPendingSprite, _stepPendingTex);
        }

        public GameObject CreatePanel(string name, Transform parent, Color color)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<RectTransform>();
            go.AddComponent<Image>().color = color;
            return go;
        }

        public GameObject CreateSlicedPanel(string name, Transform parent, Sprite sprite, Color color)
        {
            GameObject go = CreatePanel(name, parent, color);
            if (sprite != null)
            {
                var img = go.GetComponent<Image>();
                img.sprite = sprite;
                img.type = Image.Type.Sliced;
            }
            return go;
        }

        public TMP_Text CreateText(string name, Transform parent, string text, float size, Color color, TextAlignmentOptions align)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<RectTransform>();
            var tmp = go.AddComponent<TextMeshProUGUI>();
            tmp.text = text;
            tmp.fontSize = size;
            tmp.color = color;
            tmp.alignment = align;
            if (Font != null) tmp.font = Font;
            return tmp;
        }

        public Button CreateButton(string name, Transform parent, string label, Color bg, float size)
        {
            GameObject go = CreateSlicedPanel(name, parent, ButtonSprite, bg);
            Button btn = go.AddComponent<Button>();
            var colors = btn.colors;
            colors.highlightedColor = new Color(1.12f, 1.12f, 1.12f, 1f);
            colors.pressedColor = new Color(0.82f, 0.82f, 0.82f, 1f);
            colors.disabledColor = new Color(0.55f, 0.55f, 0.55f, 0.65f);
            btn.colors = colors;

            TMP_Text tmp = CreateText("Label", go.transform, label, size, ChalkWhite, TextAlignmentOptions.Center);
            tmp.fontStyle = FontStyles.Bold;
            SetRect(tmp.rectTransform, Vector2.zero, Vector2.one);
            tmp.raycastTarget = false;
            return btn;
        }

        public static void SetRect(RectTransform rt, Vector2 anchorMin, Vector2 anchorMax)
        {
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }

        private static void DestroySprite(Sprite sprite, Texture2D tex)
        {
            if (sprite != null) Object.Destroy(sprite);
            if (tex != null) Object.Destroy(tex);
        }

        private static Sprite BuildRoundedSprite(int size, float radius, float border, Color fill, Color borderColor, out Texture2D tex)
        {
            tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };
            float maxCoord = size - 1f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = Mathf.Max(radius - x, 0f, x - (maxCoord - radius));
                    float dy = Mathf.Max(radius - y, 0f, y - (maxCoord - radius));
                    float outerAlpha = Mathf.Clamp01(radius + 0.5f - Mathf.Sqrt(dx * dx + dy * dy));
                    if (outerAlpha <= 0f)
                    {
                        tex.SetPixel(x, y, Color.clear);
                        continue;
                    }

                    Color c = fill;
                    if (border > 0f)
                    {
                        float innerRadius = Mathf.Max(1f, radius - border);
                        float ix = Mathf.Max(border + innerRadius - x, 0f, x - (maxCoord - border - innerRadius));
                        float iy = Mathf.Max(border + innerRadius - y, 0f, y - (maxCoord - border - innerRadius));
                        float innerEdge = Mathf.Clamp01(innerRadius + 0.5f - Mathf.Sqrt(ix * ix + iy * iy));
                        c = Color.Lerp(borderColor, fill, innerEdge);
                    }
                    c.a *= outerAlpha;
                    tex.SetPixel(x, y, c);
                }
            }
            tex.Apply();
            int pad = Mathf.CeilToInt(radius + border + 1f);
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0,
                SpriteMeshType.FullRect, new Vector4(pad, pad, pad, pad));
        }

        private static Sprite BuildCheckBadgeSprite(int size, out Texture2D tex)
        {
            tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear };
            float half = (size - 1) * 0.5f;
            float r = half - 1f;
            Vector2 p1 = new Vector2(size * 0.27f, size * 0.48f);
            Vector2 p2 = new Vector2(size * 0.44f, size * 0.30f);
            Vector2 p3 = new Vector2(size * 0.74f, size * 0.68f);

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    Vector2 p = new Vector2(x, y);
                    float a = Mathf.Clamp01(r + 0.5f - Vector2.Distance(p, new Vector2(half, half)));
                    if (a <= 0f) { tex.SetPixel(x, y, Color.clear); continue; }

                    float mark = Mathf.Clamp01(2.0f - Mathf.Min(DistToSegment(p, p1, p2), DistToSegment(p, p2, p3)));
                    Color c = Color.Lerp(Color.white, new Color(0.08f, 0.20f, 0.14f, 1f), mark);
                    c.a = a;
                    tex.SetPixel(x, y, c);
                }
            }
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
        }

        private static Sprite BuildRingBadgeSprite(int size, out Texture2D tex)
        {
            tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear };
            float half = (size - 1) * 0.5f;
            float rOuter = half - 1f;
            float rInner = half - 3.6f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float d = Mathf.Sqrt((x - half) * (x - half) + (y - half) * (y - half));
                    float a = Mathf.Clamp01(rOuter + 0.5f - d) * Mathf.Clamp01(d - rInner + 0.5f);
                    tex.SetPixel(x, y, a <= 0f ? Color.clear : new Color(1f, 1f, 1f, a));
                }
            }
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
        }

        private static float DistToSegment(Vector2 p, Vector2 a, Vector2 b)
        {
            Vector2 ab = b - a;
            float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / Mathf.Max(0.0001f, ab.sqrMagnitude));
            return Vector2.Distance(p, a + t * ab);
        }
    }
}
