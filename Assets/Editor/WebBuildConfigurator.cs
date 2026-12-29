using System;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Callbacks;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Bai25.Editor
{
    /// <summary>
    /// Cấu hình Quality Levels ("Web Low", "Web High"), URP Assets (MSAA, RenderScale, Shadows),
    /// và Build Profile cho WebGL (WebGL2, Compression Disabled, Code Optimization Disk Size, Strip Engine Code).
    /// </summary>
    public static class WebBuildConfigurator
    {
        private const string ScenePath = "Assets/Scenes/LabLesson25.unity";
        private const string WebLowRpPath = "Assets/Settings/Mobile_RPAsset.asset";
        private const string WebHighRpPath = "Assets/Settings/PC_RPAsset.asset";

        // Keep Unity's stock template and opt in before createUnityInstance runs.
        [PostProcessBuild(100)]
        public static void EnableWebStorageSync(BuildTarget target, string outputPath)
        {
            if (target != BuildTarget.WebGL || PlayerSettings.WebGL.template != "APPLICATION:Default") return;

            string path = Path.Combine(outputPath, "index.html");
            string html = File.ReadAllText(path);
            const string setting = "config.autoSyncPersistentDataPath = true;";
            const string placeholder = "// " + setting;
            if (html.Contains(placeholder))
                File.WriteAllText(path, html.Replace(placeholder, setting));
            else if (!html.Contains(setting))
                Debug.LogWarning("[WebBuildConfigurator] Check the WebGL template for autoSyncPersistentDataPath.");
        }

        [MenuItem("Tools/Configure WebGL Build Profile")]
        public static void ConfigureWebBuildProfile()
        {
            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.WebGL)
            {
                EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.WebGL, BuildTarget.WebGL);
            }

            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(ScenePath, true)
            };

            ConfigureUrpAssetsAndQualityLevels();

            // WebGL2 (OpenGLES3 trong GraphicsDeviceType của Unity)
            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.WebGL, false);
            PlayerSettings.SetGraphicsAPIs(BuildTarget.WebGL, new[] { GraphicsDeviceType.OpenGLES3 });

            // Resolution & Presentation + Compression Disabled + Strip Engine Code
            PlayerSettings.runInBackground = true;
            PlayerSettings.WebGL.template = "APPLICATION:Default";
            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Disabled;
            PlayerSettings.WebGL.decompressionFallback = false;
            PlayerSettings.WebGL.dataCaching = false;
            PlayerSettings.stripEngineCode = true;
            PlayerSettings.SetManagedStrippingLevel(NamedBuildTarget.WebGL, ManagedStrippingLevel.Medium);

            // Code Optimization: Disk Size
            PlayerSettings.SetIl2CppCodeGeneration(NamedBuildTarget.WebGL, Il2CppCodeGeneration.OptimizeSize);
            TrySetWebGlWasmCodeOptimizationDiskSize();

            AssetDatabase.SaveAssets();
            Debug.Log("[WebBuildConfigurator] Đã cấu hình Web High/Web Low (MSAA 4x/2x, RenderScale 1.0/0.85, HDR Off, Shadows 2048/1024, WebGL2, Compression=Disabled, DiskSize).");
        }

        public static void ConfigureUrpAssetsAndQualityLevels()
        {
            UniversalRenderPipelineAsset lowAsset = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(WebLowRpPath);
            UniversalRenderPipelineAsset highAsset = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(WebHighRpPath);

            if (highAsset != null)
            {
                ConfigureUrpAsset(highAsset, renderScale: 1.0f, msaaSamples: 4, shadowRes: 2048,
                    shadowDistance: 14f, cascades: 4, softQuality: 2, supportsHdr: true, additionalShadows: true);
            }

            if (lowAsset != null)
            {
                ConfigureUrpAsset(lowAsset, renderScale: 0.85f, msaaSamples: 2, shadowRes: 1024,
                    shadowDistance: 12f, cascades: 2, softQuality: 1, supportsHdr: false, additionalShadows: false);
            }

            UnityEngine.Object[] qualityAssets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/QualitySettings.asset");
            if (qualityAssets != null && qualityAssets.Length > 0)
            {
                SerializedObject so = new SerializedObject(qualityAssets[0]);
                SerializedProperty levels = so.FindProperty("m_QualitySettings");
                if (levels != null && levels.arraySize >= 2)
                {
                    SerializedProperty lowLevel = levels.GetArrayElementAtIndex(0);
                    lowLevel.FindPropertyRelative("name").stringValue = "Web Low";
                    lowLevel.FindPropertyRelative("shadowDistance").floatValue = 12f;
                    lowLevel.FindPropertyRelative("shadowCascades").intValue = 2;

                    SerializedProperty highLevel = levels.GetArrayElementAtIndex(1);
                    highLevel.FindPropertyRelative("name").stringValue = "Web High";
                    highLevel.FindPropertyRelative("shadowDistance").floatValue = 14f;
                    highLevel.FindPropertyRelative("shadowCascades").intValue = 4;

                    // Đảm bảo Web High không bị loại khỏi WebGL
                    SerializedProperty excluded = highLevel.FindPropertyRelative("excludedTargetPlatforms");
                    if (excluded != null)
                    {
                        for (int i = excluded.arraySize - 1; i >= 0; i--)
                        {
                            if (excluded.GetArrayElementAtIndex(i).stringValue == "WebGL")
                            {
                                excluded.DeleteArrayElementAtIndex(i);
                            }
                        }
                    }
                }

                // Đặt WebGL mặc định chạy Web High (index 1)
                SerializedProperty perPlatform = so.FindProperty("m_PerPlatformDefaultQuality");
                if (perPlatform != null)
                {
                    SerializedProperty webglProp = perPlatform.FindPropertyRelative("WebGL");
                    if (webglProp != null)
                    {
                        webglProp.intValue = 1;
                    }
                }

                SerializedProperty currentQuality = so.FindProperty("m_CurrentQuality");
                if (currentQuality != null)
                {
                    currentQuality.intValue = 1;
                }

                so.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        private static void ConfigureUrpAsset(
            UniversalRenderPipelineAsset asset,
            float renderScale,
            int msaaSamples,
            int shadowRes,
            float shadowDistance,
            int cascades,
            int softQuality,
            bool supportsHdr,
            bool additionalShadows)
        {
            asset.renderScale = renderScale;
            asset.msaaSampleCount = msaaSamples;
            asset.supportsHDR = supportsHdr;
            asset.shadowDistance = shadowDistance;
            asset.shadowCascadeCount = cascades;
            asset.shadowDepthBias = 0.6f;
            asset.shadowNormalBias = 0.8f;
            asset.useSRPBatcher = true;

            SerializedObject so = new SerializedObject(asset);
            SetProp(so, "m_MainLightShadowmapResolution", shadowRes);
            SetProp(so, "m_SoftShadowsSupported", 1);
            SetProp(so, "m_SoftShadowQuality", softQuality);
            SetProp(so, "m_AdditionalLightShadowsSupported", additionalShadows ? 1 : 0);
            SetProp(so, "m_AdditionalLightsShadowmapResolution", 1024);
            // WebGL 2 does not guarantee support for R16_UNorm render targets.
            SetProp(so, "m_AdditionalLightsCookieFormat", (int)LightCookieFormat.ColorHigh);
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(asset);
        }

        private static void SetProp(SerializedObject so, string propName, int value)
        {
            SerializedProperty prop = so.FindProperty(propName);
            if (prop != null)
            {
                prop.intValue = value;
            }
        }

        [MenuItem("Tools/Build WebGL (Builds/WebGL)")]
        public static void BuildWebGl()
        {
            ConfigureWebBuildProfile();

            const string outputDir = "Builds/WebGL";
            if (System.IO.Directory.Exists(outputDir))
            {
                System.IO.Directory.Delete(outputDir, true);
            }

            var options = new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = outputDir,
                target = BuildTarget.WebGL,
                options = BuildOptions.None
            };

            var report = BuildPipeline.BuildPlayer(options);
            Debug.Log($"[WebBuildConfigurator] Kết quả Build WebGL: {report.summary.result} (Lỗi: {report.summary.totalErrors}, Kích thước: {report.summary.totalSize / (1024f * 1024f):F2} MB)");
        }

        private static void TrySetWebGlWasmCodeOptimizationDiskSize()
        {
            Type userBuildSettingsType = Type.GetType("UnityEditor.WebGL.UserBuildSettings, UnityEditor.WebGL.Extensions");
            if (userBuildSettingsType == null)
            {
                Debug.LogWarning("[WebBuildConfigurator] Không tìm thấy UnityEditor.WebGL.UserBuildSettings; đã áp dụng Il2CppCodeGeneration.OptimizeSize.");
                return;
            }

            PropertyInfo prop = userBuildSettingsType.GetProperty("codeOptimization", BindingFlags.Public | BindingFlags.Static);
            if (prop != null && prop.PropertyType.IsEnum)
            {
                object diskSizeValue = Enum.Parse(prop.PropertyType, "DiskSize");
                prop.SetValue(null, diskSizeValue);
            }
        }
    }
}
