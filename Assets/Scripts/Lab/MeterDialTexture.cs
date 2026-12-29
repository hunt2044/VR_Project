using System.Collections.Generic;
using UnityEngine;

namespace Bai25.Lab
{
    // Shared by the scene builder and the adjustable meters in Play Mode.
    public static class MeterDialTexture
    {
        private static readonly Dictionary<char, string[]> Font5x7 = new Dictionary<char, string[]>
        {
            ['0'] = new[] { "01110", "10001", "10011", "10101", "11001", "10001", "01110" },
            ['1'] = new[] { "00100", "01100", "00100", "00100", "00100", "00100", "01110" },
            ['2'] = new[] { "01110", "10001", "00001", "00110", "01000", "10000", "11111" },
            ['3'] = new[] { "11110", "00001", "00001", "01110", "00001", "00001", "11110" },
            ['4'] = new[] { "00010", "00110", "01010", "10010", "11111", "00010", "00010" },
            ['5'] = new[] { "11111", "10000", "11110", "00001", "00001", "10001", "01110" },
            ['6'] = new[] { "00110", "01000", "10000", "11110", "10001", "10001", "01110" },
            ['7'] = new[] { "11111", "00001", "00010", "00100", "01000", "01000", "01000" },
            ['8'] = new[] { "01110", "10001", "10001", "01110", "10001", "10001", "01110" },
            ['9'] = new[] { "01110", "10001", "10001", "01111", "00001", "00010", "11100" },
            ['A'] = new[] { "01110", "10001", "10001", "11111", "10001", "10001", "10001" },
            ['V'] = new[] { "10001", "10001", "10001", "10001", "10001", "01010", "00100" },
            ['+'] = new[] { "00000", "00100", "00100", "11111", "00100", "00100", "00000" },
            ['-'] = new[] { "00000", "00000", "00000", "11111", "00000", "00000", "00000" },
            [','] = new[] { "00000", "00000", "00000", "00000", "00000", "00100", "01000" },
            ['.'] = new[] { "00000", "00000", "00000", "00000", "00000", "01100", "01100" },
            [' '] = new[] { "00000", "00000", "00000", "00000", "00000", "00000", "00000" }
        };

        public static string[] Labels(decimal maximum)
        {
            int intervals = maximum == 0.6m || maximum == 6m ? 6 : 5;
            var labels = new string[intervals + 1];
            for (int i = 0; i <= intervals; i++)
                labels[i] = (maximum * i / intervals).ToString("0.#", System.Globalization.CultureInfo.GetCultureInfo("vi-VN"));
            return labels;
        }

        public static Texture2D Create(decimal maximum, string unitSymbol)
        {
            string[] labels = Labels(maximum);
            Color accentColor = unitSymbol == "A" ? new Color(0.10f, 0.30f, 0.65f) : new Color(0.10f, 0.45f, 0.38f);
            const int width = 512;
            const int height = 256;
            Texture2D tex = new Texture2D(width, height, TextureFormat.RGBA32, true);
            Color bg = new Color(0.97f, 0.96f, 0.92f);

            Color[] pixels = new Color[width * height];
            for (int i = 0; i < pixels.Length; i++)
            {
                pixels[i] = bg;
            }
            tex.SetPixels(pixels);

            Vector2 center = new Vector2(width * 0.5f, height * 0.20f);
            float outerR = height * 0.59f;

            // Vòng cung thang đo
            DrawArc(tex, center, outerR, -55f, 55f, 3, new Color(0.15f, 0.18f, 0.22f));

            int tickCount = (labels.Length - 1) * 2;
            for (int i = 0; i <= tickCount; i++)
            {
                float t = i / (float)tickCount;
                float angleDeg = Mathf.Lerp(-55f, 55f, t);
                float rad = angleDeg * Mathf.Deg2Rad;
                bool major = (i % 2 == 0);
                float innerR = major ? outerR - 26f : outerR - 14f;

                Vector2 p0 = center + new Vector2(Mathf.Sin(rad), Mathf.Cos(rad)) * innerR;
                Vector2 p1 = center + new Vector2(Mathf.Sin(rad), Mathf.Cos(rad)) * (outerR + 2f);
                DrawLine(tex, p0, p1, major ? 3 : 2, major ? Color.black : new Color(0.3f, 0.35f, 0.4f));

                if (major)
                {
                    int labelIdx = i / 2;
                    Vector2 labelCenter = center + new Vector2(Mathf.Sin(rad), Mathf.Cos(rad)) * (outerR + 28f);
                    string label = labels[labelIdx];
                    DrawString(tex, label, (int)labelCenter.x, (int)labelCenter.y, label.Length > 1 ? 3 : 4, Color.black);
                }
            }

            // Ký hiệu đơn vị (A hoặc V) lớn ở giữa mặt đồng hồ
            DrawString(tex, unitSymbol, (int)(width * 0.86f), (int)(height * 0.32f), 10, accentColor);

            tex.Apply(true);
            tex.name = $"Dial {labels[labels.Length - 1]} {unitSymbol}";
            tex.filterMode = FilterMode.Trilinear;
            tex.anisoLevel = 6;
            return tex;
        }

        private static void DrawArc(Texture2D tex, Vector2 center, float radius, float startDeg, float endDeg, int thickness, Color color)
        {
            int steps = 120;
            for (int i = 0; i < steps; i++)
            {
                float a0 = Mathf.Lerp(startDeg, endDeg, i / (float)steps) * Mathf.Deg2Rad;
                float a1 = Mathf.Lerp(startDeg, endDeg, (i + 1) / (float)steps) * Mathf.Deg2Rad;
                Vector2 p0 = center + new Vector2(Mathf.Sin(a0), Mathf.Cos(a0)) * radius;
                Vector2 p1 = center + new Vector2(Mathf.Sin(a1), Mathf.Cos(a1)) * radius;
                DrawLine(tex, p0, p1, thickness, color);
            }
        }

        private static void DrawLine(Texture2D tex, Vector2 p0, Vector2 p1, int thickness, Color color)
        {
            int steps = Mathf.CeilToInt(Vector2.Distance(p0, p1)) + 1;
            int half = thickness / 2;
            for (int i = 0; i <= steps; i++)
            {
                Vector2 p = Vector2.Lerp(p0, p1, i / (float)steps);
                int cx = Mathf.RoundToInt(p.x);
                int cy = Mathf.RoundToInt(p.y);
                for (int dy = -half; dy <= half; dy++)
                {
                    for (int dx = -half; dx <= half; dx++)
                    {
                        int px = cx + dx;
                        int py = cy + dy;
                        if (px >= 0 && px < tex.width && py >= 0 && py < tex.height)
                        {
                            tex.SetPixel(px, py, color);
                        }
                    }
                }
            }
        }

        public static void DrawString(Texture2D tex, string text, int centerX, int centerY, int scale, Color color)
        {
            int charW = 5 * scale;
            int spacing = 1 * scale;
            int totalW = text.Length * charW + Mathf.Max(0, text.Length - 1) * spacing;
            int startX = centerX - totalW / 2;
            int startY = centerY - (7 * scale) / 2;

            for (int c = 0; c < text.Length; c++)
            {
                if (!Font5x7.TryGetValue(text[c], out string[] rows))
                {
                    continue;
                }

                int ox = startX + c * (charW + spacing);
                for (int r = 0; r < 7; r++)
                {
                    string row = rows[6 - r];
                    for (int col = 0; col < 5; col++)
                    {
                        if (row[col] != '1') continue;
                        for (int sy = 0; sy < scale; sy++)
                        {
                            for (int sx = 0; sx < scale; sx++)
                            {
                                int px = ox + col * scale + sx;
                                int py = startY + r * scale + sy;
                                if (px >= 0 && px < tex.width && py >= 0 && py < tex.height)
                                {
                                    tex.SetPixel(px, py, color);
                                }
                            }
                        }
                    }
                }
            }
        }
    }
}
