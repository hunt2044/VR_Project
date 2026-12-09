using System;
using Bai25.Interaction;
using Bai25.Lab;
using Bai25.Player;
using Bai25.UI;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Bai25.Editor
{
    /// <summary>
    /// Dựng toàn bộ scene 3D "Phòng thực hành Bài 25" bằng code qua menu Tools/Build Lab Scene.
    /// Tối ưu 60 FPS WebGL: Baked GI, Light Probes, Reflection Probe, Static Batching, GPU Instancing,
    /// texture procedural rõ nét, và Post-processing nhẹ.
    /// </summary>
    public static class SceneBuilder
    {
        private const string ScenePath = "Assets/Scenes/LabLesson25.unity";
        private const string MaterialsDir = "Assets/Materials";
        private const string VolumeProfilePath = "Assets/Settings/LabVolumeProfile.asset";

        private static readonly StaticEditorFlags RoomStaticFlags =
            StaticEditorFlags.ContributeGI |
            StaticEditorFlags.BatchingStatic |
            StaticEditorFlags.ReflectionProbeStatic;

        [MenuItem("Tools/Build Lab Scene")]
        public static void BuildLabScene()
        {
            EnsureFolders();
            WebBuildConfigurator.ConfigureUrpAssetsAndQualityLevels();

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            Shader urpLit = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");

            // Sinh texture procedural bằng code
            Texture2D texFloor = ProceduralTextureFactory.CreateFloorTileTexture();
            Texture2D texWood = ProceduralTextureFactory.CreateTableWoodTexture();
            Texture2D texAmmeterDial = ProceduralTextureFactory.CreateMeterDialTexture(
                "Tex_AmmeterDial", new[] { "0", "0,1", "0,2", "0,3", "0,4", "0,5" }, "A", new Color(0.10f, 0.30f, 0.65f));
            Texture2D texVoltmeterDial = ProceduralTextureFactory.CreateMeterDialTexture(
                "Tex_VoltmeterDial", new[] { "0", "1", "2", "3", "4", "5", "6" }, "V", new Color(0.10f, 0.45f, 0.38f));
            Texture2D texBat1V5 = ProceduralTextureFactory.CreateBatteryLabelTexture("Tex_Battery1V5", "1,5V", new Color(0.18f, 0.62f, 0.32f));
            Texture2D texBat3V = ProceduralTextureFactory.CreateBatteryLabelTexture("Tex_Battery3V", "3V", new Color(0.18f, 0.46f, 0.82f));
            Texture2D texBat6V = ProceduralTextureFactory.CreateBatteryLabelTexture("Tex_Battery6V", "6V", new Color(0.84f, 0.30f, 0.18f));

            // Vật liệu URP/Lit tối ưu (dùng chung tối đa, bật GPU Instancing)
            Material matFloor = CreateLitMaterial("Mat_Floor", urpLit, Color.white, 0f, 0.25f, texFloor, new Vector2(5f, 4f));
            Material matWall = CreateLitMaterial("Mat_Wall", urpLit, new Color(0.93f, 0.94f, 0.96f), 0f, 0.15f);
            Material matTrim = CreateLitMaterial("Mat_WallTrim", urpLit, new Color(0.76f, 0.78f, 0.82f), 0f, 0.25f);
            Material matCeiling = CreateLitMaterial("Mat_Ceiling", urpLit, new Color(0.96f, 0.96f, 0.97f), 0f, 0.1f);
            Material matGlass = CreateTransparentMaterial("Mat_Glass", urpLit, new Color(0.78f, 0.90f, 0.98f, 0.24f), 0.92f);
            Material matWood = CreateLitMaterial("Mat_Wood", urpLit, new Color(0.60f, 0.43f, 0.27f), 0f, 0.35f);
            Material matMetal = CreateLitMaterial("Mat_Metal", urpLit, new Color(0.32f, 0.35f, 0.40f), 0.78f, 0.65f);
            Material matDarkPlastic = CreateLitMaterial("Mat_DarkPlastic", urpLit, new Color(0.14f, 0.16f, 0.19f), 0.05f, 0.42f);
            Material matBlackboard = CreateLitMaterial("Mat_Blackboard", urpLit, new Color(0.10f, 0.23f, 0.15f), 0f, 0.20f);
            Material matTableTop = CreateLitMaterial("Mat_TableTop", urpLit, Color.white, 0.05f, 0.38f, texWood, new Vector2(2f, 1f));
            Material matBoard = CreateLitMaterial("Mat_CircuitBoard", urpLit, new Color(0.12f, 0.27f, 0.21f), 0f, 0.32f);
            Material matSlot = CreateLitMaterial("Mat_BoardSlot", urpLit, new Color(0.22f, 0.34f, 0.42f), 0.05f, 0.35f);
            Material matWireRed = CreateLitMaterial("Mat_WireRed", urpLit, new Color(0.82f, 0.18f, 0.16f), 0f, 0.55f);
            Material matWireBlack = CreateLitMaterial("Mat_WireBlack", urpLit, new Color(0.13f, 0.14f, 0.17f), 0f, 0.55f);
            Material matBat1V5 = CreateLitMaterial("Mat_Battery1V5", urpLit, Color.white, 0.25f, 0.65f, texBat1V5, Vector2.one);
            Material matBat3V = CreateLitMaterial("Mat_Battery3V", urpLit, Color.white, 0.25f, 0.65f, texBat3V, Vector2.one);
            Material matBat6V = CreateLitMaterial("Mat_Battery6V", urpLit, Color.white, 0.25f, 0.65f, texBat6V, Vector2.one);
            Material matAmmeterCase = CreateLitMaterial("Mat_AmmeterCase", urpLit, new Color(0.20f, 0.38f, 0.54f), 0.12f, 0.52f);
            Material matVoltmeterCase = CreateLitMaterial("Mat_VoltmeterCase", urpLit, new Color(0.22f, 0.48f, 0.44f), 0.12f, 0.52f);
            Material matAmmeterDial = CreateLitMaterial("Mat_AmmeterDial", urpLit, Color.white, 0f, 0.25f, texAmmeterDial, Vector2.one);
            Material matVoltmeterDial = CreateLitMaterial("Mat_VoltmeterDial", urpLit, Color.white, 0f, 0.25f, texVoltmeterDial, Vector2.one);
            Material matLcdBg = CreateLitMaterial("Mat_LcdBg", urpLit, new Color(0.08f, 0.14f, 0.11f), 0f, 0.60f);
            Material matNeedle = CreateLitMaterial("Mat_Needle", urpLit, new Color(0.88f, 0.14f, 0.14f), 0.1f, 0.50f);
            Material matLampGlass = CreateTransparentMaterial("Mat_LampGlass", urpLit, new Color(0.94f, 0.94f, 0.88f, 0.48f), 0.92f);
            Material matBrass = CreateLitMaterial("Mat_Brass", urpLit, new Color(0.82f, 0.65f, 0.24f), 0.85f, 0.72f);
            Material matCeramic = CreateLitMaterial("Mat_Ceramic", urpLit, new Color(0.90f, 0.89f, 0.85f), 0f, 0.60f);
            Material matBookBlue = CreateLitMaterial("Mat_BookBlue", urpLit, new Color(0.22f, 0.36f, 0.58f), 0f, 0.30f);

            SetupLightingAndProbes();
            SetupLightPostProcessing();

            BuildRoom(matFloor, matWall, matTrim, matCeiling, matGlass, matWood, matMetal, matBlackboard, matBookBlue,
                out InteractableObject blackboardInteractable);

            BuildLabTableAndInstruments(
                matTableTop, matWood, matBoard, matSlot, matWireRed, matWireBlack,
                matBat1V5, matBat3V, matBat6V, matAmmeterCase, matVoltmeterCase,
                matAmmeterDial, matVoltmeterDial, matLcdBg, matNeedle, matLampGlass, matGlass,
                matBrass, matCeramic, matDarkPlastic, matMetal, matBookBlue,
                out LabBenchController labBench, out Transform tableTopTransform);

            CreateEventSystem();
            CrosshairHUD hud = BuildHudCanvas();
            BuildPlayer(labBench, hud, tableTopTransform);

            if (blackboardInteractable != null)
            {
                blackboardInteractable.Configure(LabDeviceKind.Blackboard, "[E] Xem hướng dẫn trên bảng đen", false);
            }

            // Lưu scene trước khi bake để Unity tạo thư mục Lightmap đúng theo tên scene
            EditorSceneManager.SaveScene(scene, ScenePath);
            ConfigureAndBakeLightmap();

            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(ScenePath, true)
            };
            AssetDatabase.SaveAssets();
            Debug.Log($"[SceneBuilder] Đã dựng xong scene 3D tối ưu 60 FPS tại {ScenePath}");
        }

        [MenuItem("Tools/Bake Lab Lighting")]
        public static void ConfigureAndBakeLightmap()
        {
            LightmapEditorSettings.maxAtlasSize = 1024;
            LightmapEditorSettings.bakeResolution = 10f;
            LightmapEditorSettings.bounces = 2;
            LightmapEditorSettings.lightmapper = LightmapEditorSettings.Lightmapper.ProgressiveCPU;
            Lightmapping.Bake();
        }

        private static void EnsureFolders()
        {
            if (!AssetDatabase.IsValidFolder("Assets/Scenes")) AssetDatabase.CreateFolder("Assets", "Scenes");
            if (!AssetDatabase.IsValidFolder(MaterialsDir)) AssetDatabase.CreateFolder("Assets", "Materials");
            if (!AssetDatabase.IsValidFolder("Assets/Settings")) AssetDatabase.CreateFolder("Assets", "Settings");
        }

        private static Material CreateLitMaterial(
            string name,
            Shader shader,
            Color color,
            float metallic = 0f,
            float smoothness = 0.4f,
            Texture2D mainTex = null,
            Vector2? tiling = null)
        {
            string path = $"{MaterialsDir}/{name}.mat";
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, path);
            }
            else
            {
                mat.shader = shader;
            }

            mat.color = color;
            mat.enableInstancing = true;
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", metallic);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
            if (mat.HasProperty("_Surface")) mat.SetFloat("_Surface", 0f);

            if (mainTex != null)
            {
                mat.mainTexture = mainTex;
                if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", mainTex);
                Vector2 t = tiling ?? Vector2.one;
                mat.mainTextureScale = t;
                if (mat.HasProperty("_BaseMap_ST")) mat.SetTextureScale("_BaseMap", t);
            }

            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Material CreateTransparentMaterial(string name, Shader shader, Color color, float smoothness)
        {
            string path = $"{MaterialsDir}/{name}.mat";
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, path);
            }
            else
            {
                mat.shader = shader;
            }

            mat.color = color;
            mat.enableInstancing = true;
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
            if (mat.HasProperty("_Surface")) mat.SetFloat("_Surface", 1f);
            mat.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
            mat.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
            mat.SetInt("_ZWrite", 0);
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.renderQueue = (int)RenderQueue.Transparent;
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static void SetupLightingAndProbes()
        {
            // Ambient kiểu gradient nhẹ màu phòng học ấm-trung tính
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.58f, 0.62f, 0.68f);
            RenderSettings.ambientEquatorColor = new Color(0.48f, 0.50f, 0.54f);
            RenderSettings.ambientGroundColor = new Color(0.32f, 0.30f, 0.28f);

            // 1 Directional Light Realtime duy nhất (shadow mềm, distance 15 m, 2 cascades)
            GameObject dirGo = new GameObject("Directional Light");
            Light dir = dirGo.AddComponent<Light>();
            dir.type = LightType.Directional;
            dir.lightmapBakeType = LightmapBakeType.Realtime;
            dir.intensity = 0.55f;
            dir.color = new Color(1.0f, 0.97f, 0.92f);
            dir.shadows = LightShadows.Soft;
            dir.shadowStrength = 0.65f;
            dirGo.transform.rotation = Quaternion.Euler(48f, -32f, 0f);

            // 3 Đèn trần đặt Baked để tối ưu WebGL 60 FPS
            Vector3[] ceilingLights =
            {
                new Vector3(-2.5f, 2.95f, 1.5f),
                new Vector3(2.5f, 2.95f, 1.5f),
                new Vector3(0f, 2.95f, -1.8f)
            };

            for (int i = 0; i < ceilingLights.Length; i++)
            {
                GameObject ptGo = new GameObject($"CeilingLight_Baked_{i + 1}");
                ptGo.transform.position = ceilingLights[i];
                Light pt = ptGo.AddComponent<Light>();
                pt.type = LightType.Point;
                pt.lightmapBakeType = LightmapBakeType.Baked;
                pt.range = 9.5f;
                pt.intensity = 4.5f;
                pt.color = new Color(1.0f, 0.96f, 0.90f);
                pt.shadows = LightShadows.None;
            }

            // Light Probe Group quanh bàn thí nghiệm cho các vật động (pin, đồng hồ, đèn)
            GameObject probeGo = new GameObject("LabLightProbes");
            LightProbeGroup lpg = probeGo.AddComponent<LightProbeGroup>();
            var probePositions = new System.Collections.Generic.List<Vector3>();
            float[] xs = { -1.4f, 0f, 1.4f };
            float[] ys = { 0.98f, 1.55f };
            float[] zs = { -0.6f, 0.2f, 1.0f };
            foreach (float x in xs)
                foreach (float y in ys)
                    foreach (float z in zs)
                        probePositions.Add(new Vector3(x, y, z));
            lpg.probePositions = probePositions.ToArray();

            // 1 Reflection Probe Baked ở giữa phòng cho kim loại & kính
            GameObject reflGo = new GameObject("RoomReflectionProbe");
            reflGo.transform.position = new Vector3(0f, 1.7f, 0f);
            ReflectionProbe rp = reflGo.AddComponent<ReflectionProbe>();
            rp.mode = ReflectionProbeMode.Baked;
            rp.size = new Vector3(10.5f, 3.6f, 8.5f);
            rp.resolution = 128;
            rp.boxProjection = true;
        }

        private static void SetupLightPostProcessing()
        {
            VolumeProfile profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(VolumeProfilePath);
            if (profile == null)
            {
                profile = ScriptableObject.CreateInstance<VolumeProfile>();
                AssetDatabase.CreateAsset(profile, VolumeProfilePath);
            }
            else
            {
                profile.components.Clear();
            }

            Tonemapping tonemap = profile.Add<Tonemapping>(true);
            tonemap.mode.value = TonemappingMode.Neutral;
            tonemap.mode.overrideState = true;

            ColorAdjustments colorAdj = profile.Add<ColorAdjustments>(true);
            colorAdj.postExposure.value = 0.08f;
            colorAdj.postExposure.overrideState = true;
            colorAdj.contrast.value = 6f;
            colorAdj.contrast.overrideState = true;
            colorAdj.saturation.value = 5f;
            colorAdj.saturation.overrideState = true;

            // Bloom rất nhẹ cho dây tóc đèn thí nghiệm (không dùng SSAO/MotionBlur/DoF)
            Bloom bloom = profile.Add<Bloom>(true);
            bloom.intensity.value = 0.20f;
            bloom.intensity.overrideState = true;
            bloom.threshold.value = 1.15f;
            bloom.threshold.overrideState = true;
            bloom.scatter.value = 0.45f;
            bloom.scatter.overrideState = true;

            EditorUtility.SetDirty(profile);

            GameObject volGo = new GameObject("GlobalPostVolume");
            Volume vol = volGo.AddComponent<Volume>();
            vol.isGlobal = true;
            vol.sharedProfile = profile;
        }

        private static void BuildRoom(
            Material matFloor,
            Material matWall,
            Material matTrim,
            Material matCeiling,
            Material matGlass,
            Material matWood,
            Material matMetal,
            Material matBlackboard,
            Material matBookBlue,
            out InteractableObject blackboardInteractable)
        {
            GameObject roomRoot = new GameObject("Room");

            CreateStaticPrimitive("Floor", PrimitiveType.Cube, roomRoot.transform,
                new Vector3(0f, -0.1f, 0f), new Vector3(10f, 0.2f, 8f), matFloor, castShadows: false);
            CreateStaticPrimitive("Ceiling", PrimitiveType.Cube, roomRoot.transform,
                new Vector3(0f, 3.3f, 0f), new Vector3(10f, 0.2f, 8f), matCeiling, castShadows: false);

            CreateStaticPrimitive("Wall_Back", PrimitiveType.Cube, roomRoot.transform,
                new Vector3(0f, 1.6f, 4.1f), new Vector3(10f, 3.2f, 0.2f), matWall);

            // Chân tường (baseboard) tạo chiều sâu
            CreateStaticPrimitive("Baseboard_Back", PrimitiveType.Cube, roomRoot.transform,
                new Vector3(0f, 0.06f, 3.99f), new Vector3(10f, 0.12f, 0.03f), matTrim, castShadows: false);
            CreateStaticPrimitive("Baseboard_Left", PrimitiveType.Cube, roomRoot.transform,
                new Vector3(-4.99f, 0.06f, 0f), new Vector3(0.03f, 0.12f, 8f), matTrim, castShadows: false);
            CreateStaticPrimitive("Baseboard_Right", PrimitiveType.Cube, roomRoot.transform,
                new Vector3(4.99f, 0.06f, 0f), new Vector3(0.03f, 0.12f, 8f), matTrim, castShadows: false);

            // Tường trước khoét cửa ra vào
            CreateStaticPrimitive("Wall_Front_Left", PrimitiveType.Cube, roomRoot.transform,
                new Vector3(-2.8f, 1.6f, -4.1f), new Vector3(4.4f, 3.2f, 0.2f), matWall);
            CreateStaticPrimitive("Wall_Front_Right", PrimitiveType.Cube, roomRoot.transform,
                new Vector3(2.8f, 1.6f, -4.1f), new Vector3(4.4f, 3.2f, 0.2f), matWall);
            CreateStaticPrimitive("Wall_Front_Top", PrimitiveType.Cube, roomRoot.transform,
                new Vector3(0f, 2.7f, -4.1f), new Vector3(1.2f, 1.0f, 0.2f), matWall);
            CreateStaticPrimitive("Door_Panel", PrimitiveType.Cube, roomRoot.transform,
                new Vector3(0f, 1.1f, -4.05f), new Vector3(1.16f, 2.18f, 0.06f), matWood);

            BuildWallWithWindow("Wall_Left", -5.1f, roomRoot.transform, matWall, matGlass, matTrim);
            BuildWallWithWindow("Wall_Right", 5.1f, roomRoot.transform, matWall, matGlass, matTrim);

            // Bảng đen có khung gỗ + khay phấn + 2 viên phấn
            GameObject boardGo = CreateStaticPrimitive("Blackboard", PrimitiveType.Cube, roomRoot.transform,
                new Vector3(0f, 1.75f, 3.96f), new Vector3(3.4f, 1.35f, 0.06f), matBlackboard);
            CreateStaticPrimitive("BlackboardFrameBottom", PrimitiveType.Cube, roomRoot.transform,
                new Vector3(0f, 1.04f, 3.92f), new Vector3(3.52f, 0.06f, 0.14f), matWood);
            CreateStaticPrimitive("BlackboardFrameTop", PrimitiveType.Cube, roomRoot.transform,
                new Vector3(0f, 2.45f, 3.95f), new Vector3(3.52f, 0.06f, 0.08f), matWood);
            CreateStaticPrimitive("Chalk1", PrimitiveType.Cylinder, roomRoot.transform,
                new Vector3(-0.35f, 1.08f, 3.88f), new Vector3(0.014f, 0.04f, 0.014f), matCeiling, castShadows: false)
                .transform.localRotation = Quaternion.Euler(0f, 15f, 90f);
            CreateStaticPrimitive("Chalk2", PrimitiveType.Cylinder, roomRoot.transform,
                new Vector3(-0.22f, 1.08f, 3.88f), new Vector3(0.014f, 0.035f, 0.014f), matCeiling, castShadows: false)
                .transform.localRotation = Quaternion.Euler(0f, -10f, 90f);
            CreateWorldLabel("BlackboardTitle", boardGo.transform,
                "BAI 25: DO I VA U\n(Nhan [E] xem huong dan)",
                new Vector3(0f, 0f, -0.04f), Quaternion.identity, 1.6f, 3.0f, 0.8f, Color.white);
            blackboardInteractable = boardGo.AddComponent<InteractableObject>();
            blackboardInteractable.Configure(LabDeviceKind.Blackboard, "[E] Xem hướng dẫn trên bảng đen", false,
                boardGo.GetComponent<Renderer>());

            // 2 tủ kệ + đồ vật trang trí nhỏ trên kệ
            BuildCabinet("Cabinet_1", roomRoot.transform, new Vector3(-3.8f, 0f, 3.45f), matWood, matBookBlue);
            BuildCabinet("Cabinet_2", roomRoot.transform, new Vector3(3.8f, 0f, 3.45f), matWood, matGlass);

            // 3 ghế quanh phòng
            BuildChair("Chair_1", roomRoot.transform, new Vector3(-1.3f, 0f, -1.1f), Quaternion.Euler(0f, 20f, 0f), matWood, matMetal);
            BuildChair("Chair_2", roomRoot.transform, new Vector3(1.3f, 0f, -1.1f), Quaternion.Euler(0f, -20f, 0f), matWood, matMetal);
            BuildChair("Chair_3", roomRoot.transform, new Vector3(0f, 0f, 1.25f), Quaternion.Euler(0f, 180f, 0f), matWood, matMetal);
        }

        private static void BuildWallWithWindow(string prefix, float xPos, Transform parent, Material matWall, Material matGlass, Material matTrim)
        {
            CreateStaticPrimitive($"{prefix}_Bottom", PrimitiveType.Cube, parent,
                new Vector3(xPos, 0.55f, 0f), new Vector3(0.2f, 1.1f, 8f), matWall);
            CreateStaticPrimitive($"{prefix}_Top", PrimitiveType.Cube, parent,
                new Vector3(xPos, 2.75f, 0f), new Vector3(0.2f, 0.9f, 8f), matWall);
            CreateStaticPrimitive($"{prefix}_South", PrimitiveType.Cube, parent,
                new Vector3(xPos, 1.7f, -2.5f), new Vector3(0.2f, 1.2f, 3.0f), matWall);
            CreateStaticPrimitive($"{prefix}_North", PrimitiveType.Cube, parent,
                new Vector3(xPos, 1.7f, 2.5f), new Vector3(0.2f, 1.2f, 3.0f), matWall);
            CreateStaticPrimitive($"{prefix}_Sill", PrimitiveType.Cube, parent,
                new Vector3(xPos > 0 ? xPos - 0.08f : xPos + 0.08f, 1.1f, 0f), new Vector3(0.14f, 0.04f, 2.06f), matTrim, castShadows: false);
            CreateStaticPrimitive($"{prefix}_MullionV", PrimitiveType.Cube, parent,
                new Vector3(xPos, 1.7f, 0f), new Vector3(0.05f, 1.2f, 0.04f), matTrim, castShadows: false);
            CreateStaticPrimitive($"{prefix}_MullionH", PrimitiveType.Cube, parent,
                new Vector3(xPos, 1.7f, 0f), new Vector3(0.05f, 0.04f, 2.0f), matTrim, castShadows: false);
            CreateStaticPrimitive($"{prefix}_WindowGlass", PrimitiveType.Cube, parent,
                new Vector3(xPos, 1.7f, 0f), new Vector3(0.03f, 1.2f, 2.0f), matGlass, castShadows: false);
        }

        private static void BuildCabinet(string name, Transform parent, Vector3 pos, Material matWood, Material propMat)
        {
            GameObject cab = new GameObject(name);
            cab.transform.SetParent(parent, false);
            cab.transform.position = pos;
            CreateStaticPrimitive("Body", PrimitiveType.Cube, cab.transform, new Vector3(0f, 0.9f, 0f), new Vector3(1.4f, 1.8f, 0.55f), matWood);
            // Vài cuốn sách / hộp nhỏ trên nóc tủ
            CreateStaticPrimitive("PropBox", PrimitiveType.Cube, cab.transform, new Vector3(-0.25f, 1.86f, 0f), new Vector3(0.32f, 0.12f, 0.24f), propMat, castShadows: false);
            CreateStaticPrimitive("PropBook", PrimitiveType.Cube, cab.transform, new Vector3(0.25f, 1.83f, 0f), new Vector3(0.24f, 0.06f, 0.30f), propMat, castShadows: false);
        }

        private static void BuildChair(string name, Transform parent, Vector3 pos, Quaternion rot, Material matWood, Material matMetal)
        {
            GameObject chair = new GameObject(name);
            chair.transform.SetParent(parent, false);
            chair.transform.SetPositionAndRotation(pos, rot);
            CreateStaticPrimitive("Seat", PrimitiveType.Cube, chair.transform, new Vector3(0f, 0.45f, 0f), new Vector3(0.45f, 0.05f, 0.45f), matWood);
            CreateStaticPrimitive("Backrest", PrimitiveType.Cube, chair.transform, new Vector3(0f, 0.72f, -0.20f), new Vector3(0.45f, 0.50f, 0.05f), matWood);
            CreateStaticPrimitive("LegFL", PrimitiveType.Cylinder, chair.transform, new Vector3(-0.18f, 0.22f, 0.18f), new Vector3(0.04f, 0.22f, 0.04f), matMetal, castShadows: false);
            CreateStaticPrimitive("LegFR", PrimitiveType.Cylinder, chair.transform, new Vector3(0.18f, 0.22f, 0.18f), new Vector3(0.04f, 0.22f, 0.04f), matMetal, castShadows: false);
            CreateStaticPrimitive("LegBL", PrimitiveType.Cylinder, chair.transform, new Vector3(-0.18f, 0.22f, -0.18f), new Vector3(0.04f, 0.22f, 0.04f), matMetal, castShadows: false);
            CreateStaticPrimitive("LegBR", PrimitiveType.Cylinder, chair.transform, new Vector3(0.18f, 0.22f, -0.18f), new Vector3(0.04f, 0.22f, 0.04f), matMetal, castShadows: false);
        }

        private static void BuildLabTableAndInstruments(
            Material matTableTop,
            Material matWood,
            Material matBoard,
            Material matSlot,
            Material matWireRed,
            Material matWireBlack,
            Material matBat1V5,
            Material matBat3V,
            Material matBat6V,
            Material matAmmeterCase,
            Material matVoltmeterCase,
            Material matAmmeterDial,
            Material matVoltmeterDial,
            Material matLcdBg,
            Material matNeedle,
            Material matLampGlass,
            Material matGlassCover,
            Material matBrass,
            Material matCeramic,
            Material matDarkPlastic,
            Material matMetal,
            Material matBookBlue,
            out LabBenchController labBench,
            out Transform tableTopTransform)
        {
            GameObject tableRoot = new GameObject("LabTable");
            tableRoot.transform.position = new Vector3(0f, 0f, 0.2f);
            labBench = tableRoot.AddComponent<LabBenchController>();

            // Mặt bàn 2,0 x 0,9 m bo cạnh bằng mesh procedural
            Mesh tableMesh = ProceduralMeshFactory.CreateBeveledBox("Mesh_TableTop", new Vector3(2.0f, 0.06f, 0.9f), 0.015f);
            GameObject tableTop = CreateCustomMesh("TableTop", tableMesh, tableRoot.transform,
                new Vector3(0f, 0.87f, 0f), matTableTop, staticFlag: true, addBoxCollider: true);
            tableTopTransform = tableTop.transform;
            CreateStaticPrimitive("TableTrimFront", PrimitiveType.Cube, tableRoot.transform,
                new Vector3(0f, 0.87f, -0.455f), new Vector3(2.02f, 0.05f, 0.015f), matDarkPlastic, castShadows: false);
            CreateStaticPrimitive("TableTrimBack", PrimitiveType.Cube, tableRoot.transform,
                new Vector3(0f, 0.87f, 0.455f), new Vector3(2.02f, 0.05f, 0.015f), matDarkPlastic, castShadows: false);

            CreateStaticPrimitive("Leg1", PrimitiveType.Cube, tableRoot.transform, new Vector3(-0.90f, 0.42f, -0.36f), new Vector3(0.08f, 0.84f, 0.08f), matWood);
            CreateStaticPrimitive("Leg2", PrimitiveType.Cube, tableRoot.transform, new Vector3(0.90f, 0.42f, -0.36f), new Vector3(0.08f, 0.84f, 0.08f), matWood);
            CreateStaticPrimitive("Leg3", PrimitiveType.Cube, tableRoot.transform, new Vector3(-0.90f, 0.42f, 0.36f), new Vector3(0.08f, 0.84f, 0.08f), matWood);
            CreateStaticPrimitive("Leg4", PrimitiveType.Cube, tableRoot.transform, new Vector3(0.90f, 0.42f, 0.36f), new Vector3(0.08f, 0.84f, 0.08f), matWood);

            // Đồ vật nhỏ góc phải bàn (cuốn sổ + giá 2 ống nghiệm)
            CreateStaticPrimitive("LabNotebook", PrimitiveType.Cube, tableRoot.transform,
                new Vector3(0.84f, 0.912f, 0.22f), new Vector3(0.20f, 0.024f, 0.28f), matBookBlue, castShadows: false);
            CreateStaticPrimitive("TestTubeRack", PrimitiveType.Cube, tableRoot.transform,
                new Vector3(0.84f, 0.92f, -0.18f), new Vector3(0.14f, 0.04f, 0.08f), matWood, castShadows: false);
            CreateStaticPrimitive("TestTube1", PrimitiveType.Cylinder, tableRoot.transform,
                new Vector3(0.81f, 0.98f, -0.18f), new Vector3(0.024f, 0.06f, 0.024f), matGlassCover, castShadows: false);
            CreateStaticPrimitive("TestTube2", PrimitiveType.Cylinder, tableRoot.transform,
                new Vector3(0.87f, 0.98f, -0.18f), new Vector3(0.024f, 0.06f, 0.024f), matGlassCover, castShadows: false);

            // Bảng mạch tĩnh bo cạnh
            Mesh boardMesh = ProceduralMeshFactory.CreateBeveledBox("Mesh_CircuitBoard", new Vector3(1.18f, 0.016f, 0.60f), 0.005f);
            CreateCustomMesh("CircuitBoardBase", boardMesh, tableRoot.transform,
                new Vector3(0.08f, 0.908f, -0.04f), matBoard, staticFlag: true, addBoxCollider: true, castShadows: false);
            CreateNoCol("BoardStandoff1", PrimitiveType.Cylinder, tableRoot.transform, new Vector3(-0.48f, 0.914f, 0.23f), new Vector3(0.02f, 0.012f, 0.02f), matBrass, staticFlag: true, castShadows: false);
            CreateNoCol("BoardStandoff2", PrimitiveType.Cylinder, tableRoot.transform, new Vector3(0.64f, 0.914f, 0.23f), new Vector3(0.02f, 0.012f, 0.02f), matBrass, staticFlag: true, castShadows: false);
            CreateNoCol("BoardStandoff3", PrimitiveType.Cylinder, tableRoot.transform, new Vector3(-0.48f, 0.914f, -0.31f), new Vector3(0.02f, 0.012f, 0.02f), matBrass, staticFlag: true, castShadows: false);
            CreateNoCol("BoardStandoff4", PrimitiveType.Cylinder, tableRoot.transform, new Vector3(0.64f, 0.914f, -0.31f), new Vector3(0.02f, 0.012f, 0.02f), matBrass, staticFlag: true, castShadows: false);

            Transform batterySlot = CreateSlotMarker("Slot_Battery", tableRoot.transform, new Vector3(-0.30f, 0.918f, 0.14f), new Vector3(0.18f, 0.006f, 0.14f), matSlot);
            CreateNoCol("BatHolderBase", PrimitiveType.Cube, tableRoot.transform, new Vector3(-0.30f, 0.924f, 0.14f), new Vector3(0.14f, 0.012f, 0.10f), matDarkPlastic, staticFlag: true, castShadows: false);
            CreateNoCol("BatClipPos", PrimitiveType.Cube, tableRoot.transform, new Vector3(-0.30f, 0.95f, 0.195f), new Vector3(0.03f, 0.05f, 0.008f), matBrass, staticFlag: true, castShadows: false);
            CreateNoCol("BatClipNeg", PrimitiveType.Cube, tableRoot.transform, new Vector3(-0.30f, 0.95f, 0.085f), new Vector3(0.03f, 0.05f, 0.008f), matMetal, staticFlag: true, castShadows: false);

            Transform switchSlot = CreateSlotMarker("Slot_Switch", tableRoot.transform, new Vector3(0.08f, 0.918f, 0.14f), new Vector3(0.18f, 0.006f, 0.14f), matSlot);
            Transform lampSlot = CreateSlotMarker("Slot_Lamp", tableRoot.transform, new Vector3(0.44f, 0.918f, 0.14f), new Vector3(0.18f, 0.006f, 0.14f), matSlot);
            Transform ammeterSlot = CreateSlotMarker("Slot_Ammeter", tableRoot.transform, new Vector3(-0.17f, 0.918f, -0.17f), new Vector3(0.24f, 0.006f, 0.18f), matSlot);
            Transform voltmeterSlot = CreateSlotMarker("Slot_Voltmeter", tableRoot.transform, new Vector3(0.30f, 0.918f, -0.17f), new Vector3(0.24f, 0.006f, 0.18f), matSlot);

            CreateCurvedJumperWire("Wire_BatToSwitch", tableRoot.transform,
                new Vector3(-0.22f, 0.923f, 0.14f), new Vector3(-0.15f, 0.96f, 0.16f),
                new Vector3(-0.04f, 0.96f, 0.16f), new Vector3(0.02f, 0.928f, 0.14f), matWireRed, matBrass);
            CreateCurvedJumperWire("Wire_SwitchToLamp", tableRoot.transform,
                new Vector3(0.14f, 0.928f, 0.14f), new Vector3(0.20f, 0.96f, 0.16f),
                new Vector3(0.32f, 0.96f, 0.16f), new Vector3(0.39f, 0.928f, 0.14f), matWireRed, matBrass);
            CreateCurvedJumperWire("Wire_Meters", tableRoot.transform,
                new Vector3(-0.07f, 0.923f, -0.17f), new Vector3(0.0f, 0.955f, -0.19f),
                new Vector3(0.13f, 0.955f, -0.19f), new Vector3(0.20f, 0.923f, -0.17f), matWireBlack, matBrass);
            CreateCurvedJumperWire("Wire_LeftBranch", tableRoot.transform,
                new Vector3(-0.30f, 0.923f, 0.07f), new Vector3(-0.32f, 0.955f, 0.01f),
                new Vector3(-0.32f, 0.955f, -0.06f), new Vector3(-0.24f, 0.923f, -0.12f), matWireBlack, matBrass);
            CreateCurvedJumperWire("Wire_RightBranch", tableRoot.transform,
                new Vector3(0.44f, 0.923f, 0.07f), new Vector3(0.46f, 0.955f, 0.01f),
                new Vector3(0.46f, 0.955f, -0.06f), new Vector3(0.37f, 0.923f, -0.12f), matWireBlack, matBrass);

            // 3 Pin
            BatteryItem bat1V5 = CreateBattery("Battery_1V5", tableRoot.transform, new Vector3(-0.76f, 0.96f, 0.20f), 1.5f, "1,5 V", matBat1V5, matDarkPlastic, matBrass, matMetal);
            CreateBattery("Battery_3V", tableRoot.transform, new Vector3(-0.76f, 0.96f, 0.0f), 3.0f, "3 V", matBat3V, matDarkPlastic, matBrass, matMetal);
            CreateBattery("Battery_6V", tableRoot.transform, new Vector3(-0.76f, 0.96f, -0.20f), 6.0f, "6 V", matBat6V, matDarkPlastic, matBrass, matMetal);

            // Công tắc cầu dao K
            GameObject switchGo = new GameObject("Switch_K");
            switchGo.transform.SetParent(tableRoot.transform, false);
            switchGo.transform.position = switchSlot.position;
            Mesh switchBaseMesh = ProceduralMeshFactory.CreateBeveledBox("Mesh_SwitchBase", new Vector3(0.15f, 0.024f, 0.11f), 0.005f);
            GameObject switchBase = CreateCustomMesh("SwitchBase", switchBaseMesh, switchGo.transform,
                new Vector3(0f, 0.012f, 0f), matWood, staticFlag: false, addBoxCollider: true);
            CreateNoCol("SwitchPlate", PrimitiveType.Cube, switchGo.transform, new Vector3(0f, 0.025f, 0f), new Vector3(0.13f, 0.004f, 0.09f), matDarkPlastic);
            CreateTerminalPost("SwitchPostL", switchGo.transform, new Vector3(-0.052f, 0.032f, 0f), matWireRed, matBrass);
            CreateTerminalPost("SwitchPostR", switchGo.transform, new Vector3(0.052f, 0.032f, 0f), matWireBlack, matBrass);
            CreateNoCol("SwitchJawFront", PrimitiveType.Cube, switchGo.transform, new Vector3(0f, 0.042f, 0.032f), new Vector3(0.022f, 0.032f, 0.012f), matBrass);
            CreateNoCol("SwitchHinge", PrimitiveType.Cube, switchGo.transform, new Vector3(0f, 0.036f, -0.032f), new Vector3(0.022f, 0.020f, 0.016f), matBrass);

            GameObject leverPivot = new GameObject("LeverPivot");
            leverPivot.transform.SetParent(switchGo.transform, false);
            leverPivot.transform.localPosition = new Vector3(0f, 0.038f, -0.032f);
            GameObject leverBlade = CreateNoCol("LeverBlade", PrimitiveType.Cube, leverPivot.transform,
                new Vector3(0f, 0.036f, 0.018f), new Vector3(0.010f, 0.075f, 0.014f), matBrass);
            CreateNoCol("LeverHandle", PrimitiveType.Cylinder, leverPivot.transform,
                new Vector3(0f, 0.082f, 0.022f), new Vector3(0.022f, 0.022f, 0.022f), matWireRed);
            InteractableObject switchInteract = switchGo.AddComponent<InteractableObject>();
            switchInteract.Configure(LabDeviceKind.Switch, "[E] Đóng / Mở công tắc K", false,
                switchBase.GetComponent<Renderer>(), leverBlade.GetComponent<Renderer>());

            // Bóng đèn 12 Ω (kính trong suốt nhẹ + dây tóc bên trong + PointLight không shadow)
            GameObject lampGo = new GameObject("Lamp_12Ohm");
            lampGo.transform.SetParent(tableRoot.transform, false);
            lampGo.transform.position = lampSlot.position;
            CreatePrimitive("LampBaseCeramic", PrimitiveType.Cylinder, lampGo.transform,
                new Vector3(0f, 0.014f, 0f), new Vector3(0.11f, 0.014f, 0.11f), matCeramic);
            CreateNoCol("LampCollarBrass", PrimitiveType.Cylinder, lampGo.transform,
                new Vector3(0f, 0.034f, 0f), new Vector3(0.062f, 0.018f, 0.062f), matBrass);
            CreateTerminalPost("LampPostL", lampGo.transform, new Vector3(-0.048f, 0.022f, 0f), matWireRed, matBrass);
            CreateTerminalPost("LampPostR", lampGo.transform, new Vector3(0.048f, 0.022f, 0f), matWireBlack, matBrass);
            Mesh bulbMesh = ProceduralMeshFactory.CreateLatheBulb("Mesh_LampBulb", 20);
            GameObject bulb = CreateCustomMesh("LampBulb", bulbMesh, lampGo.transform,
                new Vector3(0f, 0.044f, 0f), matLampGlass, staticFlag: false, addBoxCollider: true, castShadows: false);
            GameObject filament = CreateNoCol("LampFilament", PrimitiveType.Cylinder, lampGo.transform,
                new Vector3(0f, 0.088f, 0f), new Vector3(0.016f, 0.018f, 0.016f), matBrass, castShadows: false);

            GameObject lampLightGo = new GameObject("LampPointLight");
            lampLightGo.transform.SetParent(lampGo.transform, false);
            lampLightGo.transform.localPosition = new Vector3(0f, 0.15f, 0f);
            Light lampLight = lampLightGo.AddComponent<Light>();
            lampLight.type = LightType.Point;
            lampLight.lightmapBakeType = LightmapBakeType.Realtime;
            lampLight.shadows = LightShadows.None;
            lampLight.range = 2.6f;
            lampLight.intensity = 0f;
            lampLight.color = new Color(1.0f, 0.88f, 0.45f);
            lampLight.enabled = false;

            InteractableObject lampInteract = lampGo.AddComponent<InteractableObject>();
            lampInteract.Configure(LabDeviceKind.Lamp, "Giữ chuột trái để cầm/đặt bóng đèn", true,
                bulb.GetComponent<Renderer>());

            // Ampe kế & Vôn kế có mặt đồng hồ procedural + kính phủ ngoài
            MeterNeedle3D ammeter = CreateMeter3D("Ammeter_05A", tableRoot.transform, ammeterSlot.position,
                LabDeviceKind.Ammeter, "AMPE KE (0 - 0,5 A)", 0.50f, "A", "0.00",
                matAmmeterCase, matAmmeterDial, matGlassCover, matLcdBg, matNeedle, matDarkPlastic, matWireRed, matWireBlack, matBrass);
            MeterNeedle3D voltmeter = CreateMeter3D("Voltmeter_6V", tableRoot.transform, voltmeterSlot.position,
                LabDeviceKind.Voltmeter, "VON KE (0 - 6,0 V)", 6.0f, "V", "0.0",
                matVoltmeterCase, matVoltmeterDial, matGlassCover, matLcdBg, matNeedle, matDarkPlastic, matWireRed, matWireBlack, matBrass);

            labBench.Configure(
                leverPivot.transform,
                filament.GetComponent<Renderer>(),
                lampLight,
                ammeter,
                voltmeter,
                batterySlot,
                ammeterSlot,
                voltmeterSlot,
                lampSlot);

            labBench.SelectBattery(bat1V5, bat1V5.transform.position, bat1V5.transform.rotation);
        }

        private static BatteryItem CreateBattery(
            string name,
            Transform parent,
            Vector3 localPos,
            float volts,
            string labelText,
            Material matBody,
            Material matRim,
            Material matBrass,
            Material matMetal)
        {
            GameObject root = new GameObject(name);
            root.transform.SetParent(parent, false);
            root.transform.localPosition = localPos;

            GameObject body = CreatePrimitive("Body", PrimitiveType.Cylinder, root.transform,
                Vector3.zero, new Vector3(0.064f, 0.052f, 0.064f), matBody);
            CreateNoCol("TopCap", PrimitiveType.Cylinder, root.transform,
                new Vector3(0f, 0.049f, 0f), new Vector3(0.066f, 0.006f, 0.066f), matRim, castShadows: false);
            CreateNoCol("BottomCap", PrimitiveType.Cylinder, root.transform,
                new Vector3(0f, -0.049f, 0f), new Vector3(0.066f, 0.006f, 0.066f), matMetal, castShadows: false);
            CreateNoCol("PositiveNub", PrimitiveType.Cylinder, root.transform,
                new Vector3(0f, 0.059f, 0f), new Vector3(0.022f, 0.008f, 0.022f), matBrass, castShadows: false);

            CreateWorldLabel("LabelTop", root.transform, labelText,
                new Vector3(0f, 0.069f, 0f), Quaternion.Euler(90f, 0f, 0f), 0.16f, 0.06f, 0.03f, Color.white);

            BatteryItem item = root.AddComponent<BatteryItem>();
            item.Configure(volts);
            InteractableObject interact = root.AddComponent<InteractableObject>();
            interact.Configure(LabDeviceKind.Battery, $"[E] Chọn pin {labelText} • Giữ chuột trái để cầm", true,
                body.GetComponent<Renderer>());
            return item;
        }

        private static MeterNeedle3D CreateMeter3D(
            string name,
            Transform parent,
            Vector3 worldPos,
            LabDeviceKind kind,
            string title,
            float maxScale,
            string unit,
            string numFormat,
            Material matCase,
            Material matDial,
            Material matGlassCover,
            Material matLcdBg,
            Material matNeedle,
            Material matDarkPlastic,
            Material matRed,
            Material matBlack,
            Material matBrass)
        {
            GameObject root = new GameObject(name);
            root.transform.SetParent(parent, false);
            root.transform.position = worldPos;

            CreateNoCol("Foot1", PrimitiveType.Cylinder, root.transform, new Vector3(-0.085f, 0.005f, -0.055f), new Vector3(0.022f, 0.005f, 0.022f), matDarkPlastic, castShadows: false);
            CreateNoCol("Foot2", PrimitiveType.Cylinder, root.transform, new Vector3(0.085f, 0.005f, -0.055f), new Vector3(0.022f, 0.005f, 0.022f), matDarkPlastic, castShadows: false);
            CreateNoCol("Foot3", PrimitiveType.Cylinder, root.transform, new Vector3(-0.085f, 0.005f, 0.055f), new Vector3(0.022f, 0.005f, 0.022f), matDarkPlastic, castShadows: false);
            CreateNoCol("Foot4", PrimitiveType.Cylinder, root.transform, new Vector3(0.085f, 0.005f, 0.055f), new Vector3(0.022f, 0.005f, 0.022f), matDarkPlastic, castShadows: false);

            Mesh meterBodyMesh = ProceduralMeshFactory.CreateBeveledBox("Mesh_MeterBody", new Vector3(0.21f, 0.13f, 0.14f), 0.012f);
            GameObject body = CreateCustomMesh("Body", meterBodyMesh, root.transform,
                new Vector3(0f, 0.072f, 0f), matCase, staticFlag: false, addBoxCollider: true);

            // Quai xách kim loại gập trên nóc đồng hồ
            CreateNoCol("HandleBracketL", PrimitiveType.Cube, root.transform, new Vector3(-0.08f, 0.142f, 0f), new Vector3(0.012f, 0.014f, 0.016f), matBrass, castShadows: false);
            CreateNoCol("HandleBracketR", PrimitiveType.Cube, root.transform, new Vector3(0.08f, 0.142f, 0f), new Vector3(0.012f, 0.014f, 0.016f), matBrass, castShadows: false);
            CreateNoCol("HandleBar", PrimitiveType.Cylinder, root.transform, new Vector3(0f, 0.150f, 0f), new Vector3(0.008f, 0.085f, 0.008f), matDarkPlastic, castShadows: false)
                .transform.localRotation = Quaternion.Euler(0f, 0f, 90f);

            CreateTerminalPost("TerminalPos", root.transform, new Vector3(-0.065f, 0.022f, -0.078f), matRed, matBrass, true);
            CreateTerminalPost("TerminalNeg", root.transform, new Vector3(0.065f, 0.022f, -0.078f), matBlack, matBrass, true);

            GameObject faceGroup = new GameObject("FrontFace");
            faceGroup.transform.SetParent(root.transform, false);
            faceGroup.transform.localPosition = new Vector3(0f, 0.082f, -0.072f);
            faceGroup.transform.localRotation = Quaternion.Euler(-16f, 0f, 0f);

            CreateNoCol("Bezel", PrimitiveType.Cube, faceGroup.transform, Vector3.zero, new Vector3(0.186f, 0.106f, 0.006f), matDarkPlastic, castShadows: false);
            // Mặt đồng hồ dùng Quad để map đúng texture procedural (0..1 UV)
            GameObject dialQuad = CreateNoCol("Dial", PrimitiveType.Quad, faceGroup.transform,
                new Vector3(0f, 0.012f, -0.0045f), new Vector3(0.168f, 0.068f, 1f), matDial, castShadows: false);
            dialQuad.transform.localRotation = Quaternion.identity;

            // Kim đỏ + trục tròn
            GameObject needlePivot = new GameObject("NeedlePivot");
            needlePivot.transform.SetParent(faceGroup.transform, false);
            needlePivot.transform.localPosition = new Vector3(0f, -0.012f, -0.0065f);
            CreateNoCol("NeedleHub", PrimitiveType.Cylinder, needlePivot.transform,
                Vector3.zero, new Vector3(0.014f, 0.003f, 0.014f), matDarkPlastic, castShadows: false)
                .transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            CreateNoCol("Needle", PrimitiveType.Cube, needlePivot.transform,
                new Vector3(0f, 0.024f, 0f), new Vector3(0.0038f, 0.048f, 0.002f), matNeedle, castShadows: false);

            // Mặt kính phủ ngoài (Quad trong suốt nhẹ)
            CreateNoCol("GlassCover", PrimitiveType.Quad, faceGroup.transform,
                new Vector3(0f, 0.012f, -0.009f), new Vector3(0.170f, 0.070f, 1f), matGlassCover, castShadows: false);

            // Màn hình LCD nhỏ bên dưới
            CreateNoCol("LcdFrame", PrimitiveType.Cube, faceGroup.transform,
                new Vector3(0f, -0.036f, -0.003f), new Vector3(0.12f, 0.024f, 0.004f), matLcdBg, castShadows: false);

            TMP_Text digitalReadout = CreateWorldLabel("DigitalReadout", faceGroup.transform, $"0 {unit}",
                new Vector3(0f, -0.036f, -0.0065f), Quaternion.identity, 0.17f, 0.11f, 0.022f, new Color(0.45f, 0.98f, 0.65f));

            MeterNeedle3D meter = root.AddComponent<MeterNeedle3D>();
            meter.Configure(needlePivot.transform, digitalReadout, maxScale, unit, numFormat);

            InteractableObject interact = root.AddComponent<InteractableObject>();
            interact.Configure(kind, $"Giữ chuột trái để cầm {title}", true, body.GetComponent<Renderer>());
            return meter;
        }

        private static void CreateTerminalPost(string name, Transform parent, Vector3 localPos, Material capMat, Material metalMat, bool horizontal = false)
        {
            GameObject post = new GameObject(name);
            post.transform.SetParent(parent, false);
            post.transform.localPosition = localPos;
            if (horizontal)
            {
                post.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            }

            CreateNoCol("Collar", PrimitiveType.Cylinder, post.transform, Vector3.zero, new Vector3(0.016f, 0.008f, 0.016f), capMat, castShadows: false);
            CreateNoCol("Pin", PrimitiveType.Cylinder, post.transform, new Vector3(0f, 0.009f, 0f), new Vector3(0.008f, 0.006f, 0.008f), metalMat, castShadows: false);
        }

        private static void CreateCurvedJumperWire(
            string name,
            Transform parent,
            Vector3 p0,
            Vector3 p1,
            Vector3 p2,
            Vector3 p3,
            Material wireMat,
            Material plugMat)
        {
            Mesh wireMesh = ProceduralMeshFactory.CreateCurvedWire($"Mesh_{name}", p0, p1, p2, p3);
            CreateCustomMesh(name, wireMesh, parent, Vector3.zero, wireMat, staticFlag: true, addBoxCollider: false, castShadows: false);
            CreateNoCol($"{name}_PlugA", PrimitiveType.Cylinder, parent, p0, new Vector3(0.013f, 0.010f, 0.013f), plugMat, staticFlag: true, castShadows: false);
            CreateNoCol($"{name}_PlugB", PrimitiveType.Cylinder, parent, p3, new Vector3(0.013f, 0.010f, 0.013f), plugMat, staticFlag: true, castShadows: false);
        }

        private static GameObject CreateCustomMesh(
            string name,
            Mesh mesh,
            Transform parent,
            Vector3 localPos,
            Material mat,
            bool staticFlag,
            bool addBoxCollider,
            bool castShadows = true)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            MeshFilter mf = go.AddComponent<MeshFilter>();
            mf.sharedMesh = mesh;
            MeshRenderer mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            if (!castShadows)
            {
                mr.shadowCastingMode = ShadowCastingMode.Off;
            }
            if (addBoxCollider)
            {
                go.AddComponent<BoxCollider>();
            }
            if (staticFlag)
            {
                GameObjectUtility.SetStaticEditorFlags(go, RoomStaticFlags);
            }
            return go;
        }

        private static Transform CreateSlotMarker(string name, Transform parent, Vector3 localPos, Vector3 scale, Material mat)
        {
            GameObject go = CreateNoCol(name, PrimitiveType.Cube, parent, localPos, scale, mat, staticFlag: true, castShadows: false);
            return go.transform;
        }

        private static GameObject CreateStaticPrimitive(string name, PrimitiveType type, Transform parent, Vector3 localPos, Vector3 scale, Material mat, bool castShadows = true)
        {
            GameObject go = CreatePrimitive(name, type, parent, localPos, scale, mat);
            GameObjectUtility.SetStaticEditorFlags(go, RoomStaticFlags);
            if (!castShadows)
            {
                go.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            }
            return go;
        }

        private static GameObject CreatePrimitive(string name, PrimitiveType type, Transform parent, Vector3 localPos, Vector3 scale, Material mat)
        {
            GameObject go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = scale;
            go.GetComponent<Renderer>().sharedMaterial = mat;
            return go;
        }

        private static GameObject CreateNoCol(string name, PrimitiveType type, Transform parent, Vector3 localPos, Vector3 scale, Material mat, bool staticFlag = false, bool castShadows = true)
        {
            GameObject go = CreatePrimitive(name, type, parent, localPos, scale, mat);
            Collider col = go.GetComponent<Collider>();
            if (col != null)
            {
                UnityEngine.Object.DestroyImmediate(col);
            }
            if (staticFlag)
            {
                GameObjectUtility.SetStaticEditorFlags(go, RoomStaticFlags);
            }
            if (!castShadows)
            {
                go.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            }
            return go;
        }

        private static TMP_Text CreateWorldLabel(
            string name,
            Transform parent,
            string text,
            Vector3 localPos,
            Quaternion localRot,
            float fontSize,
            float width,
            float height,
            Color color)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = localRot;

            TextMeshPro tmp = go.AddComponent<TextMeshPro>();
            tmp.text = text;
            tmp.fontSize = fontSize;
            tmp.enableAutoSizing = false;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = color;
            tmp.rectTransform.sizeDelta = new Vector2(width, height);
            if (TMP_Settings.instance != null && TMP_Settings.defaultFontAsset != null)
            {
                tmp.font = TMP_Settings.defaultFontAsset;
            }
            return tmp;
        }

        private static CrosshairHUD BuildHudCanvas()
        {
            GameObject canvasGo = new GameObject("HUDCanvas");
            Canvas canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            CanvasScaler scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            canvasGo.AddComponent<GraphicRaycaster>();

            GameObject dotGo = new GameObject("CrosshairDot");
            dotGo.transform.SetParent(canvasGo.transform, false);
            Image dotImg = dotGo.AddComponent<Image>();
            dotImg.color = new Color(1f, 1f, 1f, 0.9f);
            RectTransform dotRt = dotImg.rectTransform;
            dotRt.anchorMin = new Vector2(0.5f, 0.5f);
            dotRt.anchorMax = new Vector2(0.5f, 0.5f);
            dotRt.sizeDelta = new Vector2(8f, 8f);
            dotRt.anchoredPosition = Vector2.zero;

            GameObject promptGo = new GameObject("InteractionPrompt");
            promptGo.transform.SetParent(canvasGo.transform, false);
            TextMeshProUGUI promptTmp = promptGo.AddComponent<TextMeshProUGUI>();
            promptTmp.fontSize = 26;
            promptTmp.alignment = TextAlignmentOptions.Center;
            promptTmp.color = new Color(1f, 0.95f, 0.70f, 1f);
            if (TMP_Settings.instance != null && TMP_Settings.defaultFontAsset != null)
            {
                promptTmp.font = TMP_Settings.defaultFontAsset;
            }
            RectTransform promptRt = promptTmp.rectTransform;
            promptRt.anchorMin = new Vector2(0.2f, 0.12f);
            promptRt.anchorMax = new Vector2(0.8f, 0.20f);
            promptRt.offsetMin = Vector2.zero;
            promptRt.offsetMax = Vector2.zero;

            GameObject guidePanel = new GameObject("BlackboardGuideOverlay");
            guidePanel.transform.SetParent(canvasGo.transform, false);
            Image guideBg = guidePanel.AddComponent<Image>();
            guideBg.color = new Color(0.08f, 0.12f, 0.16f, 0.92f);
            RectTransform guideRt = guideBg.rectTransform;
            guideRt.anchorMin = new Vector2(0.20f, 0.20f);
            guideRt.anchorMax = new Vector2(0.80f, 0.80f);
            guideRt.offsetMin = Vector2.zero;
            guideRt.offsetMax = Vector2.zero;

            GameObject guideTextGo = new GameObject("GuideText");
            guideTextGo.transform.SetParent(guidePanel.transform, false);
            TextMeshProUGUI guideTmp = guideTextGo.AddComponent<TextMeshProUGUI>();
            guideTmp.fontSize = 24;
            guideTmp.alignment = TextAlignmentOptions.TopLeft;
            guideTmp.color = Color.white;
            if (TMP_Settings.instance != null && TMP_Settings.defaultFontAsset != null)
            {
                guideTmp.font = TMP_Settings.defaultFontAsset;
            }
            RectTransform gtRt = guideTmp.rectTransform;
            gtRt.anchorMin = Vector2.zero;
            gtRt.anchorMax = Vector2.one;
            gtRt.offsetMin = new Vector2(32f, 32f);
            gtRt.offsetMax = new Vector2(-32f, -32f);

            // FPS Counter nhỏ ở góc trên bên trái (F3 bật/tắt, F4 đổi Quality)
            GameObject fpsPanel = new GameObject("FpsCounterPanel");
            fpsPanel.transform.SetParent(canvasGo.transform, false);
            Image fpsBg = fpsPanel.AddComponent<Image>();
            fpsBg.color = new Color(0.05f, 0.07f, 0.10f, 0.72f);
            RectTransform fpsRt = fpsBg.rectTransform;
            fpsRt.anchorMin = new Vector2(0f, 1f);
            fpsRt.anchorMax = new Vector2(0f, 1f);
            fpsRt.pivot = new Vector2(0f, 1f);
            fpsRt.anchoredPosition = new Vector2(14f, -14f);
            fpsRt.sizeDelta = new Vector2(280f, 76f);

            GameObject fpsTextGo = new GameObject("FpsText");
            fpsTextGo.transform.SetParent(fpsPanel.transform, false);
            TextMeshProUGUI fpsTmp = fpsTextGo.AddComponent<TextMeshProUGUI>();
            fpsTmp.fontSize = 18;
            fpsTmp.alignment = TextAlignmentOptions.TopLeft;
            fpsTmp.color = new Color(0.55f, 0.96f, 0.68f, 1f);
            if (TMP_Settings.instance != null && TMP_Settings.defaultFontAsset != null)
            {
                fpsTmp.font = TMP_Settings.defaultFontAsset;
            }
            RectTransform ftRt = fpsTmp.rectTransform;
            ftRt.anchorMin = Vector2.zero;
            ftRt.anchorMax = Vector2.one;
            ftRt.offsetMin = new Vector2(10f, 8f);
            ftRt.offsetMax = new Vector2(-10f, -8f);

            FpsCounterHUD fpsHud = canvasGo.AddComponent<FpsCounterHUD>();
            fpsHud.Configure(fpsPanel, fpsTmp);

            CrosshairHUD hud = canvasGo.AddComponent<CrosshairHUD>();
            hud.Configure(dotImg, promptTmp, guidePanel, guideTmp);
            return hud;
        }

        private static void BuildPlayer(LabBenchController labBench, CrosshairHUD hud, Transform tableTopTransform)
        {
            GameObject playerGo = new GameObject("Player");
            playerGo.transform.position = new Vector3(0f, 0f, -2.0f);

            CharacterController cc = playerGo.AddComponent<CharacterController>();
            cc.radius = 0.35f;
            cc.height = 1.8f;
            cc.center = new Vector3(0f, 0.9f, 0f);

            GameObject camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            camGo.transform.SetParent(playerGo.transform, false);
            camGo.transform.localPosition = new Vector3(0f, 1.6f, 0f);
            Camera cam = camGo.AddComponent<Camera>();
            cam.nearClipPlane = 0.1f;
            cam.farClipPlane = 50f;
            UniversalAdditionalCameraData uac = camGo.AddComponent<UniversalAdditionalCameraData>();
            uac.renderPostProcessing = true;
            uac.antialiasing = AntialiasingMode.None;

            FirstPersonController fpc = playerGo.AddComponent<FirstPersonController>();
            fpc.Configure(camGo.transform);

            PlayerInteractor interactor = playerGo.AddComponent<PlayerInteractor>();
            interactor.Configure(camGo.transform, labBench, hud, tableTopTransform);
        }

        private static void CreateEventSystem()
        {
            GameObject esGo = new GameObject("EventSystem");
            esGo.AddComponent<EventSystem>();

#if ENABLE_INPUT_SYSTEM
            Type inputModuleType = Type.GetType("UnityEngine.InputSystem.UI.InputSystemUIInputModule, Unity.InputSystem");
            if (inputModuleType != null)
            {
                esGo.AddComponent(inputModuleType);
                return;
            }
#endif
            esGo.AddComponent<StandaloneInputModule>();
        }
    }
}
