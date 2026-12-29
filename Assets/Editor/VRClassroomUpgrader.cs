using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace Bai25.Editor
{
    public static class VRClassroomUpgrader
    {
        private const string MatDir = "Assets/Materials";
        private const string RootName = "VR_UpgradedClassroom";

        public static void UpgradeVrClassroom(Scene scene)
        {
            // Clear stale Lightmap from the smaller 10x8 room so real-time lights on/off work authentically
            Lightmapping.lightingDataAsset = null;

            GameObject oldRoom = GameObject.Find("Room");
            if (oldRoom != null) oldRoom.SetActive(false);

            GameObject oldUpgraded = GameObject.Find(RootName);
            if (oldUpgraded != null) Object.DestroyImmediate(oldUpgraded);

            var root = new GameObject(RootName).transform;
            var meshes = BuildMeshLibrary();
            var mats = BuildPbrMaterials();

            BuildArchitecture(root, meshes, mats);
            BuildCeilingLighting(root, meshes, mats);
            BuildPodiumAndFrontWall(root, meshes, mats);
            BuildGlassLabCabinet(root, "VR_Cabinet_West", new Vector3(-5.92f, 0f, 3.65f), 90f, meshes, mats);
            BuildGlassLabCabinet(root, "VR_Cabinet_East", new Vector3(5.92f, 0f, 3.65f), -90f, meshes, mats);
            BuildSideEquipmentTable(root, new Vector3(5.55f, 0f, 0.10f), meshes, mats);
            BuildStudentDesks(root, meshes, mats);
            BuildPottedPlant(root, "VR_Plant_NW", new Vector3(-5.55f, 0f, 4.70f), meshes, mats);
            BuildPottedPlant(root, "VR_Plant_NE", new Vector3(5.55f, 0f, 4.70f), meshes, mats);
            BuildBulletinBoard(root, meshes, mats);

            VRClassroomPropsBuilder.BuildAllInteractiveProps(root, meshes, mats);
            ConfigureVrLightingAndProbes();
        }

        internal sealed class VrMeshLib
        {
            public Mesh BevelBox, CurvedChairBack, ClockBezel, ClockDisc;
            public Mesh Erlenmeyer, RoundFlask, Beaker, HollowBin, LampShade;
            public Mesh FanHousing, PlanterPot, GlobePedestal, GlobeArc, Leaf;
        }

        internal sealed class VrMatSet
        {
            public Material Floor, Wall, DadoSlats, Trim, Ceiling, Glass, WindowSky;
            public Material OakWood, WalnutWood, Chrome, DarkMetal, Brass, AccentRed, BlueBook, ChalkGreen;
            public Material TubeGlow, PlasticWhite, Poster1, Poster2, ClockDial, CoverCloth;
            public Material LiqBlue, LiqAmber, LiqGreen, LeafGreen, Terracotta, Soil, PaperWhite;
        }

        private static VrMeshLib BuildMeshLibrary() => new VrMeshLib
        {
            BevelBox = VRProceduralMeshFactory.GetBeveledUnitBox(),
            CurvedChairBack = VRProceduralMeshFactory.CreateCurvedChairBack(),
            ClockBezel = VRProceduralMeshFactory.CreateClockBezel(),
            ClockDisc = VRProceduralMeshFactory.CreateClockDisc("VR_ClockDisc", 0.215f, 40),
            Erlenmeyer = VRProceduralMeshFactory.CreateErlenmeyerFlask(),
            RoundFlask = VRProceduralMeshFactory.CreateRoundFlask(),
            Beaker = VRProceduralMeshFactory.CreateBeaker(),
            HollowBin = VRProceduralMeshFactory.CreateHollowTrashBin(),
            LampShade = VRProceduralMeshFactory.CreateDeskLampShade(),
            FanHousing = VRProceduralMeshFactory.CreateFanMotorHousing(),
            PlanterPot = VRProceduralMeshFactory.CreatePlanterPot(),
            GlobePedestal = VRProceduralMeshFactory.CreateGlobePedestal(),
            GlobeArc = VRProceduralMeshFactory.CreateArcTube("VR_GlobeArc", 0.168f, 0.0085f, -15f, 195f),
            Leaf = VRProceduralMeshFactory.CreateBotanicalLeaf()
        };

        private static VrMatSet BuildPbrMaterials()
        {
            Shader lit = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            var (oakAlb, oakNorm) = VRPbrTextureFactory.CreateWoodPbr("Tex_VR_Oak", new Color(0.68f, 0.49f, 0.30f));
            var (walAlb, walNorm) = VRPbrTextureFactory.CreateWoodPbr("Tex_VR_Walnut", new Color(0.34f, 0.21f, 0.13f));
            var (flAlb, flNorm) = VRPbrTextureFactory.CreateTerrazzoFloorPbr();
            var (clAlb, clNorm) = VRPbrTextureFactory.CreateAcousticCeilingPbr();
            var (ddAlb, ddNorm) = VRPbrTextureFactory.CreateDadoPanelPbr();
            Texture2D clockTex = VRPbrTextureFactory.CreateHighResClockDial();
            Texture2D poster1Tex = VRPbrTextureFactory.ImportHighResPoster("Assets/Textures/Graphics/Tex_VR_Poster_25_1.png");
            Texture2D poster2Tex = VRPbrTextureFactory.ImportHighResPoster("Assets/Textures/Graphics/Tex_VR_Poster_25_2.png");

            return new VrMatSet
            {
                Floor = MakePbr("Mat_VR_FloorTerrazzo", lit, Color.white, 0.04f, 0.46f, flAlb, new Vector2(6.5f, 5.2f), flNorm, 0.35f),
                Wall = MakePbr("Mat_VR_WallPlaster", lit, new Color(0.91f, 0.92f, 0.90f), 0f, 0.14f),
                DadoSlats = MakePbr("Mat_VR_DadoSlats", lit, Color.white, 0.02f, 0.34f, ddAlb, new Vector2(8f, 1f), ddNorm, 0.45f),
                Trim = MakePbr("Mat_VR_TrimCream", lit, new Color(0.96f, 0.95f, 0.92f), 0f, 0.28f),
                Ceiling = MakePbr("Mat_VR_CeilingGrid", lit, Color.white, 0.02f, 0.16f, clAlb, new Vector2(7f, 6f), clNorm, 0.30f),
                Glass = MakeTransparent("Mat_VR_GlassClear", lit, new Color(0.76f, 0.89f, 0.96f, 0.22f), 0.95f),
                WindowSky = MakeEmissive("Mat_VR_WindowSky", lit, new Color(0.80f, 0.90f, 1f), new Color(0.78f, 0.89f, 1f) * 1.15f),
                OakWood = MakePbr("Mat_VR_OakWood", lit, Color.white, 0.03f, 0.44f, oakAlb, new Vector2(1.5f, 1.5f), oakNorm, 0.28f),
                WalnutWood = MakePbr("Mat_VR_WalnutWood", lit, Color.white, 0.04f, 0.48f, walAlb, new Vector2(1.4f, 1.4f), walNorm, 0.30f),
                Chrome = MakePbr("Mat_VR_Chrome", lit, new Color(0.80f, 0.82f, 0.85f), 0.90f, 0.84f),
                DarkMetal = MakePbr("Mat_VR_DarkMetal", lit, new Color(0.18f, 0.20f, 0.23f), 0.72f, 0.58f),
                Brass = MakePbr("Mat_VR_Brass", lit, new Color(0.86f, 0.68f, 0.26f), 0.92f, 0.82f),
                AccentRed = MakePbr("Mat_VR_AccentRed", lit, new Color(0.74f, 0.18f, 0.16f), 0.12f, 0.52f),
                BlueBook = MakePbr("Mat_VR_BlueBook", lit, new Color(0.16f, 0.34f, 0.60f), 0.02f, 0.36f),
                ChalkGreen = MakePbr("Mat_VR_ChalkGreen", lit, new Color(0.08f, 0.22f, 0.14f), 0f, 0.18f),
                TubeGlow = MakeEmissive("Mat_VR_CeilingTube", lit, Color.white, new Color(1f, 0.98f, 0.92f) * 1.8f),
                PlasticWhite = MakePbr("Mat_VR_PlasticWhite", lit, new Color(0.94f, 0.95f, 0.96f), 0.02f, 0.52f),
                Poster1 = MakePbr("Mat_VR_Poster_25_1", lit, Color.white, 0f, 0.22f, poster1Tex, Vector2.one),
                Poster2 = MakePbr("Mat_VR_Poster_25_2", lit, Color.white, 0f, 0.22f, poster2Tex, Vector2.one),
                ClockDial = MakePbr("Mat_VR_ClockDial512", lit, Color.white, 0f, 0.20f, clockTex, Vector2.one),
                CoverCloth = MakeTransparent("Mat_VR_BenchCover", lit, new Color(0.92f, 0.90f, 0.84f, 0.68f), 0.18f),
                LiqBlue = MakeTransparent("Mat_VR_LiqBlue", lit, new Color(0.15f, 0.55f, 0.92f, 0.72f), 0.90f),
                LiqAmber = MakeTransparent("Mat_VR_LiqAmber", lit, new Color(0.92f, 0.58f, 0.12f, 0.74f), 0.90f),
                LiqGreen = MakeTransparent("Mat_VR_LiqGreen", lit, new Color(0.18f, 0.76f, 0.42f, 0.72f), 0.90f),
                LeafGreen = MakePbr("Mat_VR_LeafGreen", lit, new Color(0.18f, 0.44f, 0.22f), 0f, 0.38f),
                Terracotta = MakePbr("Mat_VR_Terracotta", lit, new Color(0.72f, 0.40f, 0.28f), 0f, 0.30f),
                Soil = MakePbr("Mat_VR_Soil", lit, new Color(0.22f, 0.16f, 0.11f), 0f, 0.10f),
                PaperWhite = MakePbr("Mat_VR_PaperWhite", lit, new Color(0.97f, 0.97f, 0.95f), 0f, 0.16f)
            };
        }

        private static void BuildArchitecture(Transform root, VrMeshLib g, VrMatSet m)
        {
            var arch = new GameObject("Architecture").transform;
            arch.SetParent(root, false);

            AddBox("VR_Floor", arch, new Vector3(0f, -0.10f, 0f), new Vector3(13.2f, 0.20f, 10.6f), m.Floor, true, false);
            AddBox("VR_Ceiling", arch, new Vector3(0f, 3.60f, 0f), new Vector3(13.2f, 0.20f, 10.6f), m.Ceiling, true, false);

            // North wall + grooved dado paneling + crown & baseboard moldings
            AddBox("Wall_North", arch, new Vector3(0f, 1.75f, 5.30f), new Vector3(13.2f, 3.50f, 0.20f), m.Wall, true, false);
            AddBox("Dado_North", arch, new Vector3(0f, 0.52f, 5.18f), new Vector3(13.0f, 1.04f, 0.03f), m.DadoSlats, false, false);
            AddBevel("DadoRail_North", arch, new Vector3(0f, 1.06f, 5.16f), new Vector3(13.0f, 0.055f, 0.065f), g.BevelBox, m.WalnutWood, false, false);
            AddBevel("Crown_North", arch, new Vector3(0f, 3.45f, 5.16f), new Vector3(13.0f, 0.10f, 0.07f), g.BevelBox, m.Trim, false, false);

            // South wall + detailed paneled classroom door with lever handle & transom glass
            AddBox("Wall_South_L", arch, new Vector3(-3.65f, 1.75f, -5.30f), new Vector3(5.90f, 3.50f, 0.20f), m.Wall, true, false);
            AddBox("Wall_South_R", arch, new Vector3(3.65f, 1.75f, -5.30f), new Vector3(5.90f, 3.50f, 0.20f), m.Wall, true, false);
            AddBox("Wall_South_Top", arch, new Vector3(0f, 3.04f, -5.30f), new Vector3(1.40f, 0.92f, 0.20f), m.Wall, true, false);
            AddBox("Dado_South_L", arch, new Vector3(-3.65f, 0.52f, -5.18f), new Vector3(5.80f, 1.04f, 0.03f), m.DadoSlats, false, false);
            AddBox("Dado_South_R", arch, new Vector3(3.65f, 0.52f, -5.18f), new Vector3(5.80f, 1.04f, 0.03f), m.DadoSlats, false, false);

            AddBevel("Door_FrameL", arch, new Vector3(-0.72f, 1.28f, -5.17f), new Vector3(0.11f, 2.56f, 0.13f), g.BevelBox, m.WalnutWood, false, false);
            AddBevel("Door_FrameR", arch, new Vector3(0.72f, 1.28f, -5.17f), new Vector3(0.11f, 2.56f, 0.13f), g.BevelBox, m.WalnutWood, false, false);
            AddBevel("Door_FrameTop", arch, new Vector3(0f, 2.56f, -5.17f), new Vector3(1.56f, 0.11f, 0.13f), g.BevelBox, m.WalnutWood, false, false);
            AddBevel("Door_Leaf", arch, new Vector3(0f, 1.12f, -5.22f), new Vector3(1.32f, 2.24f, 0.06f), g.BevelBox, m.OakWood, true, false);
            AddBevel("Door_WindowFrame", arch, new Vector3(0f, 1.66f, -5.18f), new Vector3(0.96f, 0.80f, 0.03f), g.BevelBox, m.WalnutWood, false, false);
            AddBox("Door_WindowGlass", arch, new Vector3(0f, 1.66f, -5.175f), new Vector3(0.86f, 0.70f, 0.015f), m.Glass, false, false);
            AddBevel("Door_LowerPanel", arch, new Vector3(0f, 0.58f, -5.18f), new Vector3(0.92f, 0.72f, 0.03f), g.BevelBox, m.WalnutWood, false, false);
            AddBox("Door_KickPlate", arch, new Vector3(0f, 0.10f, -5.18f), new Vector3(1.26f, 0.16f, 0.015f), m.Chrome, false, false);
            AddBevel("Door_HandlePlate", arch, new Vector3(0.48f, 1.05f, -5.17f), new Vector3(0.055f, 0.19f, 0.016f), g.BevelBox, m.Brass, false, false);
            AddBevel("Door_Lever", arch, new Vector3(0.43f, 1.08f, -5.13f), new Vector3(0.14f, 0.026f, 0.026f), g.BevelBox, m.Brass, false, false);
            CreateWorldText("Door_Plaque", arch, "PHÒNG THỰC HÀNH VẬT LÍ · LỚP 8",
                new Vector3(0f, 2.78f, -5.16f), Quaternion.Euler(0f, 180f, 0f), 0.72f, 2.8f, 0.24f, new Color(0.16f, 0.24f, 0.20f));

            BuildSideWallWithWindows(arch, "West", -6.60f, g, m);
            BuildSideWallWithWindows(arch, "East", 6.60f, g, m);
        }

        private static void BuildSideWallWithWindows(Transform parent, string side, float xWall, VrMeshLib g, VrMatSet m)
        {
            float inward = xWall < 0f ? 0.14f : -0.14f;
            float xIn = xWall + inward;
            AddBox($"Wall_{side}_Low", parent, new Vector3(xWall, 0.52f, 0f), new Vector3(0.20f, 1.04f, 10.6f), m.Wall, true, false);
            AddBox($"Wall_{side}_High", parent, new Vector3(xWall, 3.03f, 0f), new Vector3(0.20f, 0.94f, 10.6f), m.Wall, true, false);
            AddBox($"Wall_{side}_PierS", parent, new Vector3(xWall, 1.80f, -4.05f), new Vector3(0.20f, 1.54f, 2.50f), m.Wall, true, false);
            AddBox($"Wall_{side}_PierMid", parent, new Vector3(xWall, 1.80f, 0f), new Vector3(0.20f, 1.54f, 1.20f), m.Wall, true, false);
            AddBox($"Wall_{side}_PierN", parent, new Vector3(xWall, 1.80f, 4.05f), new Vector3(0.20f, 1.54f, 2.50f), m.Wall, true, false);
            AddBox($"Dado_{side}", parent, new Vector3(xIn, 0.52f, 0f), new Vector3(0.03f, 1.04f, 10.4f), m.DadoSlats, false, false);
            AddBevel($"DadoRail_{side}", parent, new Vector3(xIn, 1.05f, 0f), new Vector3(0.06f, 0.05f, 10.4f), g.BevelBox, m.WalnutWood, false, false);
            AddBevel($"Crown_{side}", parent, new Vector3(xIn, 3.45f, 0f), new Vector3(0.07f, 0.10f, 10.4f), g.BevelBox, m.Trim, false, false);

            float[] winZs = { -1.70f, 1.70f };
            for (int i = 0; i < winZs.Length; i++)
            {
                float z = winZs[i];
                AddBox($"Win_{side}_{i}_Sky", parent, new Vector3(xWall, 1.80f, z), new Vector3(0.03f, 1.50f, 2.20f), m.WindowSky, true, false);
                AddBevel($"Win_{side}_{i}_Sill", parent, new Vector3(xIn, 1.04f, z), new Vector3(0.22f, 0.055f, 2.34f), g.BevelBox, m.Trim, false, false);
                AddBevel($"Win_{side}_{i}_Top", parent, new Vector3(xIn, 2.57f, z), new Vector3(0.12f, 0.065f, 2.34f), g.BevelBox, m.Trim, false, false);
                AddBevel($"Win_{side}_{i}_JambL", parent, new Vector3(xIn, 1.80f, z - 1.13f), new Vector3(0.12f, 1.54f, 0.06f), g.BevelBox, m.Trim, false, false);
                AddBevel($"Win_{side}_{i}_JambR", parent, new Vector3(xIn, 1.80f, z + 1.13f), new Vector3(0.12f, 1.54f, 0.06f), g.BevelBox, m.Trim, false, false);
                AddBevel($"Win_{side}_{i}_MulV", parent, new Vector3(xIn, 1.80f, z), new Vector3(0.06f, 1.50f, 0.055f), g.BevelBox, m.Chrome, false, false);
                AddBevel($"Win_{side}_{i}_MulH", parent, new Vector3(xIn, 1.80f, z), new Vector3(0.06f, 0.055f, 2.20f), g.BevelBox, m.Chrome, false, false);
            }
        }

        private static void BuildCeilingLighting(Transform root, VrMeshLib g, VrMatSet m)
        {
            var lightsRoot = new GameObject("VR_CeilingLighting").transform;
            lightsRoot.SetParent(root, false);

            Vector3[] tubePositions =
            {
                new(-3.2f, 3.46f, 1.6f), new(3.2f, 3.46f, 1.6f),
                new(-3.2f, 3.46f, -2.0f), new(3.2f, 3.46f, -2.0f)
            };
            for (int i = 0; i < tubePositions.Length; i++)
            {
                Vector3 p = tubePositions[i];
                AddBevel($"VR_TubeFrame_{i + 1}", lightsRoot, p + Vector3.up * 0.025f, new Vector3(1.68f, 0.045f, 0.42f), g.BevelBox, m.Chrome, false, false);
                AddBox($"VR_CeilingTube_{i + 1}", lightsRoot, p, new Vector3(1.58f, 0.022f, 0.32f), m.TubeGlow, false, false);

                var lGo = new GameObject($"VR_CeilingLight_{i + 1}");
                lGo.transform.SetParent(lightsRoot, false);
                lGo.transform.position = p - Vector3.up * 0.24f;
                Light l = lGo.AddComponent<Light>();
                l.type = LightType.Point;
                l.lightmapBakeType = LightmapBakeType.Realtime;
                l.range = 11.5f;
                l.intensity = 1.65f;
                l.color = new Color(1.0f, 0.97f, 0.92f);
                l.shadows = LightShadows.None;
            }
        }

        private static void BuildPodiumAndFrontWall(Transform root, VrMeshLib g, VrMatSet m)
        {
            var front = new GameObject("PodiumAndFront").transform;
            front.SetParent(root, false);

            // Beveled wooden podium with brass nosing strip
            AddBevel("TeacherPodium", front, new Vector3(0f, 0.09f, 4.35f), new Vector3(8.6f, 0.18f, 1.70f), g.BevelBox, m.OakWood, true, true);
            AddBevel("PodiumNosing", front, new Vector3(0f, 0.175f, 3.50f), new Vector3(8.62f, 0.022f, 0.04f), g.BevelBox, m.Brass, false, false);

            // Museum-grade brushed-aluminum framed Posters (using crisp textbook circuit diagrams!)
            AddFramedCircuitPoster(front, "VR_Poster_25_1", new Vector3(-3.75f, 2.02f, 5.14f), g, m.Poster1, m, "HÌNH 25.1 · SƠ ĐỒ ĐO CƯỜNG ĐỘ DÒNG ĐIỆN");
            AddFramedCircuitPoster(front, "VR_Poster_25_2", new Vector3(3.75f, 2.02f, 5.14f), g, m.Poster2, m, "HÌNH 25.2 · SƠ ĐỒ ĐO HIỆU ĐIỆN THẾ");

            // REAL Working 3D Circular Analog Wall Clock (Lathe bezel + round dial + 3 live hands!)
            BuildWorkingWallClock(front, new Vector3(0f, 3.00f, 5.14f), g, m);

            // Authentic School Intercom Wall Speaker (top-left front wall — natural audio source for class chime)
            BuildIntercomSpeaker(front, new Vector3(-5.15f, 2.98f, 5.12f), g, m);

            // Detailed Beveled Teacher Desk
            var desk = new GameObject("TeacherDesk").transform;
            desk.SetParent(front, false);
            desk.position = new Vector3(2.45f, 0.18f, 4.15f);
            AddBevel("Top", desk, new Vector3(0f, 0.76f, 0f), new Vector3(1.56f, 0.048f, 0.76f), g.BevelBox, m.OakWood, true, true);
            AddBevel("DeskMat", desk, new Vector3(-0.18f, 0.788f, -0.02f), new Vector3(0.76f, 0.008f, 0.46f), g.BevelBox, m.DarkMetal, false, false);
            AddBevel("ModestyPanel", desk, new Vector3(0f, 0.44f, -0.33f), new Vector3(1.42f, 0.56f, 0.03f), g.BevelBox, m.WalnutWood, true, true);
            AddCylinder("LeftLegF", desk, new Vector3(-0.70f, 0.37f, -0.30f), new Vector3(0.042f, 0.37f, 0.042f), m.Chrome, false, true);
            AddCylinder("LeftLegB", desk, new Vector3(-0.70f, 0.37f, 0.30f), new Vector3(0.042f, 0.37f, 0.042f), m.Chrome, false, true);
            AddBevel("DrawerUnit", desk, new Vector3(0.48f, 0.37f, 0.01f), new Vector3(0.48f, 0.70f, 0.66f), g.BevelBox, m.WalnutWood, true, true);
            for (int d = 0; d < 3; d++)
            {
                float dy = 0.16f + d * 0.21f;
                AddBevel($"DrawerFace_{d}", desk, new Vector3(0.48f, dy, -0.33f), new Vector3(0.43f, 0.18f, 0.022f), g.BevelBox, m.OakWood, false, false);
                AddBevel($"DrawerPull_{d}", desk, new Vector3(0.48f, dy, -0.352f), new Vector3(0.11f, 0.018f, 0.022f), g.BevelBox, m.Brass, false, false);
            }
            BuildErgonomicChair(front, "TeacherChair", new Vector3(2.35f, 0.185f, 4.74f), Quaternion.Euler(0f, 180f, 0f), g, m);
        }

        private static void BuildWorkingWallClock(Transform parent, Vector3 pos, VrMeshLib g, VrMatSet m)
        {
            var clock = new GameObject("VR_WorkingWallClock").transform;
            clock.SetParent(parent, false);
            clock.position = pos;

            // Smooth 40-segment turned walnut circular bezel facing -Z
            GameObject bezel = AddCustomMesh("ClockBezel", clock, g.ClockBezel, Vector3.zero, Quaternion.Euler(-90f, 0f, 0f), Vector3.one, m.WalnutWood, false, true);
            // Circular ivory dial disc (NO square quad!)
            AddCustomMesh("ClockDialDisc", clock, g.ClockDisc, new Vector3(0f, 0f, -0.008f), Quaternion.identity, Vector3.one, m.ClockDial, false, false);

            // Subtle domed glass cover
            GameObject glass = AddCustomMesh("ClockGlass", clock, g.ClockDisc, new Vector3(0f, 0f, -0.026f), Quaternion.identity, Vector3.one * 1.01f, m.Glass, false, false);
            glass.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;

            // 3 real 3D animated clock hands pivoting cleanly from center
            var hPivot = new GameObject("HourHandPivot").transform;
            hPivot.SetParent(clock, false);
            hPivot.localPosition = new Vector3(0f, 0f, -0.013f);
            AddBevel("HourBlade", hPivot, new Vector3(0f, 0.052f, 0f), new Vector3(0.016f, 0.115f, 0.005f), g.BevelBox, m.DarkMetal, false, false);

            var mPivot = new GameObject("MinuteHandPivot").transform;
            mPivot.SetParent(clock, false);
            mPivot.localPosition = new Vector3(0f, 0f, -0.017f);
            AddBevel("MinBlade", mPivot, new Vector3(0f, 0.074f, 0f), new Vector3(0.011f, 0.162f, 0.005f), g.BevelBox, m.DarkMetal, false, false);

            var sPivot = new GameObject("SecondHandPivot").transform;
            sPivot.SetParent(clock, false);
            sPivot.localPosition = new Vector3(0f, 0f, -0.021f);
            AddBox("SecBlade", sPivot, new Vector3(0f, 0.070f, 0f), new Vector3(0.0045f, 0.175f, 0.003f), m.AccentRed, false, false);

            // Brass center pin
            GameObject cap = AddCylinder("CenterPin", clock, new Vector3(0f, 0f, -0.022f), new Vector3(0.022f, 0.008f, 0.022f), m.Brass, false, false);
            cap.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);

            var script = clock.gameObject.AddComponent<Bai25.VR.VRWallClock>();
            script.Configure(hPivot, mPivot, sPivot);
            EditorUtility.SetDirty(bezel);
        }

        private static void BuildIntercomSpeaker(Transform parent, Vector3 pos, VrMeshLib g, VrMatSet m)
        {
            var spk = new GameObject("SchoolIntercomSpeaker").transform;
            spk.SetParent(parent, false);
            spk.position = pos;
            AddBevel("Case", spk, Vector3.zero, new Vector3(0.36f, 0.24f, 0.11f), g.BevelBox, m.Trim, false, true);
            AddBevel("Grille", spk, new Vector3(0f, 0f, -0.056f), new Vector3(0.30f, 0.18f, 0.014f), g.BevelBox, m.DarkMetal, false, false);
            for (int i = -2; i <= 2; i++)
                AddBox($"Slot_{i}", spk, new Vector3(0f, i * 0.032f, -0.064f), new Vector3(0.26f, 0.007f, 0.006f), m.Chrome, false, false);
        }

        private static void BuildGlassLabCabinet(Transform root, string name, Vector3 pos, float yaw, VrMeshLib g, VrMatSet m)
        {
            var cab = new GameObject(name).transform;
            cab.SetParent(root, false);
            cab.SetPositionAndRotation(pos, Quaternion.Euler(0f, yaw, 0f));

            AddBevel("BackPanel", cab, new Vector3(0f, 1.09f, -0.26f), new Vector3(1.62f, 2.14f, 0.035f), g.BevelBox, m.WalnutWood, true, true);
            AddBevel("SideL", cab, new Vector3(-0.80f, 1.09f, 0f), new Vector3(0.048f, 2.16f, 0.56f), g.BevelBox, m.OakWood, true, true);
            AddBevel("SideR", cab, new Vector3(0.80f, 1.09f, 0f), new Vector3(0.048f, 2.16f, 0.56f), g.BevelBox, m.OakWood, true, true);
            AddBevel("CrownTop", cab, new Vector3(0f, 2.18f, 0.015f), new Vector3(1.72f, 0.075f, 0.62f), g.BevelBox, m.WalnutWood, true, true);
            AddBevel("BasePlinth", cab, new Vector3(0f, 0.05f, 0f), new Vector3(1.64f, 0.10f, 0.56f), g.BevelBox, m.WalnutWood, true, true);

            // Paneled lower wood doors
            AddBevel("LowerDoorL", cab, new Vector3(-0.39f, 0.48f, 0.27f), new Vector3(0.75f, 0.74f, 0.032f), g.BevelBox, m.OakWood, true, true);
            AddBevel("LowerDoorR", cab, new Vector3(0.39f, 0.48f, 0.27f), new Vector3(0.75f, 0.74f, 0.032f), g.BevelBox, m.OakWood, true, true);
            AddBevel("LowerInsetL", cab, new Vector3(-0.39f, 0.48f, 0.285f), new Vector3(0.58f, 0.54f, 0.014f), g.BevelBox, m.WalnutWood, false, false);
            AddBevel("LowerInsetR", cab, new Vector3(0.39f, 0.48f, 0.285f), new Vector3(0.58f, 0.54f, 0.014f), g.BevelBox, m.WalnutWood, false, false);
            AddBevel("HandleLowL", cab, new Vector3(-0.07f, 0.66f, 0.305f), new Vector3(0.02f, 0.14f, 0.028f), g.BevelBox, m.Brass, false, false);
            AddBevel("HandleLowR", cab, new Vector3(0.07f, 0.66f, 0.305f), new Vector3(0.02f, 0.14f, 0.028f), g.BevelBox, m.Brass, false, false);

            // 3 display shelves stocked with detailed Lathe lab glassware & books
            float[] shelfYs = { 0.88f, 1.32f, 1.74f };
            Material[] liqs = { m.LiqBlue, m.LiqAmber, m.LiqGreen };
            for (int s = 0; s < shelfYs.Length; s++)
            {
                float y = shelfYs[s];
                AddBevel($"Shelf_{s}", cab, new Vector3(0f, y, 0f), new Vector3(1.56f, 0.03f, 0.50f), g.BevelBox, m.OakWood, false, false);

                // Erlenmeyer flask with colored liquid inside
                AddCustomMesh($"Erlenmeyer_{s}", cab, g.Erlenmeyer, new Vector3(-0.52f + s * 0.10f, y + 0.015f, 0.02f), Quaternion.identity, Vector3.one, m.Glass, false, false);
                AddCustomMesh($"ErlenLiq_{s}", cab, g.Erlenmeyer, new Vector3(-0.52f + s * 0.10f, y + 0.018f, 0.02f), Quaternion.identity, new Vector3(0.84f, 0.36f, 0.84f), liqs[s], false, false);

                // Round boiling flask
                AddCustomMesh($"RoundFlask_{s}", cab, g.RoundFlask, new Vector3(-0.18f + s * 0.08f, y + 0.015f, -0.04f), Quaternion.identity, Vector3.one, m.Glass, false, false);
                AddCustomMesh($"RoundLiq_{s}", cab, g.RoundFlask, new Vector3(-0.18f + s * 0.08f, y + 0.020f, -0.04f), Quaternion.identity, new Vector3(0.84f, 0.42f, 0.84f), liqs[(s + 1) % 3], false, false);

                // Graduated beaker
                AddCustomMesh($"Beaker_{s}", cab, g.Beaker, new Vector3(0.18f, y + 0.015f, 0.04f), Quaternion.identity, Vector3.one, m.Glass, false, false);

                // Lab binder / textbook stack
                AddBevel($"LabBox_{s}", cab, new Vector3(0.52f, y + 0.085f, -0.02f), new Vector3(0.32f, 0.14f, 0.24f), g.BevelBox, s % 2 == 0 ? m.BlueBook : m.AccentRed, false, false);
            }

            // Framed transparent upper glass doors + brass pulls
            AddBox("GlassPaneL", cab, new Vector3(-0.39f, 1.50f, 0.27f), new Vector3(0.68f, 1.14f, 0.014f), m.Glass, true, false);
            AddBox("GlassPaneR", cab, new Vector3(0.39f, 1.50f, 0.27f), new Vector3(0.68f, 1.14f, 0.014f), m.Glass, true, false);
            AddBevel("StileMid", cab, new Vector3(0f, 1.50f, 0.275f), new Vector3(0.06f, 1.22f, 0.032f), g.BevelBox, m.WalnutWood, false, false);
            AddBevel("RailTop", cab, new Vector3(0f, 2.09f, 0.275f), new Vector3(1.56f, 0.055f, 0.032f), g.BevelBox, m.WalnutWood, false, false);
            AddBevel("RailBot", cab, new Vector3(0f, 0.90f, 0.275f), new Vector3(1.56f, 0.055f, 0.032f), g.BevelBox, m.WalnutWood, false, false);
            AddBevel("HandleUpL", cab, new Vector3(-0.07f, 1.32f, 0.305f), new Vector3(0.02f, 0.16f, 0.028f), g.BevelBox, m.Brass, false, false);
            AddBevel("HandleUpR", cab, new Vector3(0.07f, 1.32f, 0.305f), new Vector3(0.02f, 0.16f, 0.028f), g.BevelBox, m.Brass, false, false);
        }

        private static void BuildSideEquipmentTable(Transform root, Vector3 pos, VrMeshLib g, VrMatSet m)
        {
            var t = new GameObject("SideEquipmentTable").transform;
            t.SetParent(root, false);
            t.position = pos;
            AddBevel("Top", t, new Vector3(0f, 0.85f, 0f), new Vector3(0.88f, 0.045f, 2.10f), g.BevelBox, m.OakWood, true, true);
            AddBevel("Shelf", t, new Vector3(0f, 0.26f, 0f), new Vector3(0.76f, 0.032f, 1.94f), g.BevelBox, m.WalnutWood, true, false);
            Vector3[] legs = { new(-0.36f, 0.42f, -0.95f), new(0.36f, 0.42f, -0.95f), new(-0.36f, 0.42f, 0.95f), new(0.36f, 0.42f, 0.95f) };
            for (int i = 0; i < legs.Length; i++)
                AddCylinder($"Leg_{i}", t, legs[i], new Vector3(0.042f, 0.42f, 0.042f), m.Chrome, false, true);
        }

        private static void BuildStudentDesks(Transform root, VrMeshLib g, VrMatSet m)
        {
            var group = new GameObject("StudentDesks").transform;
            group.SetParent(root, false);
            Vector3[] positions = { new(-3.65f, 0f, -0.90f), new(3.65f, 0f, -0.90f), new(-3.65f, 0f, -3.15f), new(3.65f, 0f, -3.15f) };

            for (int i = 0; i < positions.Length; i++)
            {
                var d = new GameObject($"StudentDesk_{i + 1}").transform;
                d.SetParent(group, false);
                d.position = positions[i] + Vector3.up * 0.005f;
                AddBevel("Top", d, new Vector3(0f, 0.74f, 0f), new Vector3(1.52f, 0.042f, 0.66f), g.BevelBox, m.OakWood, false, true);
                AddBevel("BookShelf", d, new Vector3(0f, 0.58f, 0f), new Vector3(1.36f, 0.025f, 0.50f), g.BevelBox, m.WalnutWood, false, false);
                AddBevel("Modesty", d, new Vector3(0f, 0.52f, 0.29f), new Vector3(1.36f, 0.32f, 0.022f), g.BevelBox, m.OakWood, false, false);
                Vector3[] legs = { new(-0.68f, 0.365f, -0.25f), new(0.68f, 0.365f, -0.25f), new(-0.68f, 0.365f, 0.25f), new(0.68f, 0.365f, 0.25f) };
                for (int l = 0; l < 4; l++)
                    AddCylinder($"Leg_{l}", d, legs[l], new Vector3(0.034f, 0.365f, 0.034f), m.Chrome, false, true);

                var col = d.gameObject.AddComponent<BoxCollider>();
                col.center = new Vector3(0f, 0.382f, 0f);
                col.size = new Vector3(1.52f, 0.764f, 0.66f);
                d.gameObject.AddComponent<Bai25.VR.VRPhysicsGrabbable>()
                    .Configure($"Bàn học sinh {i + 1}", Bai25.VR.GrabWeightClass.Heavy, 14.5f, upright: true);

                BuildErgonomicChair(group, $"Chair_{i}_L", positions[i] + new Vector3(-0.36f, 0.005f, -0.56f), Quaternion.identity, g, m);
                BuildErgonomicChair(group, $"Chair_{i}_R", positions[i] + new Vector3(0.36f, 0.005f, -0.56f), Quaternion.identity, g, m);
            }
        }

        private static void BuildErgonomicChair(Transform parent, string name, Vector3 pos, Quaternion rot, VrMeshLib g, VrMatSet m)
        {
            var ch = new GameObject(name).transform;
            ch.SetParent(parent, false);
            ch.SetPositionAndRotation(pos, rot);
            AddBevel("Seat", ch, new Vector3(0f, 0.45f, 0f), new Vector3(0.43f, 0.036f, 0.42f), g.BevelBox, m.OakWood, false, true);
            AddCustomMesh("CurvedBack", ch, g.CurvedChairBack, new Vector3(0f, 0.74f, -0.175f), Quaternion.identity, Vector3.one, m.OakWood, false, true);
            AddCylinder("PostL", ch, new Vector3(-0.16f, 0.41f, -0.18f), new Vector3(0.022f, 0.39f, 0.022f), m.Chrome, false, false);
            AddCylinder("PostR", ch, new Vector3(0.16f, 0.41f, -0.18f), new Vector3(0.022f, 0.39f, 0.022f), m.Chrome, false, false);
            AddCylinder("LegFL", ch, new Vector3(-0.17f, 0.22f, 0.16f), new Vector3(0.022f, 0.22f, 0.022f), m.Chrome, false, false);
            AddCylinder("LegFR", ch, new Vector3(0.17f, 0.22f, 0.16f), new Vector3(0.022f, 0.22f, 0.022f), m.Chrome, false, false);

            var col = ch.gameObject.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, 0.44f, -0.01f);
            col.size = new Vector3(0.44f, 0.88f, 0.44f);
            ch.gameObject.AddComponent<Bai25.VR.VRPhysicsGrabbable>()
                .Configure(name.Contains("Teacher") ? "Ghế giáo viên" : "Ghế học sinh", Bai25.VR.GrabWeightClass.Medium, 3.8f, upright: true);
        }

        private static void BuildPottedPlant(Transform root, string name, Vector3 pos, VrMeshLib g, VrMatSet m)
        {
            var plant = new GameObject(name).transform;
            plant.SetParent(root, false);
            plant.position = pos;
            AddCustomMesh("Pot", plant, g.PlanterPot, Vector3.zero, Quaternion.identity, Vector3.one, m.Terracotta, true, true);
            AddCylinder("Soil", plant, new Vector3(0f, 0.31f, 0f), new Vector3(0.33f, 0.02f, 0.33f), m.Soil, false, false);
            for (int i = 0; i < 9; i++)
            {
                float yaw = i * 40f + (i % 2) * 14f;
                float pitch = i < 4 ? -32f : -12f;
                float scale = i < 4 ? 0.92f : 1.15f;
                AddCustomMesh($"Leaf_{i}", plant, g.Leaf, new Vector3(0f, 0.33f, 0f),
                    Quaternion.Euler(pitch, yaw, 0f), Vector3.one * scale, m.LeafGreen, false, true);
            }
        }

        private static void BuildBulletinBoard(Transform root, VrMeshLib g, VrMatSet m)
        {
            var b = new GameObject("BulletinBoard").transform;
            b.SetParent(root, false);
            b.position = new Vector3(3.55f, 1.80f, -5.16f);
            AddBevel("Frame", b, Vector3.zero, new Vector3(1.94f, 1.18f, 0.045f), g.BevelBox, m.WalnutWood, false, false);
            AddBox("Cork", b, new Vector3(0f, 0f, 0.024f), new Vector3(1.80f, 1.04f, 0.016f), m.DadoSlats, false, false);
            AddBevel("Note1", b, new Vector3(-0.46f, 0.14f, 0.038f), new Vector3(0.46f, 0.52f, 0.008f), g.BevelBox, m.PaperWhite, false, false);
            AddBevel("Note2", b, new Vector3(0.12f, -0.05f, 0.038f), new Vector3(0.50f, 0.56f, 0.008f), g.BevelBox, m.Trim, false, false);
            AddBevel("Note3", b, new Vector3(0.60f, 0.18f, 0.038f), new Vector3(0.32f, 0.36f, 0.008f), g.BevelBox, m.AccentRed, false, false);
        }

        private static void AddFramedCircuitPoster(Transform parent, string name, Vector3 pos, VrMeshLib g, Material artMat, VrMatSet m, string caption)
        {
            var frame = new GameObject(name).transform;
            frame.SetParent(parent, false);
            frame.position = pos;

            // Sleek brushed-aluminum museum frame + crisp white passe-partout + acrylic sheet
            AddBevel("OuterFrame", frame, new Vector3(0f, 0f, 0.015f), new Vector3(1.42f, 1.14f, 0.035f), g.BevelBox, m.Chrome, false, true);
            AddBox("MatBoard", frame, new Vector3(0f, 0f, -0.004f), new Vector3(1.34f, 1.06f, 0.01f), m.PaperWhite, false, false);

            GameObject quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            quad.name = "DiagramArt";
            quad.transform.SetParent(frame, false);
            quad.transform.localPosition = new Vector3(0f, 0.05f, -0.012f);
            quad.transform.localScale = new Vector3(1.22f, 0.88f, 1f);
            quad.GetComponent<Renderer>().sharedMaterial = artMat;
            quad.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            Object.DestroyImmediate(quad.GetComponent<Collider>());

            AddBevel("CaptionBar", frame, new Vector3(0f, -0.45f, -0.008f), new Vector3(1.28f, 0.12f, 0.012f), g.BevelBox, m.DarkMetal, false, false);
            CreateWorldText("Caption", frame, caption, new Vector3(0f, -0.45f, -0.017f), Quaternion.identity, 0.42f, 1.24f, 0.11f, Color.white);
        }

        private static void ConfigureVrLightingAndProbes()
        {
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.54f, 0.60f, 0.68f);
            RenderSettings.ambientEquatorColor = new Color(0.44f, 0.43f, 0.40f);
            RenderSettings.ambientGroundColor = new Color(0.24f, 0.22f, 0.19f);

            foreach (Light l in Object.FindObjectsByType<Light>(FindObjectsSortMode.None))
            {
                if (l.name.Contains("CeilingLight_Baked"))
                {
                    l.gameObject.SetActive(false);
                    continue;
                }
                if (l.type == LightType.Directional)
                {
                    l.intensity = 0.72f;
                    l.shadows = LightShadows.Soft;
                    l.shadowStrength = 0.78f;
                    EditorUtility.SetDirty(l);
                }
            }

            foreach (ReflectionProbe rp in Object.FindObjectsByType<ReflectionProbe>(FindObjectsSortMode.None))
            {
                rp.mode = ReflectionProbeMode.Realtime;
                rp.refreshMode = ReflectionProbeRefreshMode.OnAwake;
                rp.size = new Vector3(13.5f, 3.8f, 10.8f);
                rp.resolution = 256;
                EditorUtility.SetDirty(rp);
            }
        }

        internal static GameObject AddCustomMesh(string name, Transform parent, Mesh mesh, Vector3 localPos, Quaternion localRot, Vector3 scale, Material mat, bool addBoxCol, bool castShadow)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = localRot;
            go.transform.localScale = scale;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = castShadow ? ShadowCastingMode.On : ShadowCastingMode.Off;
            if (addBoxCol) go.AddComponent<BoxCollider>();
            return go;
        }

        internal static GameObject AddBevel(string name, Transform parent, Vector3 localPos, Vector3 scale, Mesh bevelUnit, Material mat, bool addCol, bool castShadow)
            => AddCustomMesh(name, parent, bevelUnit, localPos, Quaternion.identity, scale, mat, addCol, castShadow);

        internal static GameObject AddBox(string name, Transform parent, Vector3 localPos, Vector3 scale, Material mat, bool keepCol, bool castShadow)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = scale;
            var r = go.GetComponent<Renderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = castShadow ? ShadowCastingMode.On : ShadowCastingMode.Off;
            if (!keepCol) Object.DestroyImmediate(go.GetComponent<Collider>());
            return go;
        }

        internal static GameObject AddCylinder(string name, Transform parent, Vector3 localPos, Vector3 scale, Material mat, bool keepCol, bool castShadow)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = scale;
            var r = go.GetComponent<Renderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = castShadow ? ShadowCastingMode.On : ShadowCastingMode.Off;
            if (!keepCol) Object.DestroyImmediate(go.GetComponent<Collider>());
            return go;
        }

        internal static TMP_Text CreateWorldText(string name, Transform parent, string text, Vector3 localPos, Quaternion localRot,
            float size, float w, float h, Color color)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = localRot;
            var tmp = go.AddComponent<TextMeshPro>();
            tmp.text = text;
            tmp.fontSize = size;
            tmp.fontStyle = FontStyles.Bold;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = color;
            tmp.rectTransform.sizeDelta = new Vector2(w, h);
            if (TMP_Settings.instance != null && TMP_Settings.defaultFontAsset != null)
                tmp.font = TMP_Settings.defaultFontAsset;
            return tmp;
        }

        internal static Material MakePbr(string name, Shader shader, Color color, float metallic, float smoothness,
            Texture2D mainTex = null, Vector2? tiling = null, Texture2D normalMap = null, float bumpScale = 0.25f)
        {
            string path = $"{MatDir}/{name}.mat";
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path) ?? new Material(shader);
            mat.shader = shader;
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
            if (string.IsNullOrEmpty(AssetDatabase.GetAssetPath(mat))) AssetDatabase.CreateAsset(mat, path);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Material MakeEmissive(string name, Shader shader, Color color, Color emission)
        {
            Material mat = MakePbr(name, shader, color, 0f, 0.25f);
            mat.SetColor("_EmissionColor", emission);
            mat.EnableKeyword("_EMISSION");
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Material MakeTransparent(string name, Shader shader, Color color, float smoothness)
        {
            Material mat = MakePbr(name, shader, color, 0f, smoothness);
            if (mat.HasProperty("_Surface")) mat.SetFloat("_Surface", 1f);
            mat.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
            mat.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
            mat.SetInt("_ZWrite", 0);
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.renderQueue = (int)RenderQueue.Transparent;
            EditorUtility.SetDirty(mat);
            return mat;
        }
    }
}
