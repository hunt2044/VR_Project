using System.IO;
using UnityEditor;
using UnityEngine;

namespace Bai25.Editor
{
    internal static class VRPbrTextureFactory
    {
        private const string TexDir = "Assets/Textures/VR";

        public static void EnsureFolder()
        {
            if (!AssetDatabase.IsValidFolder("Assets/Textures")) AssetDatabase.CreateFolder("Assets", "Textures");
            if (!AssetDatabase.IsValidFolder(TexDir)) AssetDatabase.CreateFolder("Assets/Textures", "VR");
        }

        public static (Texture2D albedo, Texture2D normal) CreateWoodPbr(string name, Color baseCol, int size = 512)
        {
            var alb = new Texture2D(size, size, TextureFormat.RGBA32, true);
            var hMap = new float[size * size];
            Color dark = baseCol * 0.72f;
            Color light = baseCol * 1.18f;

            for (int y = 0; y < size; y++)
            {
                float v = y / (float)size;
                for (int x = 0; x < size; x++)
                {
                    float u = x / (float)size;
                    float warp = Mathf.PerlinNoise(u * 3.5f, v * 7f) * 2.4f;
                    float rings = Mathf.Sin((u * 14f + warp) * Mathf.PI) * 0.5f + 0.5f;
                    float grain = Mathf.PerlinNoise(u * 48f, v * 6f);
                    float plankSeam = (x % (size / 4) < 2) ? 0.68f : 1.0f;
                    float h = (rings * 0.58f + grain * 0.42f) * plankSeam;
                    hMap[y * size + x] = h;
                    Color c = Color.Lerp(dark, light, h) * plankSeam;
                    c.a = 1f;
                    alb.SetPixel(x, y, c);
                }
            }
            alb.Apply(true);
            return (SavePng($"{name}_Albedo", alb, false), SaveNormalFromHeight($"{name}_Normal", hMap, size, 2.2f));
        }

        public static (Texture2D albedo, Texture2D normal) CreateTerrazzoFloorPbr(int size = 512)
        {
            var alb = new Texture2D(size, size, TextureFormat.RGBA32, true);
            var hMap = new float[size * size];
            Color tileBase = new Color(0.84f, 0.82f, 0.78f);
            Color groutCol = new Color(0.56f, 0.54f, 0.50f);

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    int gx = x % 256, gy = y % 256;
                    bool isGrout = gx < 4 || gy < 4;
                    if (isGrout)
                    {
                        alb.SetPixel(x, y, groutCol);
                        hMap[y * size + x] = 0.15f;
                        continue;
                    }
                    bool alt = ((x / 256) + (y / 256)) % 2 == 0;
                    float n = (Mathf.PerlinNoise(x * 0.04f, y * 0.04f) - 0.5f) * 0.035f;
                    float fleck = Mathf.PerlinNoise(x * 0.31f, y * 0.31f);
                    Color c = tileBase * (alt ? 1.02f : 0.985f);
                    if (fleck > 0.78f) c = Color.Lerp(c, new Color(0.62f, 0.60f, 0.56f), 0.45f);
                    else if (fleck < 0.20f) c = Color.Lerp(c, new Color(0.95f, 0.94f, 0.91f), 0.40f);
                    alb.SetPixel(x, y, new Color(c.r + n, c.g + n, c.b + n, 1f));
                    hMap[y * size + x] = 0.85f + n;
                }
            }
            alb.Apply(true);
            return (SavePng("Tex_VR_FloorTerrazzo_Albedo", alb, false), SaveNormalFromHeight("Tex_VR_FloorTerrazzo_Normal", hMap, size, 3.0f));
        }

        public static (Texture2D albedo, Texture2D normal) CreateAcousticCeilingPbr(int size = 512)
        {
            var alb = new Texture2D(size, size, TextureFormat.RGBA32, true);
            var hMap = new float[size * size];
            Color tile = new Color(0.94f, 0.94f, 0.93f);
            Color tBar = new Color(0.78f, 0.79f, 0.81f);

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    int gx = x % 256, gy = y % 256;
                    if (gx < 6 || gy < 6 || gx > 250 || gy > 250)
                    {
                        alb.SetPixel(x, y, tBar);
                        hMap[y * size + x] = 0.25f;
                        continue;
                    }
                    float speckle = Mathf.PerlinNoise(x * 0.42f, y * 0.42f);
                    float dot = speckle > 0.74f ? 0.91f : 1.0f;
                    alb.SetPixel(x, y, new Color(tile.r * dot, tile.g * dot, tile.b * dot, 1f));
                    hMap[y * size + x] = 0.85f * dot;
                }
            }
            alb.Apply(true);
            return (SavePng("Tex_VR_CeilingGrid_Albedo", alb, false), SaveNormalFromHeight("Tex_VR_CeilingGrid_Normal", hMap, size, 2.5f));
        }

        public static (Texture2D albedo, Texture2D normal) CreateDadoPanelPbr(int size = 256)
        {
            var alb = new Texture2D(size, size, TextureFormat.RGBA32, true);
            var hMap = new float[size * size];
            Color wood = new Color(0.66f, 0.51f, 0.36f);

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    int slot = x % 32;
                    float groove = (slot < 3 || slot > 29) ? 0.65f : 1.0f;
                    float grain = 0.92f + Mathf.PerlinNoise(x * 0.18f, y * 0.03f) * 0.16f;
                    float h = groove * grain;
                    hMap[y * size + x] = h;
                    alb.SetPixel(x, y, new Color(wood.r * h, wood.g * h, wood.b * h, 1f));
                }
            }
            alb.Apply(true);
            return (SavePng("Tex_VR_DadoSlats_Albedo", alb, false), SaveNormalFromHeight("Tex_VR_DadoSlats_Normal", hMap, size, 3.2f));
        }

        public static Texture2D CreateHighResClockDial(int size = 512)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, true);
            int c = size / 2;
            float maxR = c - 4f;
            Color ivory = new Color(0.97f, 0.96f, 0.92f);
            Color rimShade = new Color(0.88f, 0.86f, 0.80f);
            Color ink = new Color(0.14f, 0.16f, 0.20f);
            Color brass = new Color(0.68f, 0.52f, 0.22f);

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float d = Vector2.Distance(new Vector2(x, y), new Vector2(c, c)) / maxR;
                    Color col = Color.Lerp(ivory, rimShade, Mathf.Clamp01((d - 0.80f) * 5f));
                    if (Mathf.Abs(d - 0.94f) < 0.012f) col = ink;
                    else if (Mathf.Abs(d - 0.72f) < 0.005f) col = brass;
                    tex.SetPixel(x, y, col);
                }
            }

            // 60 crisp minute/hour ticks
            for (int i = 0; i < 60; i++)
            {
                bool isQuarter = i % 15 == 0;
                bool isHour = i % 5 == 0;
                float a = i * 6f * Mathf.Deg2Rad;
                float rOuter = maxR * 0.90f;
                float rInner = maxR * (isQuarter ? 0.73f : (isHour ? 0.78f : 0.85f));
                int thick = isQuarter ? 7 : (isHour ? 5 : 2);
                DrawLine(tex,
                    c + Mathf.RoundToInt(Mathf.Sin(a) * rInner), c + Mathf.RoundToInt(Mathf.Cos(a) * rInner),
                    c + Mathf.RoundToInt(Mathf.Sin(a) * rOuter), c + Mathf.RoundToInt(Mathf.Cos(a) * rOuter),
                    thick, ink);
            }

            tex.Apply(true);
            return SavePng("Tex_VR_ClockDial512", tex, false, maxRes: 1024);
        }

        public static Texture2D CreateWorldGlobeTexture(int w = 512, int h = 256)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, true);
            Color deepOcean = new Color(0.09f, 0.30f, 0.58f);
            Color shallowOcean = new Color(0.16f, 0.52f, 0.78f);
            Color landLow = new Color(0.26f, 0.58f, 0.30f);
            Color landHigh = new Color(0.68f, 0.62f, 0.38f);
            Color ice = new Color(0.92f, 0.95f, 0.98f);

            for (int y = 0; y < h; y++)
            {
                float lat = Mathf.Abs(y / (float)(h - 1) - 0.5f) * 2f;
                for (int x = 0; x < w; x++)
                {
                    bool grid = (x % 32 == 0) || (y % 32 == 0);
                    Color c;
                    if (lat > 0.85f) c = ice;
                    else
                    {
                        float n1 = Mathf.PerlinNoise(x * 0.018f + 3.1f, y * 0.022f + 1.4f);
                        float n2 = Mathf.PerlinNoise(x * 0.055f + 7.2f, y * 0.055f + 5.8f) * 0.25f;
                        float elev = n1 + n2;
                        c = elev > 0.64f
                            ? Color.Lerp(landLow, landHigh, Mathf.Clamp01((elev - 0.64f) * 3.5f))
                            : Color.Lerp(deepOcean, shallowOcean, Mathf.Clamp01((elev - 0.38f) * 3.8f));
                    }
                    if (grid) c = Color.Lerp(c, new Color(0.90f, 0.94f, 0.98f), 0.22f);
                    tex.SetPixel(x, y, c);
                }
            }
            tex.Apply(true);
            return SavePng("Tex_VR_EarthGlobe512", tex, false);
        }

        public static Texture2D ImportHighResPoster(string assetPath)
        {
            AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceUpdate);
            var imp = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (imp != null)
            {
                imp.textureType = TextureImporterType.Default;
                imp.mipmapEnabled = true;
                imp.filterMode = FilterMode.Trilinear;
                imp.anisoLevel = 8;
                imp.maxTextureSize = 1024;
                imp.textureCompression = TextureImporterCompression.Uncompressed;
                imp.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(assetPath);
        }

        private static Texture2D SaveNormalFromHeight(string name, float[] hMap, int size, float strength)
        {
            var norm = new Texture2D(size, size, TextureFormat.RGBA32, true);
            for (int y = 0; y < size; y++)
            {
                int yUp = (y + 1) % size;
                for (int x = 0; x < size; x++)
                {
                    int xRight = (x + 1) % size;
                    float h0 = hMap[y * size + x];
                    float hx = hMap[y * size + xRight];
                    float hy = hMap[yUp * size + x];
                    float nx = Mathf.Clamp01(0.5f + (h0 - hx) * strength);
                    float ny = Mathf.Clamp01(0.5f + (h0 - hy) * strength);
                    norm.SetPixel(x, y, new Color(nx, ny, 1f, 1f));
                }
            }
            norm.Apply(true);
            return SavePng(name, norm, true);
        }

        private static Texture2D SavePng(string name, Texture2D tex, bool isNormal, int maxRes = 512)
        {
            EnsureFolder();
            string path = $"{TexDir}/{name}.png";
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            var imp = AssetImporter.GetAtPath(path) as TextureImporter;
            if (imp != null)
            {
                imp.textureType = isNormal ? TextureImporterType.NormalMap : TextureImporterType.Default;
                imp.mipmapEnabled = true;
                imp.filterMode = FilterMode.Trilinear;
                imp.anisoLevel = 6;
                imp.maxTextureSize = maxRes;
                imp.textureCompression = TextureImporterCompression.Compressed;
                imp.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        private static void DrawLine(Texture2D tex, int x0, int y0, int x1, int y1, int t, Color col)
        {
            int steps = Mathf.Max(Mathf.Abs(x1 - x0), Mathf.Abs(y1 - y0)) + 1;
            int half = t / 2;
            for (int i = 0; i <= steps; i++)
            {
                float f = i / (float)steps;
                int px = Mathf.RoundToInt(Mathf.Lerp(x0, x1, f));
                int py = Mathf.RoundToInt(Mathf.Lerp(y0, y1, f));
                for (int dy = -half; dy <= half; dy++)
                    for (int dx = -half; dx <= half; dx++)
                    {
                        int x = px + dx, y = py + dy;
                        if (x >= 0 && x < tex.width && y >= 0 && y < tex.height) tex.SetPixel(x, y, col);
                    }
            }
        }
    }
}
