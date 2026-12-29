using Bai25.Lab;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Bai25.Editor
{
    /// <summary>
    /// Sinh texture procedural bằng code (256-512 px, mipmap bật, Trilinear, Aniso 6)
    /// cho vân gỗ mặt bàn, gạch sàn, mặt đồng hồ vạch chia rõ nét và nhãn pin.
    /// </summary>
    public static class ProceduralTextureFactory
    {
        private const string OutputDir = "Assets/Textures/Procedural";

        public static Texture2D CreateTableWoodTexture()
        {
            const int size = 256;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, true);
            Color baseA = new Color(0.22f, 0.24f, 0.28f);
            Color baseB = new Color(0.18f, 0.20f, 0.24f);

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float u = x / (float)size;
                    float v = y / (float)size;
                    float wave = Mathf.Sin((v * 26f + Mathf.PerlinNoise(u * 4f, v * 10f) * 2.5f) * Mathf.PI);
                    float grain = Mathf.PerlinNoise(u * 24f, v * 4f) * 0.35f + (wave * 0.5f + 0.5f) * 0.65f;
                    tex.SetPixel(x, y, Color.Lerp(baseB, baseA, grain));
                }
            }

            tex.Apply(true);
            return SavePngTexture("Tex_TableWood", tex, compressed: true);
        }

        public static Texture2D CreateFloorTileTexture()
        {
            const int size = 256;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, true);
            Color tileA = new Color(0.87f, 0.86f, 0.82f);
            Color tileB = new Color(0.83f, 0.82f, 0.78f);
            Color grout = new Color(0.70f, 0.69f, 0.66f);

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    int gx = x % 128;
                    int gy = y % 128;
                    if (gx < 3 || gy < 3)
                    {
                        tex.SetPixel(x, y, grout);
                        continue;
                    }

                    bool alt = ((x / 128) + (y / 128)) % 2 == 0;
                    float speckle = (Mathf.PerlinNoise(x * 0.12f, y * 0.12f) - 0.5f) * 0.03f;
                    Color c = (alt ? tileA : tileB) + new Color(speckle, speckle, speckle, 0f);
                    tex.SetPixel(x, y, c);
                }
            }

            tex.Apply(true);
            return SavePngTexture("Tex_FloorTile", tex, compressed: true);
        }

        public static Texture2D CreateMeterDialTexture(string name, decimal maximum, string unit)
        {
            return SavePngTexture(name, MeterDialTexture.Create(maximum, unit), compressed: false);
        }

        public static Texture2D CreateBatteryLabelTexture(string name, string voltageLabel, Color bodyColor)
        {
            const int size = 256;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, true);

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    // Dải đen ở đầu cực trên và dưới
                    if (y > size - 36)
                    {
                        tex.SetPixel(x, y, new Color(0.14f, 0.15f, 0.18f));
                    }
                    else if (y < 28)
                    {
                        tex.SetPixel(x, y, new Color(0.24f, 0.26f, 0.30f));
                    }
                    else
                    {
                        float sheen = Mathf.Sin((x / (float)size) * Mathf.PI) * 0.08f;
                        tex.SetPixel(x, y, bodyColor + new Color(sheen, sheen, sheen, 0f));
                    }
                }
            }

            MeterDialTexture.DrawString(tex, "+", size / 2, size - 20, 3, new Color(0.95f, 0.85f, 0.30f));
            MeterDialTexture.DrawString(tex, voltageLabel, size / 2, size / 2, 5, Color.white);
            MeterDialTexture.DrawString(tex, "-", size / 2, 14, 3, Color.white);

            tex.Apply(true);
            return SavePngTexture(name, tex, compressed: false);
        }

        private static Texture2D SavePngTexture(string name, Texture2D tex, bool compressed)
        {
            if (!AssetDatabase.IsValidFolder("Assets/Textures")) AssetDatabase.CreateFolder("Assets", "Textures");
            if (!AssetDatabase.IsValidFolder(OutputDir)) AssetDatabase.CreateFolder("Assets/Textures", "Procedural");

            string assetPath = $"{OutputDir}/{name}.png";
            byte[] png = tex.EncodeToPNG();
            File.WriteAllBytes(assetPath, png);
            Object.DestroyImmediate(tex);

            AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceUpdate);
            TextureImporter importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (importer != null)
            {
                importer.mipmapEnabled = true;
                importer.filterMode = FilterMode.Trilinear;
                importer.anisoLevel = 6;
                importer.textureCompression = compressed
                    ? TextureImporterCompression.Compressed
                    : TextureImporterCompression.Uncompressed;
                importer.SaveAndReimport();
            }

            return AssetDatabase.LoadAssetAtPath<Texture2D>(assetPath);
        }
    }
}
