using System.IO;
using Bai25.Player;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.XR.Management;
using UnityEditor.XR.Management.Metadata;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.XR.Management;
using UnityEngine.XR.OpenXR;
using UnityEngine.XR.OpenXR.Features.Interactions;

namespace Bai25.Editor
{
    public static class QuestVRBuildConfigurator
    {
        private const string DeviceMenu = "Tools/VR/XR Device Simulator";

        [MenuItem(DeviceMenu)]
        private static void ToggleDeviceSimulator()
        {
            LabPlatform.UseDeviceSimulator = !LabPlatform.UseDeviceSimulator;
            Menu.SetChecked(DeviceMenu, LabPlatform.UseDeviceSimulator);
        }

        [MenuItem(DeviceMenu, true)]
        private static bool CanToggleDeviceSimulator()
        {
            Menu.SetChecked(DeviceMenu, LabPlatform.UseDeviceSimulator);
            return !EditorApplication.isPlayingOrWillChangePlaymode;
        }

        private static void RequireLabScene()
        {
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(SceneBuilder.ScenePath) == null)
                throw new BuildFailedException($"Missing shared lab scene: {SceneBuilder.ScenePath}");
        }

        [MenuItem("Tools/VR/Build Meta Quest APK (Builds/Quest/Bai25_MetaQuest.apk)")]
        public static void BuildMetaQuestApk()
        {
            RequireLabScene();
            ConfigureAndroidOpenXrForQuest();

            const string outDir = "Builds/Quest";
            if (!Directory.Exists(outDir)) Directory.CreateDirectory(outDir);
            string apkPath = Path.Combine(outDir, "Bai25_MetaQuest.apk");
            if (File.Exists(apkPath)) File.Delete(apkPath);

            var options = new BuildPlayerOptions
            {
                scenes = new[] { SceneBuilder.ScenePath },
                locationPathName = apkPath,
                target = BuildTarget.Android,
                options = BuildOptions.None
            };

            var report = BuildPipeline.BuildPlayer(options);
            if (report.summary.result != UnityEditor.Build.Reporting.BuildResult.Succeeded)
                throw new BuildFailedException($"Quest build {report.summary.result}: {report.summary.totalErrors} errors.");
            Debug.Log($"[QuestVR] Meta Quest APK Build: {report.summary.result} (Errors: {report.summary.totalErrors}, Size: {report.summary.totalSize / (1024f * 1024f):F2} MB)");
        }

        private static void ConfigureAndroidOpenXrForQuest()
        {
            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android)
            {
                EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android);
            }

            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "com.nhom4.bai25.vr");
            PlayerSettings.productName = "Bai 25 VR Lab";
            PlayerSettings.companyName = "Nhom4_HUST";
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel29;
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.colorSpace = ColorSpace.Linear;
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.LandscapeLeft;

            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, false);
            PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new[] { GraphicsDeviceType.OpenGLES3 });

            EnableAndroidXrOnStart();

            var generalSettings = XRGeneralSettingsPerBuildTarget.XRGeneralSettingsForBuildTarget(BuildTargetGroup.Android);
            if (generalSettings != null && generalSettings.Manager != null)
            {
                XRPackageMetadataStore.AssignLoader(generalSettings.Manager, typeof(OpenXRLoader).FullName, BuildTargetGroup.Android);
                EditorUtility.SetDirty(generalSettings);
            }

            OpenXRSettings openXr = OpenXRSettings.GetSettingsForBuildTargetGroup(BuildTargetGroup.Android);
            if (openXr != null)
            {
                var touchProfile = openXr.GetFeature<OculusTouchControllerProfile>();
                if (touchProfile != null) touchProfile.enabled = true;

                foreach (var feature in openXr.GetFeatures())
                {
                    if (feature == null) continue;
                    string typeName = feature.GetType().Name;
                    if (typeName.Contains("OculusQuest"))
                    {
                        feature.enabled = false;
                        EditorUtility.SetDirty(feature);
                    }
                    else if (typeName == "MetaQuestFeature" || typeName.Contains("MetaQuestTouch"))
                    {
                        feature.enabled = true;
                        EditorUtility.SetDirty(feature);
                    }
                }
                if (touchProfile != null) EditorUtility.SetDirty(touchProfile);
                EditorUtility.SetDirty(openXr);
            }

            AssetDatabase.SaveAssets();
        }

        private static void EnableAndroidXrOnStart()
        {
            const BuildTargetGroup group = BuildTargetGroup.Android;
            var perTarget = EditorBuildSettings.TryGetConfigObject(XRGeneralSettings.settingsKey, out XRGeneralSettingsPerBuildTarget settings)
                ? settings
                : null;
            if (perTarget == null)
            {
                perTarget = ScriptableObject.CreateInstance<XRGeneralSettingsPerBuildTarget>();
                const string dir = "Assets/XR";
                if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);
                AssetDatabase.CreateAsset(perTarget, $"{dir}/XRGeneralSettingsPerBuildTarget.asset");
                EditorBuildSettings.AddConfigObject(XRGeneralSettings.settingsKey, perTarget, true);
            }

            if (!perTarget.HasSettingsForBuildTarget(group))
            {
                perTarget.CreateDefaultManagerSettingsForBuildTarget(group);
            }

            var gen = perTarget.SettingsForBuildTarget(group);
            if (gen != null)
            {
                gen.InitManagerOnStart = true;
                EditorUtility.SetDirty(gen);
            }
            EditorUtility.SetDirty(perTarget);
            AssetDatabase.SaveAssets();
        }
    }
}
