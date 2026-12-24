using System.IO;
using System.Text;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;

namespace Bai25.Editor
{
    /// <summary>
    /// Nhập font Noto Sans, tạo TMP Font Asset và đăng ký làm fallback TOÀN CỤC của TextMeshPro
    /// để mọi chữ tiếng Việt có dấu (UI, nhãn 3D, bảng đen) đều hiển thị, kể cả khi dùng font mặc định LiberationSans.
    /// </summary>
    public static class VietnameseFontSetup
    {
        private const string FontDir = "Assets/Fonts";
        private const string TtfPath = FontDir + "/NotoSans-Regular.ttf";
        private const string FontAssetPath = FontDir + "/NotoSans-Regular SDF.asset";
        private const string DownloadsTtf = @"C:\Users\Doan Phu\Downloads\Noto_Sans\static\NotoSans-Regular.ttf";

        // Toàn bộ chữ cái tiếng Việt + ký hiệu dùng trong bài (Ω, ², ·, →, ×, •, –, —, ≈, ≥, ≤, °).
        public const string RequiredCharacters =
            "aàáảãạăằắẳẵặâầấẩẫậbcdđeèéẻẽẹêềếểễệfghiìíỉĩịjklmnoòóỏõọôồốổỗộơờớởỡợpqrstuùúủũụưừứửữựvwxyỳýỷỹỵz" +
            "AÀÁẢÃẠĂẰẮẲẴẶÂẦẤẨẪẬBCDĐEÈÉẺẼẸÊỀẾỂỄỆFGHIÌÍỈĨỊJKLMNOÒÓỎÕỌÔỒỐỔỖỘƠỜỚỞỠỢPQRSTUÙÚỦŨỤƯỪỨỬỮỰVWXYỲÝỶỸỴZ" +
            "0123456789 .,;:!?()[]{}<>/\\|+-=_*%&#@\"'`~^$" +
            "Ω²·→×•–—≈≥≤°";

        [MenuItem("Tools/Setup Vietnamese Font")]
        public static void Setup()
        {
            EnsureTtfImported();

            var ttf = AssetDatabase.LoadAssetAtPath<Font>(TtfPath);
            if (ttf == null)
            {
                throw new FileNotFoundException("Không tìm thấy " + TtfPath + ". Hãy đặt NotoSans-Regular.ttf vào Assets/Fonts.");
            }

            TMP_FontAsset fontAsset = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontAssetPath);
            if (fontAsset == null)
            {
                fontAsset = TMP_FontAsset.CreateFontAsset(
                    ttf, 90, 9, GlyphRenderMode.SDFAA, 1024, 1024, AtlasPopulationMode.Dynamic, true);
                fontAsset.name = "NotoSans-Regular SDF";
                AssetDatabase.CreateAsset(fontAsset, FontAssetPath);
                if (fontAsset.material != null)
                {
                    fontAsset.material.name = "NotoSans-Regular SDF Material";
                    AssetDatabase.AddObjectToAsset(fontAsset.material, fontAsset);
                }
                foreach (Texture2D atlas in fontAsset.atlasTextures)
                {
                    atlas.name = "NotoSans-Regular SDF Atlas";
                    AssetDatabase.AddObjectToAsset(atlas, fontAsset);
                }
            }

            // Nạp sẵn toàn bộ ký tự cần thiết để bản build không phải sinh glyph lúc chạy.
            fontAsset.TryAddCharacters(RequiredCharacters, out string missing);
            if (!string.IsNullOrEmpty(missing))
            {
                Debug.LogWarning("[VietnameseFontSetup] Font không có các ký tự: " + missing);
            }

            EditorUtility.SetDirty(fontAsset);
            AssetDatabase.SaveAssets();

            RegisterAsGlobalFallback(fontAsset);
            Debug.Log("[VietnameseFontSetup] Đã tạo " + FontAssetPath + " và đăng ký fallback toàn cục cho TextMeshPro.");
        }

        /// <summary>Trả về mã thoát khác 0 nếu còn ký tự nào không hiển thị được (dùng cho batchmode).</summary>
        public static void VerifyBatch()
        {
            Setup();
            string missing = FindMissingCharacters();
            if (missing.Length > 0)
            {
                Debug.LogError("[VietnameseFontSetup] THIẾU glyph: " + missing);
                EditorApplication.Exit(2);
                return;
            }

            Debug.Log("[VietnameseFontSetup] OK: đủ glyph cho " + RequiredCharacters.Length + " ký tự (qua font mặc định + fallback).");
        }

        [MenuItem("Tools/Verify Vietnamese Font")]
        public static void Verify()
        {
            string missing = FindMissingCharacters();
            if (missing.Length == 0)
            {
                Debug.Log("[VietnameseFontSetup] OK: mọi ký tự tiếng Việt đều có glyph.");
            }
            else
            {
                Debug.LogError("[VietnameseFontSetup] THIẾU glyph: " + missing);
            }
        }

        public static string FindMissingCharacters()
        {
            TMP_FontAsset defaultFont = TMP_Settings.defaultFontAsset;
            var missing = new StringBuilder();
            foreach (char c in RequiredCharacters)
            {
                // TMP_FontAsset.HasCharacter(c, searchFallbacks: true) duyệt cả danh sách fallback của font
                // lẫn fallback toàn cục (TMP Settings).
                if (!defaultFont.HasCharacter(c, true, true) && missing.ToString().IndexOf(c) < 0)
                {
                    missing.Append(c);
                }
            }
            return missing.ToString();
        }

        private static void EnsureTtfImported()
        {
            if (!AssetDatabase.IsValidFolder(FontDir))
            {
                AssetDatabase.CreateFolder("Assets", "Fonts");
            }

            if (!File.Exists(TtfPath))
            {
                if (!File.Exists(DownloadsTtf))
                {
                    return;
                }

                File.Copy(DownloadsTtf, TtfPath, true);
                AssetDatabase.ImportAsset(TtfPath, ImportAssetOptions.ForceUpdate);
            }
        }

        private static void RegisterAsGlobalFallback(TMP_FontAsset fontAsset)
        {
            TMP_Settings settings = TMP_Settings.instance;
            if (settings == null)
            {
                Debug.LogWarning("[VietnameseFontSetup] Chưa có TMP Settings. Hãy chạy Window > TextMeshPro > Import TMP Essential Resources.");
                return;
            }

            var so = new SerializedObject(settings);
            SerializedProperty list = so.FindProperty("m_fallbackFontAssets");
            if (list == null)
            {
                Debug.LogWarning("[VietnameseFontSetup] Không tìm thấy m_fallbackFontAssets trong TMP Settings.");
                return;
            }

            for (int i = 0; i < list.arraySize; i++)
            {
                if (list.GetArrayElementAtIndex(i).objectReferenceValue == fontAsset)
                {
                    return;
                }
            }

            list.InsertArrayElementAtIndex(list.arraySize);
            list.GetArrayElementAtIndex(list.arraySize - 1).objectReferenceValue = fontAsset;

            // Giữ dữ liệu glyph đã nạp sẵn khi build để chữ không biến mất trên WebGL.
            SerializedProperty clear = so.FindProperty("m_ClearDynamicDataOnBuild");
            if (clear != null)
            {
                clear.boolValue = false;
            }

            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(settings);
            AssetDatabase.SaveAssets();
        }
    }
}
