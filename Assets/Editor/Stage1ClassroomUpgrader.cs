using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace Bai25.Editor
{
    /// <summary>
    /// Giai đoạn 1 nâng cấp đồ họa phòng học (KHÔNG sửa logic game, KHÔNG phá cấu trúc LabTable/CircuitLayout).
    /// Chạy qua menu Tools/Apply Stage 1 Classroom Graphics hoặc batchmode.
    /// </summary>
    public static class Stage1ClassroomUpgrader
    {
        private const string ScenePath = "Assets/Scenes/LabLesson25.unity";
        private const string TexDir = "Assets/Textures/Graphics";
        private const string MatDir = "Assets/Materials";
        private const string VolumeProfilePath = "Assets/Settings/LabVolumeProfile.asset";
        private const string DetailsRootName = "Stage1_ClassroomDetails";

        private static readonly StaticEditorFlags RoomStatic =
            StaticEditorFlags.ContributeGI |
            StaticEditorFlags.BatchingStatic |
            StaticEditorFlags.ReflectionProbeStatic;

        // Bảng màu cách điệu thống nhất
        private static readonly Color WallCreamBlue = new Color(0.86f, 0.90f, 0.92f);
        private static readonly Color TrimWarmWhite = new Color(0.94f, 0.93f, 0.89f);
        private static readonly Color FloorWarmGray = new Color(0.76f, 0.74f, 0.70f);
        private static readonly Color WoodWarmBrown = new Color(0.54f, 0.36f, 0.22f);
        private static readonly Color BlackboardDeepGreen = new Color(0.08f, 0.22f, 0.14f);
        private static readonly Color AccentRed = new Color(0.78f, 0.20f, 0.18f);
        private static readonly Color SkyEmission = new Color(0.78f, 0.89f, 1.0f);
        private static readonly Color TubeEmission = new Color(1.0f, 0.98f, 0.92f);

        [MenuItem("Tools/Apply Stage 1 Classroom Graphics")]
        public static void ApplyStage1()
        {
            Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            if (GameObject.Find("VR_UpgradedClassroom") != null)
            {
                Debug.Log("The shared classroom already includes upgraded graphics.");
                return;
            }

            EnsureFolders();

            // 1. Sinh bộ texture procedural (<= 512x512, bật nén & mipmap)
            Texture2D texWood = CreateWoodTexture("Tex_Wood_Warm", WoodWarmBrown, 512);
            Texture2D texWall = CreateWallTexture("Tex_Wall_Soft", WallCreamBlue, 256);
            Texture2D texFloor = CreateFloorTexture("Tex_Floor_Warm", FloorWarmGray, 512);
            Texture2D normFloor = CreateFloorNormal("Tex_Floor_Normal", 256);
            Texture2D normTable = CreateWoodNormal("Tex_Table_Normal", 256);
            Texture2D texPoster1 = CreatePoster251("Tex_Poster_25_1", 512);
            Texture2D texPoster2 = CreatePoster252("Tex_Poster_25_2", 512);
            Texture2D texClock = CreateClockFace("Tex_ClockFace", 256);

            Shader urpLit = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");

            // 2. Cập nhật vật liệu phòng học theo bảng màu thống nhất
            Material matWall = UpdateOrCreateLit("Mat_Wall", urpLit, Color.white, 0f, 0.14f, texWall, new Vector2(3f, 1.5f));
            Material matFloor = UpdateOrCreateLit("Mat_Floor", urpLit, Color.white, 0f, 0.28f, texFloor, new Vector2(5f, 4f), normFloor, 0.28f);
            Material matWood = UpdateOrCreateLit("Mat_Wood", urpLit, Color.white, 0f, 0.35f, texWood, new Vector2(1.5f, 1.5f));
            Material matTrim = UpdateOrCreateLit("Mat_WallTrim", urpLit, TrimWarmWhite, 0f, 0.24f);
            Material matBoard = UpdateOrCreateLit("Mat_Blackboard", urpLit, BlackboardDeepGreen, 0f, 0.18f);
            Material matAccentRed = UpdateOrCreateLit("Mat_AccentRed", urpLit, AccentRed, 0.15f, 0.50f);
            Material matDarkMetal = UpdateOrCreateLit("Mat_DarkPlastic", urpLit, new Color(0.16f, 0.18f, 0.21f), 0.25f, 0.45f);
            Material matWindowSky = UpdateOrCreateEmissive("Mat_WindowSky", urpLit, SkyEmission, SkyEmission * 1.15f, 0.6f);
            Material matTubeLight = UpdateOrCreateEmissive("Mat_CeilingTube", urpLit, Color.white, TubeEmission * 1.6f, 0.3f);
            Material matPoster1 = UpdateOrCreateLit("Mat_Poster_25_1", urpLit, Color.white, 0f, 0.18f, texPoster1, Vector2.one);
            Material matPoster2 = UpdateOrCreateLit("Mat_Poster_25_2", urpLit, Color.white, 0f, 0.18f, texPoster2, Vector2.one);
            Material matClock = UpdateOrCreateLit("Mat_ClockFace", urpLit, Color.white, 0f, 0.22f, texClock, Vector2.one);

            // Gắn thêm normal map nhẹ cho mặt bàn (không đổi màu/tính chất tương tác)
            Material matTableTop = AssetDatabase.LoadAssetAtPath<Material>($"{MatDir}/Mat_TableTop.mat");
            if (matTableTop != null && normTable != null)
            {
                matTableTop.SetTexture("_BumpMap", normTable);
                matTableTop.SetFloat("_BumpScale", 0.22f);
                matTableTop.EnableKeyword("_NORMALMAP");
                EditorUtility.SetDirty(matTableTop);
            }

            // Áp lại vật liệu cửa sổ để phát sáng màu trời nhạt
            GameObject room = GameObject.Find("Room");
            if (room == null)
            {
                Debug.LogError("[Stage1ClassroomUpgrader] Không tìm thấy GameObject 'Room' trong scene.");
                return;
            }

            ApplyMaterialByNameContains(room.transform, "WindowGlass", matWindowSky);
            ApplyMaterialByNameContains(room.transform, "Wall_Back", matWall);
            ApplyMaterialByNameContains(room.transform, "Wall_Front_", matWall);
            ApplyMaterialByNameContains(room.transform, "Wall_Left_Bottom", matWall);
            ApplyMaterialByNameContains(room.transform, "Wall_Left_Top", matWall);
            ApplyMaterialByNameContains(room.transform, "Wall_Left_South", matWall);
            ApplyMaterialByNameContains(room.transform, "Wall_Left_North", matWall);
            ApplyMaterialByNameContains(room.transform, "Wall_Right_Bottom", matWall);
            ApplyMaterialByNameContains(room.transform, "Wall_Right_Top", matWall);
            ApplyMaterialByNameContains(room.transform, "Wall_Right_South", matWall);
            ApplyMaterialByNameContains(room.transform, "Wall_Right_North", matWall);
            ApplyMaterialByNameContains(room.transform, "Floor", matFloor);
            ApplyMaterialByNameContains(room.transform, "Blackboard", matBoard);
            ApplyMaterialByNameContains(room.transform, "Door_Panel", matWood);

            // Xóa nhóm chi tiết cũ nếu chạy lại
            Transform oldDetails = room.transform.Find(DetailsRootName);
            if (oldDetails != null)
            {
                Object.DestroyImmediate(oldDetails.gameObject);
            }

            var detailsRoot = new GameObject(DetailsRootName).transform;
            detailsRoot.SetParent(room.transform, false);

            // 3. Len chân tường + khung cửa + khung cửa sổ + viền bảng đen
            AddBox("Baseboard_FrontL", detailsRoot, new Vector3(-2.8f, 0.06f, -3.99f), new Vector3(4.4f, 0.12f, 0.03f), matTrim);
            AddBox("Baseboard_FrontR", detailsRoot, new Vector3(2.8f, 0.06f, -3.99f), new Vector3(4.4f, 0.12f, 0.03f), matTrim);
            AddBox("Baseboard_Back2", detailsRoot, new Vector3(0f, 0.06f, 3.98f), new Vector3(10f, 0.12f, 0.04f), matTrim);
            AddBox("Baseboard_Left2", detailsRoot, new Vector3(-4.98f, 0.06f, 0f), new Vector3(0.04f, 0.12f, 8f), matTrim);
            AddBox("Baseboard_Right2", detailsRoot, new Vector3(4.98f, 0.06f, 0f), new Vector3(0.04f, 0.12f, 8f), matTrim);

            // Khung cửa ra vào + tay nắm đỏ điểm nhấn
            AddBox("DoorFrame_L", detailsRoot, new Vector3(-0.62f, 1.1f, -3.99f), new Vector3(0.08f, 2.24f, 0.08f), matWood);
            AddBox("DoorFrame_R", detailsRoot, new Vector3(0.62f, 1.1f, -3.99f), new Vector3(0.08f, 2.24f, 0.08f), matWood);
            AddBox("DoorFrame_Top", detailsRoot, new Vector3(0f, 2.22f, -3.99f), new Vector3(1.32f, 0.08f, 0.08f), matWood);
            AddBox("DoorHandle", detailsRoot, new Vector3(0.42f, 1.05f, -3.98f), new Vector3(0.14f, 0.035f, 0.06f), matAccentRed);

            // Khung 2 cửa sổ (trái & phải)
            AddWindowFrame("WinL", detailsRoot, -4.98f, matTrim);
            AddWindowFrame("WinR", detailsRoot, 4.98f, matTrim);

            // Viền dọc 2 bên bảng đen
            AddBox("BlackboardFrame_L", detailsRoot, new Vector3(-1.73f, 1.75f, 3.95f), new Vector3(0.06f, 1.44f, 0.09f), matWood);
            AddBox("BlackboardFrame_R", detailsRoot, new Vector3(1.73f, 1.75f, 3.95f), new Vector3(0.06f, 1.44f, 0.09f), matWood);

            // 4. Đèn tuýp trên trần đặt đúng vị trí các đèn Baked
            string[] lightNames = { "CeilingLight_Baked_1", "CeilingLight_Baked_2", "CeilingLight_Baked_3" };
            for (int i = 0; i < lightNames.Length; i++)
            {
                GameObject lGo = GameObject.Find(lightNames[i]);
                Vector3 pos = lGo != null ? new Vector3(lGo.transform.position.x, 3.16f, lGo.transform.position.z)
                                          : new Vector3((i - 1) * 2.5f, 3.16f, 0f);
                AddBox($"TubeFixtureHousing_{i + 1}", detailsRoot, pos + new Vector3(0f, 0.02f, 0f), new Vector3(1.45f, 0.04f, 0.16f), matDarkMetal);
                AddBox($"TubeFixtureGlow_{i + 1}", detailsRoot, pos - new Vector3(0f, 0.015f, 0f), new Vector3(1.36f, 0.03f, 0.10f), matTubeLight);
            }

            // 5. 2 poster sơ đồ mạch Hình 25.1 & 25.2 dán tường sau (hai bên bảng đen)
            AddPoster(detailsRoot, "Poster_25_1", new Vector3(-3.0f, 1.85f, 3.97f), matPoster1, matWood, "HÌNH 25.1 · ĐO DÒNG ĐIỆN (I)");
            AddPoster(detailsRoot, "Poster_25_2", new Vector3(3.0f, 1.85f, 3.97f), matPoster2, matWood, "HÌNH 25.2 · ĐO HIỆU ĐIỆN THẾ (U)");

            // 6. Đạo cụ nhỏ (không tương tác): đồng hồ treo tường, hộp dụng cụ trên tủ 1, ổ cắm trên tường cạnh tủ 2
            AddWallClock(detailsRoot, new Vector3(0f, 2.82f, 3.96f), matClock, matDarkMetal, matAccentRed);
            AddToolbox(detailsRoot, new Vector3(-3.8f, 1.86f, 3.45f), matAccentRed, matDarkMetal);
            AddWallOutlet(detailsRoot, new Vector3(2.85f, 0.55f, 3.98f), matTrim, matDarkMetal);

            // 7. Volume nhẹ: Tonemapping + Color Adjustments + Vignette nhẹ (KHÔNG Bloom/DoF/SSAO)
            UpdateLightVolumeProfile();

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.SaveAssets();
            Debug.Log("[Stage1ClassroomUpgrader] Hoàn tất Giai đoạn 1 nâng cấp phòng học.");
        }

        private static void AddWindowFrame(string prefix, Transform parent, float x, Material matTrim)
        {
            float inward = x < 0 ? 0.02f : -0.02f;
            AddBox($"{prefix}_Top", parent, new Vector3(x + inward, 2.31f, 0f), new Vector3(0.08f, 0.05f, 2.08f), matTrim);
            AddBox($"{prefix}_Bot", parent, new Vector3(x + inward, 1.09f, 0f), new Vector3(0.08f, 0.05f, 2.08f), matTrim);
            AddBox($"{prefix}_L", parent, new Vector3(x + inward, 1.70f, -1.02f), new Vector3(0.08f, 1.24f, 0.05f), matTrim);
            AddBox($"{prefix}_R", parent, new Vector3(x + inward, 1.70f, 1.02f), new Vector3(0.08f, 1.24f, 0.05f), matTrim);
        }

        private static void AddPoster(Transform parent, string name, Vector3 pos, Material posterMat, Material frameMat, string caption)
        {
            AddBox($"{name}_Frame", parent, pos, new Vector3(1.16f, 0.90f, 0.025f), frameMat);
            GameObject quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            quad.name = $"{name}_Art";
            quad.transform.SetParent(parent, false);
            quad.transform.position = pos + new Vector3(0f, 0.03f, -0.016f);
            quad.transform.localScale = new Vector3(1.06f, 0.72f, 1f);
            quad.GetComponent<Renderer>().sharedMaterial = posterMat;
            quad.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            Object.DestroyImmediate(quad.GetComponent<Collider>());
            GameObjectUtility.SetStaticEditorFlags(quad, RoomStatic);

            var lblGo = new GameObject($"{name}_Caption");
            lblGo.transform.SetParent(parent, false);
            lblGo.transform.position = pos + new Vector3(0f, -0.37f, -0.018f);
            var tmp = lblGo.AddComponent<TextMeshPro>();
            tmp.text = caption;
            tmp.fontSize = 0.55f;
            tmp.fontStyle = FontStyles.Bold;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = Color.white;
            tmp.rectTransform.sizeDelta = new Vector2(1.08f, 0.14f);
            if (TMP_Settings.instance != null && TMP_Settings.defaultFontAsset != null)
            {
                tmp.font = TMP_Settings.defaultFontAsset;
            }
        }

        private static void AddWallClock(Transform parent, Vector3 pos, Material faceMat, Material rimMat, Material redMat)
        {
            GameObject rim = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            rim.name = "WallClock_Rim";
            rim.transform.SetParent(parent, false);
            rim.transform.position = pos;
            rim.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            rim.transform.localScale = new Vector3(0.46f, 0.025f, 0.46f);
            rim.GetComponent<Renderer>().sharedMaterial = rimMat;
            rim.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            Object.DestroyImmediate(rim.GetComponent<Collider>());
            GameObjectUtility.SetStaticEditorFlags(rim, RoomStatic);

            GameObject face = GameObject.CreatePrimitive(PrimitiveType.Quad);
            face.name = "WallClock_Face";
            face.transform.SetParent(parent, false);
            face.transform.position = pos + new Vector3(0f, 0f, -0.028f);
            face.transform.localScale = new Vector3(0.41f, 0.41f, 1f);
            face.GetComponent<Renderer>().sharedMaterial = faceMat;
            face.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            Object.DestroyImmediate(face.GetComponent<Collider>());
            GameObjectUtility.SetStaticEditorFlags(face, RoomStatic);

            AddBox("Clock_Hour", parent, pos + new Vector3(0.03f, 0.04f, -0.032f), new Vector3(0.016f, 0.11f, 0.008f), rimMat)
                .transform.localRotation = Quaternion.Euler(0f, 0f, -35f);
            AddBox("Clock_Min", parent, pos + new Vector3(-0.04f, 0.05f, -0.034f), new Vector3(0.012f, 0.15f, 0.008f), rimMat)
                .transform.localRotation = Quaternion.Euler(0f, 0f, 40f);
            AddBox("Clock_Sec", parent, pos + new Vector3(0f, -0.04f, -0.036f), new Vector3(0.006f, 0.15f, 0.006f), redMat)
                .transform.localRotation = Quaternion.Euler(0f, 0f, 165f);
        }

        private static void AddToolbox(Transform parent, Vector3 basePos, Material redMat, Material metalMat)
        {
            AddBox("Toolbox_Body", parent, basePos + new Vector3(0f, 0.09f, 0f), new Vector3(0.42f, 0.18f, 0.22f), redMat);
            AddBox("Toolbox_Lid", parent, basePos + new Vector3(0f, 0.19f, 0f), new Vector3(0.44f, 0.03f, 0.24f), metalMat);
            AddBox("Toolbox_Handle", parent, basePos + new Vector3(0f, 0.23f, 0f), new Vector3(0.18f, 0.025f, 0.03f), metalMat);
        }

        private static void AddWallOutlet(Transform parent, Vector3 pos, Material plateMat, Material holeMat)
        {
            AddBox("WallOutlet_Plate", parent, pos, new Vector3(0.16f, 0.10f, 0.02f), plateMat);
            AddBox("WallOutlet_SlotL", parent, pos + new Vector3(-0.035f, 0f, -0.012f), new Vector3(0.022f, 0.028f, 0.01f), holeMat);
            AddBox("WallOutlet_SlotR", parent, pos + new Vector3(0.035f, 0f, -0.012f), new Vector3(0.022f, 0.028f, 0.01f), holeMat);
        }

        private static GameObject AddBox(string name, Transform parent, Vector3 pos, Vector3 scale, Material mat)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            go.transform.localScale = scale;
            var r = go.GetComponent<Renderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = ShadowCastingMode.Off;
            Object.DestroyImmediate(go.GetComponent<Collider>());
            GameObjectUtility.SetStaticEditorFlags(go, RoomStatic);
            return go;
        }

        private static void ApplyMaterialByNameContains(Transform root, string part, Material mat)
        {
            foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
            {
                if (t.name.Contains(part))
                {
                    var r = t.GetComponent<Renderer>();
                    if (r != null) r.sharedMaterial = mat;
                }
            }
        }

        private static void UpdateLightVolumeProfile()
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

            var tonemap = profile.Add<Tonemapping>(true);
            tonemap.mode.value = TonemappingMode.Neutral;
            tonemap.mode.overrideState = true;

            var colorAdj = profile.Add<ColorAdjustments>(true);
            colorAdj.postExposure.value = 0.05f;
            colorAdj.postExposure.overrideState = true;
            colorAdj.contrast.value = 6f;
            colorAdj.contrast.overrideState = true;
            colorAdj.saturation.value = 6f;
            colorAdj.saturation.overrideState = true;

            var vignette = profile.Add<Vignette>(true);
            vignette.intensity.value = 0.14f;
            vignette.intensity.overrideState = true;
            vignette.smoothness.value = 0.45f;
            vignette.smoothness.overrideState = true;

            EditorUtility.SetDirty(profile);
        }

        private static void EnsureFolders()
        {
            if (!AssetDatabase.IsValidFolder("Assets/Textures")) AssetDatabase.CreateFolder("Assets", "Textures");
            if (!AssetDatabase.IsValidFolder(TexDir)) AssetDatabase.CreateFolder("Assets/Textures", "Graphics");
        }

        private static Material UpdateOrCreateLit(string name, Shader shader, Color color, float metallic, float smoothness,
            Texture2D mainTex = null, Vector2? tiling = null, Texture2D normalMap = null, float bumpScale = 0.25f)
        {
            string path = $"{MatDir}/{name}.mat";
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, path);
            }
            else mat.shader = shader;

            mat.color = color;
            mat.enableInstancing = true;
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", metallic);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
            if (mainTex != null)
            {
                mat.mainTexture = mainTex;
                if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", mainTex);
                Vector2 t = tiling ?? Vector2.one;
                mat.mainTextureScale = t;
                if (mat.HasProperty("_BaseMap_ST")) mat.SetTextureScale("_BaseMap", t);
            }
            if (normalMap != null)
            {
                mat.SetTexture("_BumpMap", normalMap);
                mat.SetFloat("_BumpScale", bumpScale);
                mat.EnableKeyword("_NORMALMAP");
            }
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Material UpdateOrCreateEmissive(string name, Shader shader, Color color, Color emission, float smoothness)
        {
            Material mat = UpdateOrCreateLit(name, shader, color, 0f, smoothness);
            mat.SetColor("_EmissionColor", emission);
            mat.EnableKeyword("_EMISSION");
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Texture2D CreateWoodTexture(string name, Color baseCol, int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, true);
            Color dark = baseCol * 0.78f;
            Color light = baseCol * 1.14f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float u = x / (float)size;
                    float v = y / (float)size;
                    float rings = Mathf.Sin((v * 20f + Mathf.PerlinNoise(u * 4f, v * 8f) * 2.2f) * Mathf.PI) * 0.5f + 0.5f;
                    float fine = Mathf.PerlinNoise(u * 32f, v * 5f);
                    Color c = Color.Lerp(dark, light, rings * 0.65f + fine * 0.35f);
                    c.a = 1f;
                    tex.SetPixel(x, y, c);
                }
            }
            tex.Apply(true);
            return SaveTex(name, tex, isNormal: false);
        }

        private static Texture2D CreateWallTexture(string name, Color baseCol, int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, true);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float n = (Mathf.PerlinNoise(x * 0.08f, y * 0.08f) - 0.5f) * 0.035f;
                    tex.SetPixel(x, y, new Color(baseCol.r + n, baseCol.g + n, baseCol.b + n, 1f));
                }
            }
            tex.Apply(true);
            return SaveTex(name, tex, isNormal: false);
        }

        private static Texture2D CreateFloorTexture(string name, Color baseCol, int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, true);
            Color grout = baseCol * 0.78f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    int gx = x % 256;
                    int gy = y % 256;
                    if (gx < 4 || gy < 4)
                    {
                        tex.SetPixel(x, y, new Color(grout.r, grout.g, grout.b, 1f));
                        continue;
                    }
                    bool alt = ((x / 256) + (y / 256)) % 2 == 0;
                    float n = (Mathf.PerlinNoise(x * 0.06f, y * 0.06f) - 0.5f) * 0.03f;
                    Color c = baseCol * (alt ? 1.03f : 0.97f);
                    tex.SetPixel(x, y, new Color(c.r + n, c.g + n, c.b + n, 1f));
                }
            }
            tex.Apply(true);
            return SaveTex(name, tex, isNormal: false);
        }

        private static Texture2D CreateFloorNormal(string name, int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, true);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    int gx = x % 128;
                    int gy = y % 128;
                    float nx = 0.5f;
                    float ny = 0.5f;
                    if (gx < 3) nx = 0.72f;
                    else if (gx > 125) nx = 0.28f;
                    if (gy < 3) ny = 0.72f;
                    else if (gy > 125) ny = 0.28f;
                    tex.SetPixel(x, y, new Color(nx, ny, 1f, 1f));
                }
            }
            tex.Apply(true);
            return SaveTex(name, tex, isNormal: true);
        }

        private static Texture2D CreateWoodNormal(string name, int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, true);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float u = x / (float)size;
                    float v = y / (float)size;
                    float h0 = Mathf.PerlinNoise(u * 20f, v * 5f);
                    float hx = Mathf.PerlinNoise((u + 0.01f) * 20f, v * 5f);
                    float hy = Mathf.PerlinNoise(u * 20f, (v + 0.01f) * 5f);
                    float nx = Mathf.Clamp01(0.5f + (h0 - hx) * 2.2f);
                    float ny = Mathf.Clamp01(0.5f + (h0 - hy) * 2.2f);
                    tex.SetPixel(x, y, new Color(nx, ny, 1f, 1f));
                }
            }
            tex.Apply(true);
            return SaveTex(name, tex, isNormal: true);
        }

        private static Texture2D CreatePoster251(string name, int size)
        {
            var tex = MakeSolid(size, new Color(0.97f, 0.98f, 0.99f));
            Color wire = new Color(0.12f, 0.16f, 0.22f);
            Color red = AccentRed;
            DrawRectOutline(tex, 72, 112, size - 72, size - 112, 6, wire);
            // Nguồn pin trên phải
            DrawLine(tex, 310, size - 140, 310, size - 84, 8, red);
            DrawLine(tex, 336, size - 126, 336, size - 98, 10, wire);
            // Ampe kế vị trí (1) và (2) trên nhánh dưới
            DrawCircleOutline(tex, 165, 112, 42, 6, new Color(0.14f, 0.42f, 0.72f));
            DrawCircleOutline(tex, 345, 112, 42, 6, new Color(0.14f, 0.42f, 0.72f));
            // Bóng đèn giữa nhánh dưới
            DrawCircleOutline(tex, 255, 112, 34, 6, new Color(0.84f, 0.56f, 0.12f));
            DrawLine(tex, 232, 89, 278, 135, 5, wire);
            DrawLine(tex, 232, 135, 278, 89, 5, wire);
            tex.Apply(true);
            return SaveTex(name, tex, isNormal: false);
        }

        private static Texture2D CreatePoster252(string name, int size)
        {
            var tex = MakeSolid(size, new Color(0.97f, 0.98f, 0.99f));
            Color wire = new Color(0.12f, 0.16f, 0.22f);
            Color red = AccentRed;
            DrawRectOutline(tex, 72, 180, size - 72, size - 104, 6, wire);
            DrawLine(tex, 310, size - 132, 310, size - 76, 8, red);
            DrawLine(tex, 336, size - 118, 336, size - 90, 10, wire);
            // Bóng đèn
            DrawCircleOutline(tex, 256, 180, 38, 6, new Color(0.84f, 0.56f, 0.12f));
            DrawLine(tex, 230, 154, 282, 206, 5, wire);
            DrawLine(tex, 230, 206, 282, 154, 5, wire);
            // Nhánh song song Vôn kế bên dưới đèn
            DrawLine(tex, 156, 180, 156, 86, 6, red);
            DrawLine(tex, 356, 180, 356, 86, 6, red);
            DrawLine(tex, 156, 86, 356, 86, 6, red);
            DrawCircleOutline(tex, 256, 86, 40, 6, new Color(0.12f, 0.56f, 0.44f));
            tex.Apply(true);
            return SaveTex(name, tex, isNormal: false);
        }

        private static Texture2D CreateClockFace(string name, int size)
        {
            var tex = MakeSolid(size, TrimWarmWhite);
            int c = size / 2;
            DrawCircleOutline(tex, c, c, c - 10, 6, new Color(0.18f, 0.20f, 0.24f));
            for (int i = 0; i < 12; i++)
            {
                float a = i * 30f * Mathf.Deg2Rad;
                int x0 = c + Mathf.RoundToInt(Mathf.Sin(a) * (c - 34));
                int y0 = c + Mathf.RoundToInt(Mathf.Cos(a) * (c - 34));
                int x1 = c + Mathf.RoundToInt(Mathf.Sin(a) * (c - 18));
                int y1 = c + Mathf.RoundToInt(Mathf.Cos(a) * (c - 18));
                DrawLine(tex, x0, y0, x1, y1, i % 3 == 0 ? 5 : 3, new Color(0.16f, 0.18f, 0.22f));
            }
            tex.Apply(true);
            return SaveTex(name, tex, isNormal: false);
        }

        private static Texture2D MakeSolid(int size, Color col)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, true);
            var pixels = new Color[size * size];
            for (int i = 0; i < pixels.Length; i++) pixels[i] = col;
            tex.SetPixels(pixels);
            return tex;
        }

        private static void DrawRectOutline(Texture2D tex, int x0, int y0, int x1, int y1, int t, Color col)
        {
            DrawLine(tex, x0, y0, x1, y0, t, col);
            DrawLine(tex, x0, y1, x1, y1, t, col);
            DrawLine(tex, x0, y0, x0, y1, t, col);
            DrawLine(tex, x1, y0, x1, y1, t, col);
        }

        private static void DrawCircleOutline(Texture2D tex, int cx, int cy, int r, int t, Color col)
        {
            for (int y = cy - r - t; y <= cy + r + t; y++)
            {
                for (int x = cx - r - t; x <= cx + r + t; x++)
                {
                    if (x < 0 || x >= tex.width || y < 0 || y >= tex.height) continue;
                    float d = Mathf.Sqrt((x - cx) * (x - cx) + (y - cy) * (y - cy));
                    if (Mathf.Abs(d - r) <= t * 0.5f) tex.SetPixel(x, y, col);
                }
            }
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
                        int x = px + dx;
                        int y = py + dy;
                        if (x >= 0 && x < tex.width && y >= 0 && y < tex.height) tex.SetPixel(x, y, col);
                    }
            }
        }

        private static Texture2D SaveTex(string name, Texture2D tex, bool isNormal)
        {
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
                imp.anisoLevel = 4;
                imp.maxTextureSize = 1024;
                imp.textureCompression = TextureImporterCompression.Compressed;
                imp.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }
    }
}
