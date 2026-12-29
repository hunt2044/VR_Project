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
            if (!Application.isBatchMode)
            {
                bool confirmed = EditorUtility.DisplayDialog(
                    "Dựng lại LabLesson25.unity?",
                    "Thao tác này sẽ GHI ĐÈ toàn bộ LabLesson25.unity hiện tại (gồm bảng mạch nghiêng 16° và chi tiết phòng học Giai đoạn 1).\n\nBạn có chắc chắn muốn tiếp tục?",
                    "Ghi đè và dựng lại",
                    "Hủy");
                if (!confirmed)
                {
                    return;
                }
            }

            EnsureFolders();
            WebBuildConfigurator.ConfigureUrpAssetsAndQualityLevels();

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            Shader urpLit = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");

            // Sinh texture procedural bằng code
            Texture2D texFloor = ProceduralTextureFactory.CreateFloorTileTexture();
            Texture2D texWood = ProceduralTextureFactory.CreateTableWoodTexture();
            Texture2D texAmmeterDial = ProceduralTextureFactory.CreateMeterDialTexture("Tex_AmmeterDial", 0.5m, "A");
            Texture2D texVoltmeterDial = ProceduralTextureFactory.CreateMeterDialTexture("Tex_VoltmeterDial", 6m, "V");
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
            Shader dialShader = Shader.Find("Universal Render Pipeline/Unlit") ?? urpLit;
            Material matAmmeterDial = CreateLitMaterial("Mat_AmmeterDial", dialShader, Color.white, 0f, 0.25f, texAmmeterDial, Vector2.one);
            Material matVoltmeterDial = CreateLitMaterial("Mat_VoltmeterDial", dialShader, Color.white, 0f, 0.25f, texVoltmeterDial, Vector2.one);
            Material matLcdBg = CreateLitMaterial("Mat_LcdBg", urpLit, new Color(0.08f, 0.14f, 0.11f), 0f, 0.60f);
            Material matNeedle = CreateLitMaterial("Mat_Needle", urpLit, new Color(0.88f, 0.14f, 0.14f), 0.1f, 0.50f);
            Material matLampGlass = CreateTransparentMaterial("Mat_LampGlass", urpLit, new Color(0.94f, 0.94f, 0.88f, 0.48f), 0.92f);
            Material matBrass = CreateLitMaterial("Mat_Brass", urpLit, new Color(0.82f, 0.65f, 0.24f), 0.85f, 0.72f);
            Material matCeramic = CreateLitMaterial("Mat_Ceramic", urpLit, new Color(0.90f, 0.89f, 0.85f), 0f, 0.60f);
            Material matBookBlue = CreateLitMaterial("Mat_BookBlue", urpLit, new Color(0.22f, 0.36f, 0.58f), 0f, 0.30f);

            SetupLightingAndProbes();
            SetupLightPostProcessing();

            BuildRoom(matFloor, matWall, matTrim, matCeiling, matGlass, matWood, matMetal, matBlackboard, matBookBlue);

            BuildLabTableAndInstruments(
                matTableTop, matWood, matBoard, matSlot, matWireRed, matWireBlack,
                matBat1V5, matBat3V, matBat6V, matAmmeterCase, matVoltmeterCase,
                matAmmeterDial, matVoltmeterDial, matLcdBg, matNeedle, matLampGlass,
                matBrass, matCeramic, matDarkPlastic, matMetal, matBookBlue,
                out LabBenchController labBench, out Transform tableTopTransform);

            CreateEventSystem();
            CrosshairHUD hud = BuildHudCanvas();
            BuildPlayer(labBench, hud, tableTopTransform);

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
            if (!Lightmapping.TryGetLightingSettings(out var settings))
            {
                settings = new LightingSettings();
                Lightmapping.lightingSettings = settings;
            }
            settings.lightmapMaxSize = 1024;
            settings.lightmapResolution = 10f;
            settings.maxBounces = 2;
            // Preserve the scene bake backend or the Editor default for a new scene.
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
            Material matBookBlue)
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
            boardGo.AddComponent<InteractableObject>().Configure(
                LabDeviceKind.Blackboard, "[E] Mở bảng bài học", false, boardGo.GetComponent<Renderer>());
            BuildBlackboardGuide(boardGo.transform);

            // 2 tủ kệ + đồ vật trang trí nhỏ trên kệ
            BuildCabinet("Cabinet_1", roomRoot.transform, new Vector3(-3.8f, 0f, 3.45f), matWood, matBookBlue);
            BuildCabinet("Cabinet_2", roomRoot.transform, new Vector3(3.8f, 0f, 3.45f), matWood, matGlass);

            BuildChair("Chair_3", roomRoot.transform, new Vector3(0f, 0f, 1.25f), Quaternion.Euler(0f, 180f, 0f), matWood, matMetal);
        }

        internal static void BuildBlackboardGuide(Transform board)
        {
            Transform guide = new GameObject("BlackboardGuide").transform;
            guide.SetParent(board.parent, false);
            guide.localRotation = board.localRotation;
            guide.localPosition = board.localPosition + board.localRotation * (Vector3.back * (board.localScale.z * 0.5f + 0.012f));

            Color chalk = new Color(0.96f, 0.98f, 0.92f);
            Color heading = new Color(1f, 0.91f, 0.63f);
            AddLine("Title", "BÀI 25 · ĐO DÒNG ĐIỆN VÀ HIỆU ĐIỆN THẾ", 0.51f, 1.21f, chalk, true);
            AddLine("Setup", "Chọn pin bằng E hoặc kéo vào khe. Mở K khi lắp, tháo dụng cụ.", 0.31f, 0.99f, chalk);
            AddLine("CurrentHeading", "1. ĐO CƯỜNG ĐỘ DÒNG ĐIỆN", 0.14f, 1.06f, heading, true);
            AddLine("CurrentStep", "Đặt ampe kế vào A (1) hoặc A (2), gắn dây nối vào ô còn lại.", 0.01f, 1.03f, chalk);
            AddLine("VoltageHeading", "2. ĐO HIỆU ĐIỆN THẾ CỦA ĐÈN", -0.15f, 1.06f, heading, true);
            AddLine("VoltageStep", "Gắn hai dây nối vào hai ô A, đặt vôn kế song song ở ô V.", -0.28f, 1.01f, chalk);
            AddLine("Measurement", "Đóng K để đọc số. Nhấn E khi ngắm vào công tắc K.", -0.43f, 1.02f, chalk, true);
            AddLine("Controls", "WASD di chuyển · Giữ/thả chuột trái để lắp · Esc nhả chuột", -0.56f, 0.89f, chalk);

            void AddLine(string name, string text, float y, float size, Color color, bool bold = false)
            {
                TMP_Text label = CreateWorldLabel(name, guide, text, new Vector3(0f, y, 0f), Quaternion.identity,
                    size, 3.18f, 0.17f, color);
                label.textWrappingMode = TextWrappingModes.NoWrap;
                label.raycastTarget = false;
                if (bold) label.fontStyle = FontStyles.Bold;
            }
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

            GameObject tableTop = CreateStaticPrimitive("TableTop", PrimitiveType.Cube, tableRoot.transform,
                new Vector3(0f, 0.87f, 0f), new Vector3(2f, 0.06f, 0.9f), matTableTop);
            tableTopTransform = tableTop.transform;
            CreateStaticPrimitive("TableTrimFront", PrimitiveType.Cube, tableRoot.transform,
                new Vector3(0f, 0.87f, -0.455f), new Vector3(2.02f, 0.05f, 0.015f), matDarkPlastic, castShadows: false);
            CreateStaticPrimitive("TableTrimBack", PrimitiveType.Cube, tableRoot.transform,
                new Vector3(0f, 0.87f, 0.455f), new Vector3(2.02f, 0.05f, 0.015f), matDarkPlastic, castShadows: false);

            CreateStaticPrimitive("Leg1", PrimitiveType.Cube, tableRoot.transform, new Vector3(-0.90f, 0.42f, -0.36f), new Vector3(0.08f, 0.84f, 0.08f), matWood);
            CreateStaticPrimitive("Leg2", PrimitiveType.Cube, tableRoot.transform, new Vector3(0.90f, 0.42f, -0.36f), new Vector3(0.08f, 0.84f, 0.08f), matWood);
            CreateStaticPrimitive("Leg3", PrimitiveType.Cube, tableRoot.transform, new Vector3(-0.90f, 0.42f, 0.36f), new Vector3(0.08f, 0.84f, 0.08f), matWood);
            CreateStaticPrimitive("Leg4", PrimitiveType.Cube, tableRoot.transform, new Vector3(0.90f, 0.42f, 0.36f), new Vector3(0.08f, 0.84f, 0.08f), matWood);

            CreateStaticPrimitive("LabNotebook", PrimitiveType.Cube, tableRoot.transform,
                new Vector3(0.84f, 0.912f, 0.22f), new Vector3(0.20f, 0.024f, 0.28f), matBookBlue, castShadows: false);

            CreateStaticPrimitive("CircuitBoardBase", PrimitiveType.Cube, tableRoot.transform,
                new Vector3(0.08f, 0.908f, -0.04f), new Vector3(1.18f, 0.016f, 0.60f), matBoard, castShadows: false);
            CreateNoCol("BoardStandoff1", PrimitiveType.Cylinder, tableRoot.transform, new Vector3(-0.48f, 0.914f, 0.23f), new Vector3(0.02f, 0.012f, 0.02f), matBrass, staticFlag: true, castShadows: false);
            CreateNoCol("BoardStandoff2", PrimitiveType.Cylinder, tableRoot.transform, new Vector3(0.64f, 0.914f, 0.23f), new Vector3(0.02f, 0.012f, 0.02f), matBrass, staticFlag: true, castShadows: false);
            CreateNoCol("BoardStandoff3", PrimitiveType.Cylinder, tableRoot.transform, new Vector3(-0.48f, 0.914f, -0.31f), new Vector3(0.02f, 0.012f, 0.02f), matBrass, staticFlag: true, castShadows: false);
            CreateNoCol("BoardStandoff4", PrimitiveType.Cylinder, tableRoot.transform, new Vector3(0.64f, 0.914f, -0.31f), new Vector3(0.02f, 0.012f, 0.02f), matBrass, staticFlag: true, castShadows: false);

            // 3 Pin
            CreateBattery("Battery_1V5", tableRoot.transform, new Vector3(-0.76f, 0.955f, 0.16f), 1.5f, "1,5 V", matBat1V5, matDarkPlastic, matBrass, matMetal);
            CreateBattery("Battery_3V", tableRoot.transform, new Vector3(-0.76f, 0.955f, 0f), 3.0f, "3 V", matBat3V, matDarkPlastic, matBrass, matMetal);
            CreateBattery("Battery_6V", tableRoot.transform, new Vector3(-0.76f, 0.955f, -0.16f), 6.0f, "6 V", matBat6V, matDarkPlastic, matBrass, matMetal);

            // Công tắc cầu dao K
            GameObject switchGo = new GameObject("Switch_K");
            switchGo.transform.SetParent(tableRoot.transform, false);
            Mesh switchBaseMesh = ProceduralMeshFactory.CreateBeveledBox("Mesh_SwitchBase", new Vector3(0.15f, 0.024f, 0.11f), 0.005f);
            GameObject switchBase = CreateCustomMesh("SwitchBase", switchBaseMesh, switchGo.transform,
                new Vector3(0f, 0.012f, 0f), matWood, staticFlag: false, addBoxCollider: true);
            CreateNoCol("SwitchPlate", PrimitiveType.Cube, switchGo.transform, new Vector3(0f, 0.025f, 0f), new Vector3(0.13f, 0.004f, 0.09f), matDarkPlastic);
            CreateTerminalPost("SwitchPostL", switchGo.transform, new Vector3(-0.052f, 0.032f, 0f), matWireRed, matBrass);
            CreateTerminalPost("SwitchPostR", switchGo.transform, new Vector3(0.052f, 0.032f, 0f), matWireBlack, matBrass);
            Transform leverPivot = BuildSwitchLever(switchGo.transform, matBrass, matWireRed);
            InteractableObject switchInteract = switchGo.AddComponent<InteractableObject>();
            switchInteract.Configure(LabDeviceKind.Switch, "[E] Đóng / Mở công tắc K", false,
                switchBase.GetComponent<Renderer>(), leverPivot.Find("LeverBlade").GetComponent<Renderer>());

            // Bóng đèn 12 Ω (kính trong suốt nhẹ + dây tóc bên trong + PointLight không shadow)
            GameObject lampGo = new GameObject("Lamp_12Ohm");
            lampGo.transform.SetParent(tableRoot.transform, false);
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

            MeterNeedle3D ammeter = CreateMeter3D("Ammeter_05A", tableRoot.transform, Vector3.zero,
                LabDeviceKind.Ammeter, "ampe kế (0–0,5 A)", 0.50f, "A", "0.00",
                matAmmeterCase, matAmmeterDial, matLcdBg, matNeedle, matDarkPlastic, matWireRed, matWireBlack, matBrass);
            MeterNeedle3D voltmeter = CreateMeter3D("Voltmeter_6V", tableRoot.transform, Vector3.zero,
                LabDeviceKind.Voltmeter, "vôn kế (0–6,0 V)", 6.0f, "V", "0.0",
                matVoltmeterCase, matVoltmeterDial, matLcdBg, matNeedle, matDarkPlastic, matWireRed, matWireBlack, matBrass);

            BuildCircuitLayout(labBench, switchGo.transform, leverPivot, lampGo.transform,
                filament.GetComponent<Renderer>(), lampLight, ammeter, voltmeter,
                matSlot, matWireRed, matWireBlack, matBrass, matDarkPlastic);
        }

        internal static Transform BuildSwitchLever(Transform body, Material brass, Material red)
        {
            const float pivotY = 0.062f;
            const float thickness = 0.008f;
            const float postTop = 0.040f;
            float hingeX = body.Find("SwitchPostL").localPosition.x;
            float jawX = body.Find("SwitchPostR").localPosition.x;
            float length = jawX - hingeX + 0.008f;
            float jawTop = pivotY - thickness * 0.5f;

            // Both brass uprights sit on the terminal collars. At zero rotation the
            // underside of the blade rests on the right contact without a gap.
            CreateNoCol("SwitchJawFront", PrimitiveType.Cube, body,
                new Vector3(jawX, (postTop + jawTop) * 0.5f, 0),
                new Vector3(0.020f, jawTop - postTop, 0.024f), brass);
            CreateNoCol("SwitchHinge", PrimitiveType.Cube, body,
                new Vector3(hingeX, (postTop + pivotY) * 0.5f, 0),
                new Vector3(0.016f, pivotY - postTop, 0.020f), brass);

            var pivot = new GameObject("LeverPivot").transform;
            pivot.SetParent(body, false);
            pivot.localPosition = new Vector3(hingeX, pivotY, 0);
            pivot.localRotation = LabBenchController.SwitchOpenRotation;
            CreateNoCol("HingePin", PrimitiveType.Cylinder, body, pivot.localPosition,
                new Vector3(0.016f, 0.014f, 0.016f), brass).transform.localRotation = Quaternion.Euler(90, 0, 0);
            CreateNoCol("LeverBlade", PrimitiveType.Cube, pivot,
                Vector3.right * (length * 0.5f), new Vector3(length, thickness, 0.016f), brass);
            float gripX = length * 0.75f;
            CreateNoCol("GripStem", PrimitiveType.Cylinder, pivot,
                new Vector3(gripX, 0.011f, 0), new Vector3(0.010f, 0.010f, 0.010f), brass);
            CreateNoCol("LeverHandle", PrimitiveType.Cylinder, pivot, new Vector3(gripX, 0.022f, 0),
                new Vector3(0.025f, 0.023f, 0.025f), red).transform.localRotation = Quaternion.Euler(90, 0, 0);

            var hit = pivot.gameObject.AddComponent<BoxCollider>();
            hit.center = new Vector3(length * 0.5f, 0.013f, 0);
            hit.size = new Vector3(length + 0.016f, 0.052f, 0.054f);
            return pivot;
        }

        internal static void InclineBoard(Transform board, Transform switchBody, Transform lamp)
        {
            Transform table = board.parent;
            Transform plate = table.Find("CircuitBoardBase");
            plate.SetParent(board, false);
            switchBody.SetParent(board, false);
            lamp.SetParent(board, false);

            // Raise the far edge around the front underside, keeping the tabletop level.
            Vector3 front = plate.localPosition - new Vector3(0, plate.localScale.y, plate.localScale.z) * 0.5f;
            Quaternion tilt = Quaternion.AngleAxis(-16f, Vector3.right);
            board.SetLocalPositionAndRotation(front - tilt * front, tilt);

            for (int i = 1; i <= 4; i++)
            {
                Transform foot = table.Find("BoardStandoff" + i);
                Vector3 top = board.localPosition + tilt * (foot.localPosition + Vector3.up * foot.localScale.y);
                float height = top.y - front.y;
                foot.localPosition = top - Vector3.up * (height * 0.5f);
                foot.localScale = new Vector3(foot.localScale.x, height * 0.5f, foot.localScale.z);
            }
        }

        internal static void BuildCircuitLayout(
            LabBenchController bench, Transform switchBody, Transform lever, Transform lamp,
            Renderer filament, Light lampLight, MeterNeedle3D ammeter, MeterNeedle3D voltmeter,
            Material slotMaterial, Material red, Material black, Material brass, Material plastic)
        {
            const float deviceHeight = 0.92f;
            const float rearRow = 0.172f;
            const float seriesRow = -0.052f;
            const float voltmeterRow = -0.271f;
            const float leftRail = -0.455f;
            const float rightRail = 0.615f;
            const float leftCurrent = -0.265f;
            const float rightCurrent = 0.425f;
            const float lampX = 0.08f;
            const float batteryX = 0.385f;
            const float meterTerminalOffset = 0.065f;
            const float meterTerminalDepth = 0.078f;
            const float leftTap = -0.025f;
            const float rightTap = 0.185f;

            Transform table = bench.transform;
            Transform board = new GameObject("CircuitLayout").transform;
            board.SetParent(table, false);

            switchBody.localPosition = new Vector3(leftCurrent, deviceHeight, rearRow);
            lamp.localPosition = new Vector3(lampX, deviceHeight, seriesRow);
            ammeter.transform.localPosition = new Vector3(-0.77f, 0.90f, 0.335f);
            voltmeter.transform.localPosition = new Vector3(0.84f, 0.90f, -0.025f);

            Transform battery = CreateCircuitSlot(board, "Slot_Battery", batteryX, 0.97f, rearRow);
            battery.localRotation = Quaternion.Euler(0f, 0f, 90f);
            CreateNoCol("BatteryCradle", PrimitiveType.Cube, board, new Vector3(batteryX, 0.927f, rearRow),
                new Vector3(0.14f, 0.02f, 0.074f), plastic, castShadows: false);
            CreateNoCol("BatteryPositive", PrimitiveType.Cube, board, new Vector3(batteryX - 0.072f, 0.952f, rearRow),
                new Vector3(0.012f, 0.055f, 0.052f), brass, castShadows: false);
            CreateNoCol("BatteryNegative", PrimitiveType.Cube, board, new Vector3(batteryX + 0.066f, 0.952f, rearRow),
                new Vector3(0.012f, 0.055f, 0.052f), brass, castShadows: false);

            Transform first = CreateMeterSlot("Slot_Ammeter_1", leftCurrent, seriesRow, "A (1)");
            Transform second = CreateMeterSlot("Slot_Ammeter_2", rightCurrent, seriesRow, "A (2)");
            Transform voltage = CreateMeterSlot("Slot_Voltmeter", lampX, voltmeterRow, "V • ĐÈN");

            Vector3 Point(float x, float z, float y = 0.937f) => new Vector3(x, y, z);
            CreateCircuitPath("SourcePositive", board, red,
                Point(batteryX - 0.072f, rearRow, 0.95f), Point(leftCurrent + 0.052f, rearRow, 0.95f));
            CreateCircuitPath("LeftSeriesRun", board, black,
                Point(leftCurrent - 0.052f, rearRow, 0.95f), Point(leftRail, rearRow),
                Point(leftRail, seriesRow), Point(leftCurrent - meterTerminalOffset, seriesRow));
            CreateCircuitPath("FromPosition1ToLamp", board, black,
                Point(leftCurrent + meterTerminalOffset, seriesRow), Point(lampX - 0.048f, seriesRow, 0.946f));
            CreateCircuitPath("FromLampToPosition2", board, black,
                Point(lampX + 0.048f, seriesRow, 0.946f), Point(rightCurrent - meterTerminalOffset, seriesRow));
            CreateCircuitPath("RightSeriesRun", board, black,
                Point(rightCurrent + meterTerminalOffset, seriesRow), Point(rightRail, seriesRow),
                Point(rightRail, rearRow), Point(batteryX + 0.066f, rearRow, 0.95f));

            CreateTerminalPost("LampTap1", board, Point(leftTap, seriesRow), red, brass);
            CreateTerminalPost("LampTap2", board, Point(rightTap, seriesRow), red, brass);
            CreateCircuitPath("LampVoltagePositive", board, red,
                Point(leftTap, seriesRow), Point(leftTap, voltmeterRow), Point(lampX - meterTerminalOffset, voltmeterRow));
            CreateCircuitPath("LampVoltageNegative", board, red,
                Point(rightTap, seriesRow), Point(rightTap, voltmeterRow), Point(lampX + meterTerminalOffset, voltmeterRow));

            Label("SwitchLabel", "K", leftCurrent, 0.098f);
            Label("BatteryLabel", "+    PIN    −", batteryX, 0.11f);
            Label("LampLabel", "Đ", lampX, -0.132f);
            Label("LampTap1Label", "(1)", leftTap - 0.03f, -0.096f);
            Label("LampTap2Label", "(2)", rightTap + 0.034f, -0.096f);

            BuildJumper("JumperWire_1", new Vector3(-0.77f, 0.90f, -0.205f));
            BuildJumper("JumperWire_2", new Vector3(-0.77f, 0.90f, -0.303f));

            InclineBoard(board, switchBody, lamp);
            bench.Configure(lever, filament, lampLight, ammeter, voltmeter, battery, first, second, voltage);

            Transform CreateMeterSlot(string name, float x, float terminalRow, string label)
            {
                Transform slot = CreateCircuitSlot(board, name, x, deviceHeight, terminalRow + meterTerminalDepth);
                CreateNoCol(name + "_Plate", PrimitiveType.Cube, board, new Vector3(x, 0.92f, terminalRow + 0.052f),
                    new Vector3(0.23f, 0.006f, 0.16f), slotMaterial, castShadows: false);
                CreateTerminalPost(name + "_Positive", board, Point(x - meterTerminalOffset, terminalRow, 0.928f), red, brass);
                CreateTerminalPost(name + "_Negative", board, Point(x + meterTerminalOffset, terminalRow, 0.928f), black, brass);
                Label(name + "_Label", label, x, terminalRow - 0.036f);
                return slot;
            }

            void Label(string name, string label, float x, float z)
            {
                CreateWorldLabel(name, board, label, Point(x, z, 0.926f), Quaternion.Euler(90f, 0f, 0f),
                    0.32f, 0.24f, 0.04f, new Color(1f, 0.94f, 0.70f));
            }

            void BuildJumper(string name, Vector3 home)
            {
                Transform jumper = new GameObject(name).transform;
                jumper.SetParent(table, false);
                jumper.localPosition = home;
                const float end = -meterTerminalDepth;
                Renderer wire = CreateCircuitPath("Wire", jumper, red,
                    new Vector3(-meterTerminalOffset, 0.023f, end),
                    new Vector3(-0.053f, 0.039f, -0.057f),
                    new Vector3(-0.025f, 0.05f, -0.044f),
                    new Vector3(0.025f, 0.05f, -0.044f),
                    new Vector3(0.053f, 0.039f, -0.057f),
                    new Vector3(meterTerminalOffset, 0.023f, end));
                CreateTerminalPost("PlugLeft", jumper, new Vector3(-meterTerminalOffset, 0.008f, end), black, brass);
                CreateTerminalPost("PlugRight", jumper, new Vector3(meterTerminalOffset, 0.008f, end), black, brass);
                BoxCollider hitArea = jumper.gameObject.AddComponent<BoxCollider>();
                hitArea.center = new Vector3(0f, 0.03f, -0.06f);
                hitArea.size = new Vector3(0.17f, 0.065f, 0.066f);
                jumper.gameObject.AddComponent<InteractableObject>()
                    .Configure(LabDeviceKind.JumperWire, "Giữ chuột trái để cầm dây nối", true, wire);
            }
        }

        private static Transform CreateCircuitSlot(Transform board, string name, float x, float y, float z)
        {
            Transform slot = new GameObject(name).transform;
            slot.SetParent(board, false);
            slot.localPosition = new Vector3(x, y, z);
            return slot;
        }

        private static Renderer CreateCircuitPath(string name, Transform parent, Material material, params Vector3[] points)
        {
            GameObject path = new GameObject(name);
            path.transform.SetParent(parent, false);
            LineRenderer line = path.AddComponent<LineRenderer>();
            line.sharedMaterial = material;
            line.useWorldSpace = false;
            line.widthMultiplier = 0.012f;
            line.numCornerVertices = 4;
            line.numCapVertices = 4;
            line.generateLightingData = true;
            line.shadowCastingMode = ShadowCastingMode.Off;
            line.positionCount = points.Length;
            line.SetPositions(points);
            return line;
        }

        private static void CreateBattery(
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

            MeterNeedle3D meter = root.AddComponent<MeterNeedle3D>();
            root.AddComponent<InteractableObject>();
            BuildMeterModel(meter, kind, title, maxScale, unit, numFormat,
                matCase, matDial, matLcdBg, matNeedle, matDarkPlastic, matRed, matBlack, matBrass);
            return meter;
        }

        internal static void BuildMeterModel(
            MeterNeedle3D meter,
            LabDeviceKind kind,
            string title,
            float maxScale,
            string unit,
            string numFormat,
            Material matCase,
            Material matDial,
            Material matLcdBg,
            Material matNeedle,
            Material matDarkPlastic,
            Material matRed,
            Material matBlack,
            Material matBrass)
        {
            Transform root = meter.transform;
            Mesh housing = ProceduralMeshFactory.CreateMeterHousing(out Vector3 panelCenter, out Quaternion panelRotation);
            GameObject body = CreateCustomMesh("Body", housing, root, Vector3.zero, matCase,
                staticFlag: false, addBoxCollider: true);
            var bodyRenderer = body.GetComponent<MeshRenderer>();
            bodyRenderer.sharedMaterials = new[] { matCase, matDarkPlastic };

            BoxCollider hitArea = body.GetComponent<BoxCollider>();
            hitArea.center = housing.bounds.center;
            hitArea.size = housing.bounds.size;

            CreateNoCol("RubberBase", PrimitiveType.Cube, root, new Vector3(0f, 0.006f, -0.013f),
                new Vector3(0.214f, 0.009f, 0.176f), matDarkPlastic, castShadows: false);
            CreateNoCol("SocketDeck", PrimitiveType.Cube, root, new Vector3(0f, 0.017f, -0.0125f),
                new Vector3(0.224f, 0.022f, 0.185f), matCase);
            CreateNoCol("CaseFront", PrimitiveType.Cube, root, new Vector3(0f, 0.035f, 0.027f),
                new Vector3(0.212f, 0.035f, 0.102f), matCase);
            CreateNoCol("CaseBack", PrimitiveType.Cube, root, new Vector3(0f, 0.058f, 0.052f),
                new Vector3(0.209f, 0.040f, 0.048f), matCase);

            CreateFoot("FootFL", -0.084f, -0.080f);
            CreateFoot("FootFR", 0.084f, -0.080f);
            CreateFoot("FootBL", -0.084f, 0.059f);
            CreateFoot("FootBR", 0.084f, 0.059f);
            CreateSocket("Positive", -0.065f, "+", matRed);
            CreateSocket("Negative", 0.065f, "−", matBlack);

            Transform face = new GameObject("FrontFace").transform;
            face.SetParent(root, false);
            face.SetLocalPositionAndRotation(panelCenter, panelRotation);

            CreateNoCol("SlopingCover", PrimitiveType.Cube, face, new Vector3(0f, 0f, 0.008f),
                new Vector3(0.214f, 0.143f, 0.016f), matCase);
            CreateNoCol("Faceplate", PrimitiveType.Cube, face, Vector3.zero,
                new Vector3(0.196f, 0.140f, 0.003f), matDarkPlastic, castShadows: false);
            CreateNoCol("Dial", PrimitiveType.Quad, face, new Vector3(0f, 0.020f, -0.0024f),
                new Vector3(0.176f, 0.088f, 1f), matDial, castShadows: false);

            Transform needle = new GameObject("NeedlePivot").transform;
            needle.SetParent(face, false);
            needle.localPosition = new Vector3(0f, -0.0064f, -0.005f);
            needle.localRotation = Quaternion.Euler(0f, 0f, 55f);
            CreateNoCol("NeedleHub", PrimitiveType.Cylinder, needle, Vector3.zero,
                new Vector3(0.010f, 0.0013f, 0.010f), matDarkPlastic, castShadows: false)
                .transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            CreateNoCol("Needle", PrimitiveType.Cube, needle, new Vector3(0f, 0.025f, 0f),
                new Vector3(0.0032f, 0.050f, 0.0014f), matNeedle, castShadows: false);

            CreateNoCol("ReadoutRecess", PrimitiveType.Cube, face, new Vector3(-0.030f, -0.046f, -0.002f),
                new Vector3(0.122f, 0.036f, 0.002f), matLcdBg, castShadows: false);
            TMP_Text readout = CreateWorldLabel("DigitalReadout", face, $"0 {unit}",
                new Vector3(-0.030f, -0.046f, -0.0045f), Quaternion.identity, 0.40f, 0.116f, 0.034f,
                new Color(0.73f, 1f, 0.84f));
            readout.fontStyle = FontStyles.Bold;
            readout.textWrappingMode = TextWrappingModes.NoWrap;

            string meterName = kind == LabDeviceKind.Ammeter ? "AMPE KẾ" : "VÔN KẾ";
            TMP_Text nameplate = CreateWorldLabel("MeterName", face, meterName,
                new Vector3(0.064f, -0.046f, -0.0035f), Quaternion.identity, 0.15f, 0.048f, 0.025f,
                new Color(0.90f, 0.94f, 0.97f));
            nameplate.fontStyle = FontStyles.Bold;
            nameplate.textWrappingMode = TextWrappingModes.NoWrap;

            meter.Configure(needle, readout, maxScale, unit, numFormat);
            root.GetComponent<InteractableObject>()
                .Configure(kind, $"Giữ chuột trái để cầm {title}", true, bodyRenderer);

            void CreateFoot(string name, float x, float z)
            {
                CreateNoCol(name, PrimitiveType.Cylinder, root, new Vector3(x, 0.003f, z),
                    new Vector3(0.020f, 0.003f, 0.020f), matDarkPlastic, castShadows: false);
            }

            void CreateSocket(string name, float x, string polarity, Material socketColor)
            {
                CreateNoCol(name + "Socket", PrimitiveType.Cylinder, root, new Vector3(x, 0.033f, -0.078f),
                    new Vector3(0.022f, 0.006f, 0.022f), socketColor, castShadows: false);
                CreateNoCol(name + "Contact", PrimitiveType.Cylinder, root, new Vector3(x, 0.0385f, -0.078f),
                    new Vector3(0.012f, 0.001f, 0.012f), matBrass, castShadows: false);
                CreateNoCol(name + "Opening", PrimitiveType.Cylinder, root, new Vector3(x, 0.0394f, -0.078f),
                    new Vector3(0.007f, 0.0005f, 0.007f), matDarkPlastic, castShadows: false);
                TMP_Text label = CreateWorldLabel(name + "Mark", root, polarity, new Vector3(x, 0.029f, -0.096f),
                    Quaternion.Euler(90f, 0f, 0f), 0.13f, 0.02f, 0.02f, Color.white);
                label.fontStyle = FontStyles.Bold;
            }
        }

        private static void CreateTerminalPost(string name, Transform parent, Vector3 localPos, Material capMat, Material metalMat)
        {
            GameObject post = new GameObject(name);
            post.transform.SetParent(parent, false);
            post.transform.localPosition = localPos;
            CreateNoCol("Collar", PrimitiveType.Cylinder, post.transform, Vector3.zero, new Vector3(0.016f, 0.008f, 0.016f), capMat, castShadows: false);
            CreateNoCol("Pin", PrimitiveType.Cylinder, post.transform, new Vector3(0f, 0.009f, 0f), new Vector3(0.008f, 0.006f, 0.008f), metalMat, castShadows: false);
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
            hud.Configure(dotImg, promptTmp);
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
            camGo.AddComponent<AudioListener>();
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
