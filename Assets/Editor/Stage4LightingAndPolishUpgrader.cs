using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace Bai25.Editor
{
    public static class Stage4LightingAndPolishUpgrader
    {
        private const string ScenePath = "Assets/Scenes/LabLesson25.unity";
        private const string VolumeProfilePath = "Assets/Settings/LabVolumeProfile.asset";
        private const string MatDir = "Assets/Materials";
        private const string RigRootName = "Stage4_LightingRig";

        [MenuItem("Tools/Apply Stage 4 Lighting & Graphics Polish")]
        public static void ApplyStage4()
        {
            WebBuildConfigurator.ConfigureUrpAssetsAndQualityLevels();
            VolumeProfile profile = RebuildVolumeProfile();
            PolishMaterials();

            Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            ConfigureEnvironmentLighting();
            UpgradeSceneLightsAndProbes(profile);
            EnableInstrumentShadows();

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            Debug.Log("[Stage4LightingAndPolishUpgrader] Applied ACES post-processing, soft shadows, bench spotlight, trilight ambient, and PBR polish.");
        }

        private static VolumeProfile RebuildVolumeProfile()
        {
            VolumeProfile profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(VolumeProfilePath);
            if (profile == null)
            {
                profile = ScriptableObject.CreateInstance<VolumeProfile>();
                AssetDatabase.CreateAsset(profile, VolumeProfilePath);
            }
            else
            {
                Object[] subAssets = AssetDatabase.LoadAllAssetsAtPath(VolumeProfilePath);
                for (int i = 0; i < subAssets.Length; i++)
                {
                    if (subAssets[i] != null && subAssets[i] != profile)
                    {
                        Object.DestroyImmediate(subAssets[i], true);
                    }
                }
                profile.components.Clear();
            }

            var tonemap = ScriptableObject.CreateInstance<Tonemapping>();
            tonemap.name = "Tonemapping";
            tonemap.mode.Override(TonemappingMode.ACES);
            AddSubComponent(profile, tonemap);

            var colorAdj = ScriptableObject.CreateInstance<ColorAdjustments>();
            colorAdj.name = "ColorAdjustments";
            colorAdj.postExposure.Override(0.08f);
            colorAdj.contrast.Override(10f);
            colorAdj.saturation.Override(10f);
            AddSubComponent(profile, colorAdj);

            var bloom = ScriptableObject.CreateInstance<Bloom>();
            bloom.name = "Bloom";
            bloom.threshold.Override(1.15f);
            bloom.intensity.Override(0.24f);
            bloom.scatter.Override(0.55f);
            bloom.maxIterations.Override(3);
            bloom.highQualityFiltering.Override(false);
            AddSubComponent(profile, bloom);

            var vignette = ScriptableObject.CreateInstance<Vignette>();
            vignette.name = "Vignette";
            vignette.intensity.Override(0.16f);
            vignette.smoothness.Override(0.45f);
            AddSubComponent(profile, vignette);

            EditorUtility.SetDirty(profile);
            AssetDatabase.SaveAssets();
            return profile;
        }

        private static void AddSubComponent(VolumeProfile profile, VolumeComponent comp)
        {
            comp.active = true;
            profile.components.Add(comp);
            AssetDatabase.AddObjectToAsset(comp, profile);
        }

        private static void PolishMaterials()
        {
            TunePbr("Mat_Brass", metallic: 0.92f, smoothness: 0.78f);
            TunePbr("Mat_Metal", metallic: 0.82f, smoothness: 0.70f);
            TunePbr("Mat_CircuitBoard", metallic: 0.04f, smoothness: 0.42f);
            TunePbr("Mat_TableTop", metallic: 0.04f, smoothness: 0.46f);
            TunePbr("Mat_AmmeterCase", metallic: 0.14f, smoothness: 0.58f);
            TunePbr("Mat_VoltmeterCase", metallic: 0.14f, smoothness: 0.58f);
            TunePbr("Mat_Floor", metallic: 0.02f, smoothness: 0.34f);
            TunePbr("Mat_Wood", metallic: 0.02f, smoothness: 0.40f);
        }

        private static void TunePbr(string matName, float metallic, float smoothness)
        {
            Material mat = AssetDatabase.LoadAssetAtPath<Material>($"{MatDir}/{matName}.mat");
            if (mat == null) return;
            if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", metallic);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
            mat.enableInstancing = true;
            EditorUtility.SetDirty(mat);
        }

        private static void ConfigureEnvironmentLighting()
        {
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.62f, 0.69f, 0.78f);
            RenderSettings.ambientEquatorColor = new Color(0.50f, 0.49f, 0.46f);
            RenderSettings.ambientGroundColor = new Color(0.28f, 0.25f, 0.22f);
            RenderSettings.reflectionIntensity = 1.0f;
            RenderSettings.fog = false;
        }

        private static void UpgradeSceneLightsAndProbes(VolumeProfile profile)
        {
            foreach (Light light in Object.FindObjectsByType<Light>(FindObjectsSortMode.None))
            {
                if (light.type == LightType.Directional)
                {
                    light.transform.rotation = Quaternion.Euler(42f, -32f, 0f);
                    light.color = new Color(1.00f, 0.96f, 0.89f);
                    light.intensity = 1.35f;
                    light.shadows = LightShadows.Soft;
                    light.shadowStrength = 0.82f;
                    light.shadowBias = 0.03f;
                    light.shadowNormalBias = 0.35f;
                    EditorUtility.SetDirty(light);
                }
            }

            GameObject oldRig = GameObject.Find(RigRootName);
            if (oldRig != null) Object.DestroyImmediate(oldRig);

            var rig = new GameObject(RigRootName).transform;

            var benchSpotGo = new GameObject("BenchKeySpot");
            benchSpotGo.transform.SetParent(rig, false);
            benchSpotGo.transform.position = new Vector3(0.0f, 2.75f, 0.45f);
            benchSpotGo.transform.rotation = Quaternion.Euler(78f, 180f, 0f);
            Light spot = benchSpotGo.AddComponent<Light>();
            spot.type = LightType.Spot;
            spot.color = new Color(1.00f, 0.98f, 0.93f);
            spot.intensity = 2.8f;
            spot.range = 5.5f;
            spot.spotAngle = 68f;
            spot.innerSpotAngle = 36f;
            spot.shadows = LightShadows.Soft;
            spot.shadowStrength = 0.55f;
            spot.shadowBias = 0.02f;
            spot.shadowNormalBias = 0.25f;

            var skyFillGo = new GameObject("WindowCoolFill");
            skyFillGo.transform.SetParent(rig, false);
            skyFillGo.transform.position = new Vector3(-3.8f, 2.1f, 0.2f);
            Light fill = skyFillGo.AddComponent<Light>();
            fill.type = LightType.Point;
            fill.color = new Color(0.76f, 0.88f, 1.00f);
            fill.intensity = 0.65f;
            fill.range = 8.5f;
            fill.shadows = LightShadows.None;

            var probeGo = new GameObject("BenchReflectionProbe");
            probeGo.transform.SetParent(rig, false);
            probeGo.transform.position = new Vector3(0f, 1.45f, 0.2f);
            ReflectionProbe probe = probeGo.AddComponent<ReflectionProbe>();
            probe.mode = ReflectionProbeMode.Realtime;
            probe.refreshMode = ReflectionProbeRefreshMode.OnAwake;
            probe.resolution = 256;
            probe.boxProjection = true;
            probe.size = new Vector3(10f, 3.6f, 8f);
            probe.intensity = 0.9f;

            Volume vol = Object.FindFirstObjectByType<Volume>();
            if (vol == null)
            {
                var volGo = new GameObject("GlobalPostProcessVolume");
                volGo.transform.SetParent(rig, false);
                vol = volGo.AddComponent<Volume>();
            }
            vol.isGlobal = true;
            vol.priority = 1f;
            vol.sharedProfile = profile;
            EditorUtility.SetDirty(vol);

            Camera cam = Camera.main ?? Object.FindFirstObjectByType<Camera>();
            if (cam != null)
            {
                UniversalAdditionalCameraData camData = cam.GetComponent<UniversalAdditionalCameraData>();
                if (camData != null)
                {
                    camData.renderPostProcessing = true;
                    camData.renderShadows = true;
                    EditorUtility.SetDirty(camData);
                }
            }
        }

        private static void EnableInstrumentShadows()
        {
            GameObject bench = GameObject.Find("LabTable");
            if (bench == null) return;
            foreach (Renderer r in bench.GetComponentsInChildren<Renderer>(true))
            {
                if (r == null || r is SpriteRenderer || r is LineRenderer) continue;
                if (r.name.Contains("Glass") || r.name.Contains("Halo") || r.name.Contains("SlotGlow")) continue;
                r.shadowCastingMode = ShadowCastingMode.On;
                r.receiveShadows = true;
                EditorUtility.SetDirty(r);
            }
        }
    }
}
