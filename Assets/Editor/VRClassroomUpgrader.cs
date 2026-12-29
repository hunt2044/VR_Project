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
            GameObject oldRoom = GameObject.Find("Room");
            if (oldRoom != null) oldRoom.SetActive(false);

            GameObject oldUpgraded = GameObject.Find(RootName);
            if (oldUpgraded != null) Object.DestroyImmediate(oldUpgraded);

            var root = new GameObject(RootName).transform;
            var mats = LoadOrBuildMaterials();

            BuildRoomShell(root, mats);
            BuildCeilingLighting(root, mats);
            BuildPodiumAndTeacherDesk(root, mats);
            BuildGlassCabinet(root, "VR_Cabinet_West", new Vector3(-5.95f, 0f, 3.65f), 90f, mats);
            BuildGlassCabinet(root, "VR_Cabinet_East", new Vector3(5.95f, 0f, 3.65f), -90f, mats);
            BuildSideEquipmentTable(root, new Vector3(5.55f, 0f, 0.10f), mats);
            BuildStudentDesks(root, mats);
            BuildBulletinBoard(root, mats);

            VRClassroomPropsBuilder.BuildAllInteractiveProps(root, mats);
            AdjustVrSceneLighting();
        }

        internal sealed class VrMatSet
        {
            public Material Floor, Wall, DadoWood, Trim, Ceiling, Glass, WindowSky;
            public Material Wood, DarkWood, Metal, Brass, AccentRed, BlueBook, ChalkGreen;
            public Material TubeGlow, PlasticWhite, Poster1, Poster2, ClockFace, CoverCloth;
        }

        private static VrMatSet LoadOrBuildMaterials()
        {
            Shader lit = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            return new VrMatSet
            {
                Floor = LoadOrMake("Mat_Floor", lit, new Color(0.76f, 0.74f, 0.70f), 0f, 0.30f),
                Wall = LoadOrMake("Mat_Wall", lit, new Color(0.88f, 0.91f, 0.93f), 0f, 0.14f),
                DadoWood = MakeVrMat("Mat_VR_DadoWood", lit, new Color(0.68f, 0.56f, 0.42f), 0f, 0.32f),
                Trim = LoadOrMake("Mat_WallTrim", lit, new Color(0.95f, 0.94f, 0.90f), 0f, 0.25f),
                Ceiling = LoadOrMake("Mat_Ceiling", lit, new Color(0.96f, 0.96f, 0.97f), 0f, 0.10f),
                Glass = LoadOrMake("Mat_Glass", lit, new Color(0.75f, 0.88f, 0.96f, 0.25f), 0f, 0.92f),
                WindowSky = LoadOrMake("Mat_WindowSky", lit, new Color(0.78f, 0.89f, 1f), 0f, 0.4f),
                Wood = LoadOrMake("Mat_Wood", lit, new Color(0.54f, 0.36f, 0.22f), 0f, 0.38f),
                DarkWood = MakeVrMat("Mat_VR_DarkWood", lit, new Color(0.32f, 0.20f, 0.12f), 0.04f, 0.42f),
                Metal = LoadOrMake("Mat_Metal", lit, new Color(0.30f, 0.33f, 0.38f), 0.80f, 0.68f),
                Brass = LoadOrMake("Mat_Brass", lit, new Color(0.84f, 0.66f, 0.24f), 0.90f, 0.78f),
                AccentRed = LoadOrMake("Mat_AccentRed", lit, new Color(0.78f, 0.20f, 0.18f), 0.10f, 0.50f),
                BlueBook = LoadOrMake("Mat_BookBlue", lit, new Color(0.18f, 0.36f, 0.62f), 0f, 0.34f),
                ChalkGreen = LoadOrMake("Mat_Blackboard", lit, new Color(0.08f, 0.22f, 0.14f), 0f, 0.18f),
                TubeGlow = MakeEmissiveVrMat("Mat_VR_CeilingTube", lit, Color.white, new Color(1f, 0.98f, 0.92f) * 1.5f),
                PlasticWhite = MakeVrMat("Mat_VR_PlasticWhite", lit, new Color(0.93f, 0.94f, 0.95f), 0f, 0.45f),
                Poster1 = LoadOrMake("Mat_Poster_25_1", lit, Color.white, 0f, 0.18f),
                Poster2 = LoadOrMake("Mat_Poster_25_2", lit, Color.white, 0f, 0.18f),
                ClockFace = LoadOrMake("Mat_ClockFace", lit, Color.white, 0f, 0.22f),
                CoverCloth = MakeTransparentVrMat("Mat_VR_BenchCover", lit, new Color(0.24f, 0.42f, 0.56f, 0.42f))
            };
        }

        private static void BuildRoomShell(Transform root, VrMatSet m)
        {
            var arch = new GameObject("Architecture").transform;
            arch.SetParent(root, false);

            // Wider classroom: 13.0 m (X: -6.5..6.5) x 10.4 m (Z: -5.2..5.2) x 3.5 m high
            AddBox("VR_Floor", arch, new Vector3(0f, -0.10f, 0f), new Vector3(13.2f, 0.20f, 10.6f), m.Floor, true, false);
            AddBox("VR_Ceiling", arch, new Vector3(0f, 3.60f, 0f), new Vector3(13.2f, 0.20f, 10.6f), m.Ceiling, true, false);

            // North wall (front) + wainscotting + baseboard + crown molding
            AddBox("Wall_North", arch, new Vector3(0f, 1.75f, 5.30f), new Vector3(13.2f, 3.50f, 0.20f), m.Wall, true, false);
            AddBox("Dado_North", arch, new Vector3(0f, 0.52f, 5.18f), new Vector3(13.0f, 1.04f, 0.03f), m.DadoWood, false, false);
            AddBox("DadoRail_North", arch, new Vector3(0f, 1.05f, 5.16f), new Vector3(13.0f, 0.05f, 0.06f), m.DarkWood, false, false);
            AddBox("Crown_North", arch, new Vector3(0f, 3.45f, 5.17f), new Vector3(13.0f, 0.09f, 0.06f), m.Trim, false, false);

            // South wall with framed classroom door + glass transom
            AddBox("Wall_South_L", arch, new Vector3(-3.65f, 1.75f, -5.30f), new Vector3(5.90f, 3.50f, 0.20f), m.Wall, true, false);
            AddBox("Wall_South_R", arch, new Vector3(3.65f, 1.75f, -5.30f), new Vector3(5.90f, 3.50f, 0.20f), m.Wall, true, false);
            AddBox("Wall_South_Top", arch, new Vector3(0f, 3.00f, -5.30f), new Vector3(1.40f, 1.00f, 0.20f), m.Wall, true, false);
            AddBox("Door_FrameL", arch, new Vector3(-0.72f, 1.25f, -5.18f), new Vector3(0.10f, 2.50f, 0.12f), m.DarkWood, false, false);
            AddBox("Door_FrameR", arch, new Vector3(0.72f, 1.25f, -5.18f), new Vector3(0.10f, 2.50f, 0.12f), m.DarkWood, false, false);
            AddBox("Door_FrameTop", arch, new Vector3(0f, 2.52f, -5.18f), new Vector3(1.54f, 0.10f, 0.12f), m.DarkWood, false, false);
            AddBox("Door_Leaf", arch, new Vector3(0f, 1.12f, -5.22f), new Vector3(1.32f, 2.24f, 0.06f), m.Wood, true, false);
            AddBox("Door_InsetUpper", arch, new Vector3(0f, 1.62f, -5.18f), new Vector3(0.92f, 0.78f, 0.02f), m.Glass, false, false);
            AddBox("Door_InsetLower", arch, new Vector3(0f, 0.58f, -5.18f), new Vector3(0.92f, 0.72f, 0.025f), m.DarkWood, false, false);
            AddBox("Door_Handle", arch, new Vector3(0.48f, 1.06f, -5.15f), new Vector3(0.15f, 0.035f, 0.07f), m.Brass, false, false);
            CreateWorldText("Door_Plaque", arch, "PHÒNG THỰC HÀNH VẬT LÍ · BÀI 25",
                new Vector3(0f, 2.74f, -5.17f), Quaternion.Euler(0f, 180f, 0f), 0.78f, 2.6f, 0.24f, new Color(0.18f, 0.28f, 0.22f));

            // West & East walls with 2 tall framed windows each
            BuildSideWallWithWindows(arch, "West", -6.60f, m);
            BuildSideWallWithWindows(arch, "East", 6.60f, m);
        }

        private static void BuildSideWallWithWindows(Transform parent, string side, float xWall, VrMatSet m)
        {
            float inward = xWall < 0f ? 0.14f : -0.14f;
            float xIn = xWall + inward;
            AddBox($"Wall_{side}_Low", parent, new Vector3(xWall, 0.52f, 0f), new Vector3(0.20f, 1.04f, 10.6f), m.Wall, true, false);
            AddBox($"Wall_{side}_High", parent, new Vector3(xWall, 3.03f, 0f), new Vector3(0.20f, 0.94f, 10.6f), m.Wall, true, false);
            AddBox($"Wall_{side}_PierS", parent, new Vector3(xWall, 1.80f, -4.05f), new Vector3(0.20f, 1.54f, 2.50f), m.Wall, true, false);
            AddBox($"Wall_{side}_PierMid", parent, new Vector3(xWall, 1.80f, 0f), new Vector3(0.20f, 1.54f, 1.20f), m.Wall, true, false);
            AddBox($"Wall_{side}_PierN", parent, new Vector3(xWall, 1.80f, 4.05f), new Vector3(0.20f, 1.54f, 2.50f), m.Wall, true, false);
            AddBox($"Dado_{side}", parent, new Vector3(xIn, 0.52f, 0f), new Vector3(0.03f, 1.04f, 10.4f), m.DadoWood, false, false);
            AddBox($"Crown_{side}", parent, new Vector3(xIn, 3.45f, 0f), new Vector3(0.06f, 0.09f, 10.4f), m.Trim, false, false);

            float[] winZs = { -1.70f, 1.70f };
            for (int i = 0; i < winZs.Length; i++)
            {
                float z = winZs[i];
                AddBox($"Win_{side}_{i}_Sky", parent, new Vector3(xWall, 1.80f, z), new Vector3(0.03f, 1.50f, 2.20f), m.WindowSky, true, false);
                AddBox($"Win_{side}_{i}_Sill", parent, new Vector3(xIn, 1.04f, z), new Vector3(0.18f, 0.05f, 2.30f), m.Trim, false, false);
                AddBox($"Win_{side}_{i}_Top", parent, new Vector3(xIn, 2.56f, z), new Vector3(0.10f, 0.06f, 2.30f), m.Trim, false, false);
                AddBox($"Win_{side}_{i}_MulV", parent, new Vector3(xIn, 1.80f, z), new Vector3(0.06f, 1.50f, 0.05f), m.Trim, false, false);
                AddBox($"Win_{side}_{i}_MulH", parent, new Vector3(xIn, 1.80f, z), new Vector3(0.06f, 0.05f, 2.20f), m.Trim, false, false);
            }
        }

        private static void BuildCeilingLighting(Transform root, VrMatSet m)
        {
            var lightsRoot = new GameObject("VR_CeilingLighting").transform;
            lightsRoot.SetParent(root, false);

            Vector3[] tubePositions =
            {
                new Vector3(-3.2f, 3.44f, 1.6f),
                new Vector3(3.2f, 3.44f, 1.6f),
                new Vector3(-3.2f, 3.44f, -2.0f),
                new Vector3(3.2f, 3.44f, -2.0f)
            };
            for (int i = 0; i < tubePositions.Length; i++)
            {
                Vector3 p = tubePositions[i];
                AddBox($"VR_TubeHousing_{i + 1}", lightsRoot, p + Vector3.up * 0.03f, new Vector3(1.65f, 0.05f, 0.34f), m.Metal, false, false);
                AddBox($"VR_CeilingTube_{i + 1}", lightsRoot, p, new Vector3(1.54f, 0.03f, 0.24f), m.TubeGlow, false, false);
            }

            Vector3[] ptPositions =
            {
                new Vector3(-3.0f, 3.22f, 1.5f),
                new Vector3(3.0f, 3.22f, 1.5f),
                new Vector3(0f, 3.22f, -2.2f)
            };
            for (int i = 0; i < ptPositions.Length; i++)
            {
                var lGo = new GameObject($"VR_CeilingLight_{i + 1}");
                lGo.transform.SetParent(lightsRoot, false);
                lGo.transform.position = ptPositions[i];
                Light l = lGo.AddComponent<Light>();
                l.type = LightType.Point;
                l.lightmapBakeType = LightmapBakeType.Realtime;
                l.range = 12f;
                l.intensity = 1.25f;
                l.color = new Color(1.0f, 0.97f, 0.91f);
                l.shadows = LightShadows.None;
            }
        }

        private static void BuildPodiumAndTeacherDesk(Transform root, VrMatSet m)
        {
            var front = new GameObject("PodiumAndFront").transform;
            front.SetParent(root, false);

            // Raised wooden teacher podium + step trim
            AddBox("TeacherPodium", front, new Vector3(0f, 0.09f, 4.35f), new Vector3(8.6f, 0.18f, 1.70f), m.Wood, true, true);
            AddBox("PodiumEdge", front, new Vector3(0f, 0.17f, 3.49f), new Vector3(8.64f, 0.03f, 0.05f), m.DarkWood, false, false);

            // Framed Posters 25.1 & 25.2 + Wall Clock
            AddFramedPoster(front, "VR_Poster_25_1", new Vector3(-3.75f, 2.04f, 5.15f), m.Poster1, m.DarkWood, "HÌNH 25.1 · ĐO DÒNG ĐIỆN (I)");
            AddFramedPoster(front, "VR_Poster_25_2", new Vector3(3.75f, 2.04f, 5.15f), m.Poster2, m.DarkWood, "HÌNH 25.2 · ĐO HIỆU ĐIỆN THẾ (U)");
            AddWallClock(front, new Vector3(0f, 3.00f, 5.14f), m);

            // Detailed Teacher Desk on right side of podium
            var desk = new GameObject("TeacherDesk").transform;
            desk.SetParent(front, false);
            desk.position = new Vector3(2.45f, 0.18f, 4.15f);
            AddBox("Top", desk, new Vector3(0f, 0.76f, 0f), new Vector3(1.50f, 0.045f, 0.74f), m.Wood, true, true);
            AddBox("Trim", desk, new Vector3(0f, 0.76f, -0.375f), new Vector3(1.52f, 0.04f, 0.02f), m.DarkWood, false, false);
            AddBox("ModestyPanel", desk, new Vector3(0f, 0.44f, -0.32f), new Vector3(1.40f, 0.56f, 0.03f), m.DadoWood, true, true);
            AddBox("LeftLegF", desk, new Vector3(-0.68f, 0.37f, -0.30f), new Vector3(0.05f, 0.74f, 0.05f), m.Metal, false, true);
            AddBox("LeftLegB", desk, new Vector3(-0.68f, 0.37f, 0.30f), new Vector3(0.05f, 0.74f, 0.05f), m.Metal, false, true);
            AddBox("DrawerUnit", desk, new Vector3(0.46f, 0.37f, 0.02f), new Vector3(0.46f, 0.70f, 0.64f), m.Wood, true, true);
            for (int d = 0; d < 3; d++)
            {
                float dy = 0.16f + d * 0.21f;
                AddBox($"DrawerFace_{d}", desk, new Vector3(0.46f, dy, -0.31f), new Vector3(0.42f, 0.18f, 0.02f), m.DadoWood, false, false);
                AddBox($"DrawerPull_{d}", desk, new Vector3(0.46f, dy, -0.33f), new Vector3(0.11f, 0.02f, 0.02f), m.Brass, false, false);
            }
            BuildDetailedChair(front, "TeacherChair", new Vector3(2.35f, 0.18f, 4.72f), Quaternion.Euler(0f, 180f, 0f), m);
        }

        private static void BuildGlassCabinet(Transform root, string name, Vector3 pos, float yaw, VrMatSet m)
        {
            var cab = new GameObject(name).transform;
            cab.SetParent(root, false);
            cab.SetPositionAndRotation(pos, Quaternion.Euler(0f, yaw, 0f));

            // Carcass (width 1.60, height 2.16, depth 0.54)
            AddBox("BackPanel", cab, new Vector3(0f, 1.08f, -0.25f), new Vector3(1.56f, 2.12f, 0.03f), m.DarkWood, true, true);
            AddBox("SideL", cab, new Vector3(-0.78f, 1.08f, 0f), new Vector3(0.04f, 2.16f, 0.54f), m.Wood, true, true);
            AddBox("SideR", cab, new Vector3(0.78f, 1.08f, 0f), new Vector3(0.04f, 2.16f, 0.54f), m.Wood, true, true);
            AddBox("TopCrown", cab, new Vector3(0f, 2.16f, 0.01f), new Vector3(1.66f, 0.06f, 0.58f), m.DarkWood, true, true);
            AddBox("BasePlinth", cab, new Vector3(0f, 0.05f, 0f), new Vector3(1.60f, 0.10f, 0.54f), m.DarkWood, true, true);

            // Lower wooden doors + brass handles
            AddBox("LowerDoorL", cab, new Vector3(-0.38f, 0.48f, 0.26f), new Vector3(0.73f, 0.74f, 0.03f), m.Wood, true, true);
            AddBox("LowerDoorR", cab, new Vector3(0.38f, 0.48f, 0.26f), new Vector3(0.73f, 0.74f, 0.03f), m.Wood, true, true);
            AddBox("HandleLowL", cab, new Vector3(-0.07f, 0.66f, 0.29f), new Vector3(0.02f, 0.14f, 0.03f), m.Brass, false, false);
            AddBox("HandleLowR", cab, new Vector3(0.07f, 0.66f, 0.29f), new Vector3(0.02f, 0.14f, 0.03f), m.Brass, false, false);

            // 3 interior shelves + lab apparatus inside
            float[] shelfYs = { 0.88f, 1.32f, 1.74f };
            for (int s = 0; s < shelfYs.Length; s++)
            {
                AddBox($"Shelf_{s}", cab, new Vector3(0f, shelfYs[s], 0f), new Vector3(1.52f, 0.03f, 0.48f), m.DadoWood, false, false);
                AddBox($"BoxItem_{s}", cab, new Vector3(-0.42f + s * 0.24f, shelfYs[s] + 0.10f, -0.02f),
                    new Vector3(0.28f, 0.16f, 0.22f), s % 2 == 0 ? m.BlueBook : m.AccentRed, false, false);
                AddCylinder($"Flask_{s}", cab, new Vector3(0.36f - s * 0.12f, shelfYs[s] + 0.11f, 0.02f),
                    new Vector3(0.09f, 0.10f, 0.09f), m.Glass, false, false);
            }

            // Upper glass doors with wood stile frame
            AddBox("GlassPaneL", cab, new Vector3(-0.38f, 1.50f, 0.26f), new Vector3(0.68f, 1.14f, 0.015f), m.Glass, true, false);
            AddBox("GlassPaneR", cab, new Vector3(0.38f, 1.50f, 0.26f), new Vector3(0.68f, 1.14f, 0.015f), m.Glass, true, false);
            AddBox("DoorMidStile", cab, new Vector3(0f, 1.50f, 0.265f), new Vector3(0.06f, 1.20f, 0.03f), m.DarkWood, false, false);
            AddBox("HandleUpL", cab, new Vector3(-0.07f, 1.30f, 0.29f), new Vector3(0.02f, 0.16f, 0.03f), m.Brass, false, false);
            AddBox("HandleUpR", cab, new Vector3(0.07f, 1.30f, 0.29f), new Vector3(0.02f, 0.16f, 0.03f), m.Brass, false, false);
        }

        private static void BuildSideEquipmentTable(Transform root, Vector3 pos, VrMatSet m)
        {
            var t = new GameObject("SideEquipmentTable").transform;
            t.SetParent(root, false);
            t.position = pos;
            AddBox("Top", t, new Vector3(0f, 0.85f, 0f), new Vector3(0.86f, 0.04f, 2.05f), m.Wood, true, true);
            AddBox("Shelf", t, new Vector3(0f, 0.26f, 0f), new Vector3(0.76f, 0.03f, 1.92f), m.DadoWood, true, false);
            Vector3[] legs = { new(-0.36f, 0.42f, -0.94f), new(0.36f, 0.42f, -0.94f), new(-0.36f, 0.42f, 0.94f), new(0.36f, 0.42f, 0.94f) };
            for (int i = 0; i < legs.Length; i++)
                AddBox($"Leg_{i}", t, legs[i], new Vector3(0.05f, 0.84f, 0.05f), m.Metal, false, true);
        }

        private static void BuildStudentDesks(Transform root, VrMatSet m)
        {
            var group = new GameObject("StudentDesks").transform;
            group.SetParent(root, false);

            Vector3[] positions =
            {
                new Vector3(-3.65f, 0f, -0.90f),
                new Vector3(3.65f, 0f, -0.90f),
                new Vector3(-3.65f, 0f, -3.15f),
                new Vector3(3.65f, 0f, -3.15f)
            };

            for (int i = 0; i < positions.Length; i++)
            {
                var d = new GameObject($"StudentDesk_{i + 1}").transform;
                d.SetParent(group, false);
                d.position = positions[i];
                AddBox("Top", d, new Vector3(0f, 0.74f, 0f), new Vector3(1.50f, 0.04f, 0.64f), m.Wood, true, true);
                AddBox("BookShelf", d, new Vector3(0f, 0.58f, 0f), new Vector3(1.36f, 0.025f, 0.50f), m.DadoWood, false, false);
                AddBox("SideFrameL", d, new Vector3(-0.68f, 0.37f, 0f), new Vector3(0.04f, 0.72f, 0.54f), m.Metal, true, true);
                AddBox("SideFrameR", d, new Vector3(0.68f, 0.37f, 0f), new Vector3(0.04f, 0.72f, 0.54f), m.Metal, true, true);
                BuildDetailedChair(group, $"Chair_{i}_L", positions[i] + new Vector3(-0.36f, 0f, -0.54f), Quaternion.identity, m);
                BuildDetailedChair(group, $"Chair_{i}_R", positions[i] + new Vector3(0.36f, 0f, -0.54f), Quaternion.identity, m);
            }
        }

        private static void BuildDetailedChair(Transform parent, string name, Vector3 pos, Quaternion rot, VrMatSet m)
        {
            var ch = new GameObject(name).transform;
            ch.SetParent(parent, false);
            ch.SetPositionAndRotation(pos, rot);
            AddBox("Seat", ch, new Vector3(0f, 0.45f, 0f), new Vector3(0.42f, 0.035f, 0.42f), m.DadoWood, true, true);
            AddBox("Back", ch, new Vector3(0f, 0.74f, -0.19f), new Vector3(0.40f, 0.24f, 0.03f), m.DadoWood, false, true);
            AddBox("PostL", ch, new Vector3(-0.17f, 0.44f, -0.18f), new Vector3(0.025f, 0.68f, 0.025f), m.Metal, false, false);
            AddBox("PostR", ch, new Vector3(0.17f, 0.44f, -0.18f), new Vector3(0.025f, 0.68f, 0.025f), m.Metal, false, false);
            AddBox("LegFL", ch, new Vector3(-0.17f, 0.22f, 0.17f), new Vector3(0.025f, 0.44f, 0.025f), m.Metal, false, false);
            AddBox("LegFR", ch, new Vector3(0.17f, 0.22f, 0.17f), new Vector3(0.025f, 0.44f, 0.025f), m.Metal, false, false);
        }

        private static void BuildBulletinBoard(Transform root, VrMatSet m)
        {
            var b = new GameObject("BulletinBoard").transform;
            b.SetParent(root, false);
            b.position = new Vector3(3.55f, 1.78f, -5.16f);
            AddBox("Frame", b, Vector3.zero, new Vector3(1.90f, 1.15f, 0.04f), m.DarkWood, false, false);
            AddBox("Cork", b, new Vector3(0f, 0f, 0.02f), new Vector3(1.78f, 1.02f, 0.02f), m.DadoWood, false, false);
            AddBox("Note1", b, new Vector3(-0.45f, 0.15f, 0.035f), new Vector3(0.46f, 0.52f, 0.01f), m.PlasticWhite, false, false);
            AddBox("Note2", b, new Vector3(0.12f, -0.04f, 0.035f), new Vector3(0.50f, 0.56f, 0.01f), m.Trim, false, false);
            AddBox("Note3", b, new Vector3(0.60f, 0.18f, 0.035f), new Vector3(0.32f, 0.36f, 0.01f), m.AccentRed, false, false);
        }

        private static void AddFramedPoster(Transform parent, string name, Vector3 pos, Material artMat, Material frameMat, string caption)
        {
            AddBox($"{name}_Frame", parent, pos, new Vector3(1.22f, 0.94f, 0.03f), frameMat, false, false);
            GameObject quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            quad.name = $"{name}_Art";
            quad.transform.SetParent(parent, false);
            quad.transform.position = pos + new Vector3(0f, 0.03f, -0.02f);
            quad.transform.localScale = new Vector3(1.12f, 0.74f, 1f);
            quad.GetComponent<Renderer>().sharedMaterial = artMat;
            quad.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            Object.DestroyImmediate(quad.GetComponent<Collider>());
            CreateWorldText($"{name}_Cap", parent, caption, pos + new Vector3(0f, -0.39f, -0.022f), Quaternion.identity, 0.54f, 1.16f, 0.14f, Color.white);
        }

        private static void AddWallClock(Transform parent, Vector3 pos, VrMatSet m)
        {
            GameObject rim = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            rim.name = "VR_WallClock";
            rim.transform.SetParent(parent, false);
            rim.transform.position = pos;
            rim.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            rim.transform.localScale = new Vector3(0.48f, 0.028f, 0.48f);
            rim.GetComponent<Renderer>().sharedMaterial = m.DarkWood;
            Object.DestroyImmediate(rim.GetComponent<Collider>());

            GameObject face = GameObject.CreatePrimitive(PrimitiveType.Quad);
            face.name = "VR_WallClockFace";
            face.transform.SetParent(parent, false);
            face.transform.position = pos + new Vector3(0f, 0f, -0.032f);
            face.transform.localScale = new Vector3(0.42f, 0.42f, 1f);
            face.GetComponent<Renderer>().sharedMaterial = m.ClockFace;
            Object.DestroyImmediate(face.GetComponent<Collider>());
        }

        private static void AdjustVrSceneLighting()
        {
            foreach (Light l in Object.FindObjectsByType<Light>(FindObjectsSortMode.None))
            {
                if (l.type == LightType.Directional)
                {
                    l.intensity = 0.75f;
                    EditorUtility.SetDirty(l);
                }
            }
        }

        internal static GameObject AddBox(string name, Transform parent, Vector3 localPos, Vector3 scale, Material mat, bool keepCollider, bool castShadow)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = scale;
            var r = go.GetComponent<Renderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = castShadow ? ShadowCastingMode.On : ShadowCastingMode.Off;
            if (!keepCollider) Object.DestroyImmediate(go.GetComponent<Collider>());
            return go;
        }

        internal static GameObject AddCylinder(string name, Transform parent, Vector3 localPos, Vector3 scale, Material mat, bool keepCollider, bool castShadow)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = scale;
            var r = go.GetComponent<Renderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = castShadow ? ShadowCastingMode.On : ShadowCastingMode.Off;
            if (!keepCollider) Object.DestroyImmediate(go.GetComponent<Collider>());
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

        private static Material LoadOrMake(string name, Shader shader, Color fallback, float metallic, float smoothness)
        {
            Material mat = AssetDatabase.LoadAssetAtPath<Material>($"{MatDir}/{name}.mat");
            return mat != null ? mat : MakeVrMat(name, shader, fallback, metallic, smoothness);
        }

        private static Material MakeVrMat(string name, Shader shader, Color color, float metallic, float smoothness)
        {
            string path = $"{MatDir}/{name}.mat";
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path) ?? new Material(shader);
            mat.shader = shader;
            mat.color = color;
            mat.enableInstancing = true;
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", metallic);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
            if (string.IsNullOrEmpty(AssetDatabase.GetAssetPath(mat))) AssetDatabase.CreateAsset(mat, path);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Material MakeEmissiveVrMat(string name, Shader shader, Color color, Color emission)
        {
            Material mat = MakeVrMat(name, shader, color, 0f, 0.2f);
            mat.SetColor("_EmissionColor", emission);
            mat.EnableKeyword("_EMISSION");
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Material MakeTransparentVrMat(string name, Shader shader, Color color)
        {
            Material mat = MakeVrMat(name, shader, color, 0f, 0.35f);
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
