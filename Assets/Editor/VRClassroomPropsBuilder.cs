using Bai25.VR;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Bai25.Editor
{
    internal static class VRClassroomPropsBuilder
    {
        public static void BuildAllInteractiveProps(Transform root, VRClassroomUpgrader.VrMatSet m)
        {
            var propsRoot = new GameObject("VR_InteractiveProps").transform;
            propsRoot.SetParent(root, false);

            BuildWallLightAndFanSwitches(propsRoot, m);
            BuildCeilingFan(propsRoot, m);
            BuildDrawableBlackboardAndEraser(propsRoot, m);
            BuildWindowBlinds(propsRoot, m);
            BuildTeacherDeskLamp(propsRoot, m);
            BuildTextbookKhtn8(propsRoot, m);
            BuildSpareBatteryBox(propsRoot, m);
            BuildSpinningGlobe(propsRoot, m);
            BuildTrashAndPaperGame(propsRoot, m);
            BuildClassBell(propsRoot, m);
            BuildLabBenchDustCover(propsRoot, m);
        }

        private static void BuildWallLightAndFanSwitches(Transform root, VRClassroomUpgrader.VrMatSet m)
        {
            // Prop 1: Ceiling light switch on West wall
            var sw = new GameObject("Prop_LightSwitch").transform;
            sw.SetParent(root, false);
            sw.SetPositionAndRotation(new Vector3(-6.45f, 1.38f, -0.15f), Quaternion.Euler(0f, 90f, 0f));
            VRClassroomUpgrader.AddBox("Plate", sw, Vector3.zero, new Vector3(0.20f, 0.24f, 0.03f), m.PlasticWhite, true, false);
            VRClassroomUpgrader.AddBox("RockerL", sw, new Vector3(-0.04f, 0f, 0.022f), new Vector3(0.055f, 0.11f, 0.025f), m.Trim, false, false);
            VRClassroomUpgrader.AddBox("RockerR", sw, new Vector3(0.04f, 0f, 0.022f), new Vector3(0.055f, 0.11f, 0.025f), m.AccentRed, false, false);
            VRClassroomUpgrader.CreateWorldText("Lbl", sw, "ĐÈN TRẦN", new Vector3(0f, 0.18f, 0.02f), Quaternion.Euler(0f, 180f, 0f), 0.55f, 0.42f, 0.10f, Color.black);
            sw.gameObject.AddComponent<VRPropInteractable>()
                .Configure(ClassroomPropKind.CeilingLightSwitch, "Công tắc đèn trần", "[Trigger / Click] Bật / Tắt đèn phòng", allowInClass: true);

            // Prop 2a: Ceiling fan wall control box right beside light switch
            var fanCtrl = new GameObject("Prop_FanControl").transform;
            fanCtrl.SetParent(root, false);
            fanCtrl.SetPositionAndRotation(new Vector3(-6.45f, 1.38f, 0.28f), Quaternion.Euler(0f, 90f, 0f));
            VRClassroomUpgrader.AddBox("Box", fanCtrl, Vector3.zero, new Vector3(0.20f, 0.24f, 0.05f), m.PlasticWhite, true, false);
            GameObject dial = VRClassroomUpgrader.AddCylinder("Dial", fanCtrl, new Vector3(0f, -0.01f, 0.035f), new Vector3(0.09f, 0.025f, 0.09f), m.BlueBook, false, false);
            dial.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            VRClassroomUpgrader.CreateWorldText("Lbl", fanCtrl, "QUẠT TRẦN", new Vector3(0f, 0.18f, 0.03f), Quaternion.Euler(0f, 180f, 0f), 0.55f, 0.46f, 0.10f, Color.black);
            fanCtrl.gameObject.AddComponent<VRPropInteractable>()
                .Configure(ClassroomPropKind.CeilingFanControl, "Hộp số quạt trần", "[Trigger / Click] Đổi tốc độ quạt (0 → 3)", allowInClass: true);
        }

        private static void BuildCeilingFan(Transform root, VRClassroomUpgrader.VrMatSet m)
        {
            // Prop 2b: Overhead ceiling fan
            var fan = new GameObject("Prop_CeilingFan").transform;
            fan.SetParent(root, false);
            fan.position = new Vector3(0f, 3.48f, -1.65f);
            VRClassroomUpgrader.AddCylinder("Canopy", fan, new Vector3(0f, -0.03f, 0f), new Vector3(0.22f, 0.04f, 0.22f), m.PlasticWhite, false, false);
            VRClassroomUpgrader.AddCylinder("Rod", fan, new Vector3(0f, -0.22f, 0f), new Vector3(0.04f, 0.20f, 0.04f), m.Metal, false, false);
            VRClassroomUpgrader.AddCylinder("Motor", fan, new Vector3(0f, -0.40f, 0f), new Vector3(0.28f, 0.07f, 0.28f), m.PlasticWhite, false, false);

            var blades = new GameObject("Prop_CeilingFan_Blades").transform;
            blades.SetParent(fan, false);
            blades.localPosition = new Vector3(0f, -0.40f, 0f);
            for (int i = 0; i < 4; i++)
            {
                var pivot = new GameObject($"Blade_{i}").transform;
                pivot.SetParent(blades, false);
                pivot.localRotation = Quaternion.Euler(0f, i * 90f, 0f);
                VRClassroomUpgrader.AddBox("Arm", pivot, new Vector3(0.55f, 0f, 0f), new Vector3(0.86f, 0.015f, 0.14f), m.Trim, false, false);
            }
        }

        private static void BuildDrawableBlackboardAndEraser(Transform root, VRClassroomUpgrader.VrMatSet m)
        {
            // Prop 3: Detailed framed blackboard with chalk-drawable quad + eraser
            var board = new GameObject("VR_Blackboard").transform;
            board.SetParent(root, false);
            board.position = new Vector3(0f, 1.94f, 5.14f);

            VRClassroomUpgrader.AddBox("BackBoard", board, new Vector3(0f, 0f, 0.02f), new Vector3(4.36f, 1.48f, 0.04f), m.ChalkGreen, false, false);
            VRClassroomUpgrader.AddBox("FrameTop", board, new Vector3(0f, 0.77f, 0f), new Vector3(4.52f, 0.08f, 0.08f), m.DarkWood, false, false);
            VRClassroomUpgrader.AddBox("FrameBot", board, new Vector3(0f, -0.77f, -0.04f), new Vector3(4.52f, 0.07f, 0.16f), m.DarkWood, false, false);
            VRClassroomUpgrader.AddBox("FrameL", board, new Vector3(-2.22f, 0f, 0f), new Vector3(0.08f, 1.60f, 0.08f), m.DarkWood, false, false);
            VRClassroomUpgrader.AddBox("FrameR", board, new Vector3(2.22f, 0f, 0f), new Vector3(0.08f, 1.60f, 0.08f), m.DarkWood, false, false);

            // Chalk sticks on tray
            GameObject c1 = VRClassroomUpgrader.AddCylinder("ChalkWhite", board, new Vector3(-0.65f, -0.72f, -0.09f), new Vector3(0.016f, 0.05f, 0.016f), m.PlasticWhite, false, false);
            c1.transform.localRotation = Quaternion.Euler(0f, 12f, 90f);
            GameObject c2 = VRClassroomUpgrader.AddCylinder("ChalkYellow", board, new Vector3(-0.48f, -0.72f, -0.09f), new Vector3(0.016f, 0.045f, 0.016f), m.Brass, false, false);
            c2.transform.localRotation = Quaternion.Euler(0f, -15f, 90f);

            // Drawable quad (keeps MeshCollider so hit.textureCoord works for chalk drawing)
            GameObject quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            quad.name = "Prop_ChalkDrawSurface";
            quad.transform.SetParent(board, false);
            quad.transform.localPosition = new Vector3(0f, 0f, -0.015f);
            quad.transform.localScale = new Vector3(4.26f, 1.40f, 1f);
            quad.GetComponent<Renderer>().sharedMaterial = m.ChalkGreen;
            quad.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            quad.AddComponent<VRPropInteractable>()
                .Configure(ClassroomPropKind.BlackboardDrawSurface, "Bảng đen viết phấn", "[Giữ Trigger / Click] Vẽ phấn trắng lên bảng");

            // Chalkboard eraser on tray
            var eraser = new GameObject("Prop_BlackboardEraser").transform;
            eraser.SetParent(board, false);
            eraser.localPosition = new Vector3(1.55f, -0.70f, -0.09f);
            VRClassroomUpgrader.AddBox("WoodBack", eraser, new Vector3(0f, 0.018f, 0f), new Vector3(0.18f, 0.032f, 0.07f), m.Wood, true, false);
            VRClassroomUpgrader.AddBox("FeltPad", eraser, new Vector3(0f, -0.008f, 0f), new Vector3(0.18f, 0.02f, 0.07f), m.Metal, false, false);
            eraser.gameObject.AddComponent<VRPropInteractable>()
                .Configure(ClassroomPropKind.BlackboardEraser, "Khăn lau bảng", "[Trigger / Click] Lau sạch bảng đen");
        }

        private static void BuildWindowBlinds(Transform root, VRClassroomUpgrader.VrMatSet m)
        {
            // Prop 4: Animated window blinds (West & East front windows)
            BuildSingleBlind(root, "Prop_Blinds_Left", new Vector3(-6.38f, 2.52f, 1.70f), 90f, m);
            BuildSingleBlind(root, "Prop_Blinds_Right", new Vector3(6.38f, 2.52f, 1.70f), -90f, m);
        }

        private static void BuildSingleBlind(Transform root, string pivotName, Vector3 topPos, float yaw, VRClassroomUpgrader.VrMatSet m)
        {
            var holder = new GameObject($"{pivotName}_Root").transform;
            holder.SetParent(root, false);
            holder.SetPositionAndRotation(topPos, Quaternion.Euler(0f, yaw, 0f));

            VRClassroomUpgrader.AddBox("HeadRail", holder, Vector3.zero, new Vector3(2.22f, 0.07f, 0.07f), m.Trim, true, false);

            var pivot = new GameObject(pivotName).transform;
            pivot.SetParent(holder, false);
            pivot.localPosition = new Vector3(0f, -0.04f, 0f);
            pivot.localScale = new Vector3(1f, 0.18f, 1f); // Starts open (rolled up)
            for (int i = 0; i < 8; i++)
            {
                VRClassroomUpgrader.AddBox($"Slat_{i}", pivot, new Vector3(0f, -0.09f - i * 0.17f, 0f),
                    new Vector3(2.16f, 0.13f, 0.025f), m.Trim, false, false);
            }

            // Pull wand collider so student can click easily even when rolled up
            VRClassroomUpgrader.AddCylinder("PullWand", holder, new Vector3(0.95f, -0.58f, 0.04f), new Vector3(0.03f, 0.56f, 0.03f), m.PlasticWhite, true, false);
            holder.gameObject.AddComponent<VRPropInteractable>()
                .Configure(ClassroomPropKind.WindowBlinds, "Rèm cửa sổ", "[Trigger / Click] Kéo mở / đóng rèm", allowInClass: true);
        }

        private static void BuildTeacherDeskLamp(Transform root, VRClassroomUpgrader.VrMatSet m)
        {
            // Prop 5: 3-level interactive teacher desk lamp
            var lamp = new GameObject("Prop_TeacherDeskLamp").transform;
            lamp.SetParent(root, false);
            lamp.position = new Vector3(2.96f, 0.96f, 4.10f);

            VRClassroomUpgrader.AddCylinder("Base", lamp, new Vector3(0f, 0.015f, 0f), new Vector3(0.18f, 0.015f, 0.18f), m.DarkWood, true, true);
            GameObject arm1 = VRClassroomUpgrader.AddCylinder("Arm1", lamp, new Vector3(0.02f, 0.16f, 0.02f), new Vector3(0.02f, 0.15f, 0.02f), m.Brass, false, false);
            arm1.transform.localRotation = Quaternion.Euler(-14f, 0f, 10f);
            GameObject arm2 = VRClassroomUpgrader.AddCylinder("Arm2", lamp, new Vector3(-0.04f, 0.34f, -0.04f), new Vector3(0.018f, 0.14f, 0.018f), m.Brass, false, false);
            arm2.transform.localRotation = Quaternion.Euler(26f, 0f, -18f);
            GameObject shade = VRClassroomUpgrader.AddCylinder("Shade", lamp, new Vector3(-0.10f, 0.42f, -0.09f), new Vector3(0.18f, 0.06f, 0.18f), m.ChalkGreen, true, true);
            shade.transform.localRotation = Quaternion.Euler(24f, 0f, -16f);

            GameObject bulb = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            bulb.name = "Prop_DeskLamp_Bulb";
            bulb.transform.SetParent(lamp, false);
            bulb.transform.localPosition = new Vector3(-0.11f, 0.37f, -0.10f);
            bulb.transform.localScale = Vector3.one * 0.055f;
            Object.DestroyImmediate(bulb.GetComponent<Collider>());
            Shader lit = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            var bulbMat = new Material(lit) { color = new Color(1f, 0.92f, 0.65f) };
            bulbMat.SetColor("_EmissionColor", new Color(1f, 0.86f, 0.45f) * 1.1f);
            bulbMat.EnableKeyword("_EMISSION");
            bulb.GetComponent<Renderer>().sharedMaterial = bulbMat;

            var lGo = new GameObject("Prop_DeskLamp_Light");
            lGo.transform.SetParent(lamp, false);
            lGo.transform.localPosition = new Vector3(-0.12f, 0.32f, -0.11f);
            Light l = lGo.AddComponent<Light>();
            l.type = LightType.Point;
            l.range = 3.2f;
            l.intensity = 1.1f;
            l.color = new Color(1f, 0.90f, 0.65f);
            l.shadows = LightShadows.None;

            lamp.gameObject.AddComponent<VRPropInteractable>()
                .Configure(ClassroomPropKind.TeacherDeskLamp, "Đèn bàn giáo viên", "[Trigger / Click] Đổi 3 mức sáng (Tắt / 50% / 100%)", allowInClass: true);
        }

        private static void BuildTextbookKhtn8(Transform root, VRClassroomUpgrader.VrMatSet m)
        {
            // Prop 6: KHTN 8 Textbook + floating summary panel
            var book = new GameObject("Prop_TextbookKHTN8").transform;
            book.SetParent(root, false);
            book.SetPositionAndRotation(new Vector3(2.12f, 0.97f, 4.02f), Quaternion.Euler(0f, -14f, 0f));

            VRClassroomUpgrader.AddBox("Cover", book, new Vector3(0f, 0.014f, 0f), new Vector3(0.28f, 0.028f, 0.38f), m.BlueBook, true, true);
            VRClassroomUpgrader.AddBox("Pages", book, new Vector3(0.008f, 0.014f, 0f), new Vector3(0.265f, 0.022f, 0.36f), m.PlasticWhite, false, false);
            VRClassroomUpgrader.CreateWorldText("CoverTitle", book, "KHTN 8\nBÀI 25",
                new Vector3(0f, 0.032f, 0f), Quaternion.Euler(90f, 0f, 0f), 0.36f, 0.25f, 0.25f, Color.white);

            // Floating summary panel (starts active so BindSceneProps finds it, then hides in Start())
            var panel = new GameObject("Prop_Textbook_OpenPanel").transform;
            panel.SetParent(book, false);
            panel.localPosition = new Vector3(0f, 0.56f, 0f);
            panel.localRotation = Quaternion.Euler(0f, 14f, 0f);
            VRClassroomUpgrader.AddBox("CardBg", panel, new Vector3(0f, 0f, 0.015f), new Vector3(1.12f, 0.72f, 0.02f), m.ChalkGreen, false, false);
            VRClassroomUpgrader.AddBox("CardFrame", panel, new Vector3(0f, 0f, 0.025f), new Vector3(1.18f, 0.78f, 0.02f), m.DarkWood, false, false);
            VRClassroomUpgrader.CreateWorldText("CardText", panel,
                "TÓM TẮT KHTN 8 · BÀI 25\n\n• Cường độ dòng điện I = U / R  (Đơn vị: Ampe, A)\n• Ampe kế mắc NỐI TIẾP, chốt (+) về cực (+) pin\n• Vôn kế mắc SONG SONG hai đầu đèn hoặc nguồn\n• Đèn chuẩn R = 12 Ω → I(1,5V) = 0,13 A",
                new Vector3(0f, 0f, -0.005f), Quaternion.identity, 0.44f, 1.04f, 0.64f, new Color(0.97f, 0.96f, 0.90f));

            book.gameObject.AddComponent<VRPropInteractable>()
                .Configure(ClassroomPropKind.TextbookKHTN8, "SGK KHTN 8 – Bài 25", "[Trigger / Click] Mở / Đóng tóm tắt kiến thức", allowInClass: true);
        }

        private static void BuildSpareBatteryBox(Transform root, VRClassroomUpgrader.VrMatSet m)
        {
            // Prop 7: Hinged spare battery box with 4 mini 1.5V cells inside
            var box = new GameObject("Prop_SpareBatteryBox").transform;
            box.SetParent(root, false);
            box.SetPositionAndRotation(new Vector3(5.50f, 0.875f, 0.55f), Quaternion.Euler(0f, -90f, 0f));

            VRClassroomUpgrader.AddBox("Bottom", box, new Vector3(0f, 0.01f, 0f), new Vector3(0.32f, 0.02f, 0.22f), m.DarkWood, true, true);
            VRClassroomUpgrader.AddBox("WallF", box, new Vector3(0f, 0.05f, 0.10f), new Vector3(0.32f, 0.08f, 0.02f), m.Wood, false, false);
            VRClassroomUpgrader.AddBox("WallB", box, new Vector3(0f, 0.05f, -0.10f), new Vector3(0.32f, 0.08f, 0.02f), m.Wood, false, false);
            VRClassroomUpgrader.AddBox("WallL", box, new Vector3(-0.15f, 0.05f, 0f), new Vector3(0.02f, 0.08f, 0.20f), m.Wood, false, false);
            VRClassroomUpgrader.AddBox("WallR", box, new Vector3(0.15f, 0.05f, 0f), new Vector3(0.02f, 0.08f, 0.20f), m.Wood, false, false);

            for (int i = 0; i < 4; i++)
            {
                float bx = -0.095f + i * 0.063f;
                GameObject cell = VRClassroomUpgrader.AddCylinder($"Cell_{i}", box, new Vector3(bx, 0.045f, 0f), new Vector3(0.042f, 0.072f, 0.042f), m.AccentRed, false, false);
                cell.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                GameObject cap = VRClassroomUpgrader.AddCylinder($"Cap_{i}", box, new Vector3(bx, 0.045f, 0.076f), new Vector3(0.018f, 0.01f, 0.018f), m.Brass, false, false);
                cap.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            }

            // Hinge pivot at back (-z) so Quaternion.Euler(-85, 0, 0) swings the lid up cleanly
            var lidPivot = new GameObject("Prop_BatteryBox_Lid").transform;
            lidPivot.SetParent(box, false);
            lidPivot.localPosition = new Vector3(0f, 0.095f, -0.10f);
            VRClassroomUpgrader.AddBox("LidPanel", lidPivot, new Vector3(0f, 0f, 0.10f), new Vector3(0.33f, 0.018f, 0.22f), m.Glass, true, false);
            VRClassroomUpgrader.AddBox("LidTrim", lidPivot, new Vector3(0f, 0.01f, 0.195f), new Vector3(0.10f, 0.016f, 0.02f), m.Brass, false, false);

            box.gameObject.AddComponent<VRPropInteractable>()
                .Configure(ClassroomPropKind.SpareBatteryBox, "Hộp pin dự phòng 1,5 V", "[Trigger / Click] Mở / Đóng nắp hộp pin");
        }

        private static void BuildSpinningGlobe(Transform root, VRClassroomUpgrader.VrMatSet m)
        {
            // Prop 8: Spinning globe with procedural Earth continents
            var globe = new GameObject("Prop_Globe").transform;
            globe.SetParent(root, false);
            globe.position = new Vector3(5.50f, 0.875f, -0.35f);

            VRClassroomUpgrader.AddCylinder("Base", globe, new Vector3(0f, 0.02f, 0f), new Vector3(0.20f, 0.02f, 0.20f), m.DarkWood, true, true);
            VRClassroomUpgrader.AddCylinder("Stem", globe, new Vector3(0f, 0.08f, 0f), new Vector3(0.035f, 0.06f, 0.035f), m.Brass, false, false);
            GameObject arc = VRClassroomUpgrader.AddBox("Meridian", globe, new Vector3(0f, 0.28f, 0.16f), new Vector3(0.02f, 0.36f, 0.02f), m.Brass, false, false);
            arc.transform.localRotation = Quaternion.Euler(0f, 0f, 22f);

            GameObject sphere = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            sphere.name = "Prop_Globe_Sphere";
            sphere.transform.SetParent(globe, false);
            sphere.transform.localPosition = new Vector3(0f, 0.28f, 0f);
            sphere.transform.localRotation = Quaternion.Euler(0f, 0f, 23.5f);
            sphere.transform.localScale = Vector3.one * 0.28f;
            sphere.GetComponent<Renderer>().sharedMaterial = CreateEarthMaterial();

            globe.gameObject.AddComponent<VRPropInteractable>()
                .Configure(ClassroomPropKind.GlobeModel, "Quả địa cầu", "[Trigger / Click] Quay quả địa cầu");
        }

        private static void BuildTrashAndPaperGame(Transform root, VRClassroomUpgrader.VrMatSet m)
        {
            // Prop 9: Trash bin + parabolic paper toss mini-game
            var bin = new GameObject("Prop_TrashBin").transform;
            bin.SetParent(root, false);
            bin.position = new Vector3(-2.35f, 0f, -0.90f);
            VRClassroomUpgrader.AddCylinder("BinBody", bin, new Vector3(0f, 0.21f, 0f), new Vector3(0.32f, 0.21f, 0.32f), m.Metal, true, true);
            VRClassroomUpgrader.AddCylinder("BinRim", bin, new Vector3(0f, 0.42f, 0f), new Vector3(0.35f, 0.02f, 0.35f), m.BlueBook, false, false);
            VRClassroomUpgrader.AddCylinder("BinInner", bin, new Vector3(0f, 0.415f, 0f), new Vector3(0.28f, 0.022f, 0.28f), m.DarkWood, false, false);
            bin.gameObject.AddComponent<VRPropInteractable>()
                .Configure(ClassroomPropKind.TrashPaperGame, "Thùng rác lớp học", "[Trigger / Click] Ném giấy nháp vào thùng");

            GameObject paper = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            paper.name = "Prop_PaperBall";
            paper.transform.SetParent(root, false);
            paper.transform.position = new Vector3(-3.25f, 0.80f, -0.88f);
            paper.transform.localScale = new Vector3(0.085f, 0.072f, 0.082f);
            paper.GetComponent<Renderer>().sharedMaterial = m.PlasticWhite;
            paper.AddComponent<VRPropInteractable>()
                .Configure(ClassroomPropKind.TrashPaperGame, "Cục giấy nháp", "[Trigger / Click] Ném vào thùng rác!");
        }

        private static void BuildClassBell(Transform root, VRClassroomUpgrader.VrMatSet m)
        {
            // Prop 10: Brass wall bell — gateway to ClassFocused
            var bell = new GameObject("Prop_ClassBell").transform;
            bell.SetParent(root, false);
            bell.position = new Vector3(-2.60f, 1.56f, 5.13f);

            VRClassroomUpgrader.AddBox("Plaque", bell, new Vector3(0f, 0f, 0.01f), new Vector3(0.42f, 0.46f, 0.03f), m.AccentRed, true, true);
            var domePivot = new GameObject("Prop_ClassBell_Dome").transform;
            domePivot.SetParent(bell, false);
            domePivot.localPosition = new Vector3(0f, 0.05f, -0.04f);
            GameObject dome = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            dome.name = "BrassDome";
            dome.transform.SetParent(domePivot, false);
            dome.transform.localScale = new Vector3(0.22f, 0.22f, 0.14f);
            dome.GetComponent<Renderer>().sharedMaterial = m.Brass;
            VRClassroomUpgrader.AddCylinder("Striker", domePivot, new Vector3(0f, -0.14f, 0f), new Vector3(0.03f, 0.04f, 0.03f), m.Metal, false, false);

            VRClassroomUpgrader.CreateWorldText("BellSign", bell, "CHUÔNG VÀO TIẾT",
                new Vector3(0f, -0.16f, -0.02f), Quaternion.identity, 0.46f, 0.40f, 0.12f, new Color(1f, 0.94f, 0.72f));

            bell.gameObject.AddComponent<VRPropInteractable>()
                .Configure(ClassroomPropKind.ClassBell, "Chuông vào tiết học", "[Trigger / Click] Rung chuông bắt đầu thực hành Bài 25!", allowInClass: true);
        }

        private static void BuildLabBenchDustCover(Transform root, VRClassroomUpgrader.VrMatSet m)
        {
            var cover = new GameObject("Prop_LabBenchCover").transform;
            cover.SetParent(root, false);
            cover.position = new Vector3(0f, 1.07f, 0.20f);

            // No collider so raycasts reach the instruments beneath and trigger the friendly "Bàn đang phủ bạt" hint
            VRClassroomUpgrader.AddBox("CoverCloth", cover, Vector3.zero, new Vector3(2.08f, 0.34f, 0.98f), m.CoverCloth, false, false);
            VRClassroomUpgrader.CreateWorldText("CoverBadge", cover,
                "BÀN THÍ NGHIỆM (GIỜ RA CHƠI)\nBấm Chuông vàng trên tường để bắt đầu tiết học",
                new Vector3(0f, 0.24f, -0.12f), Quaternion.Euler(24f, 0f, 0f), 0.72f, 1.90f, 0.34f, new Color(1f, 0.94f, 0.68f));
        }

        private static Material CreateEarthMaterial()
        {
            const string path = "Assets/Materials/Mat_VR_EarthGlobe.mat";
            Material existing = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (existing != null) return existing;

            var tex = new Texture2D(128, 64, TextureFormat.RGBA32, true);
            Color ocean = new Color(0.14f, 0.42f, 0.74f);
            Color land = new Color(0.28f, 0.62f, 0.30f);
            Color pole = new Color(0.92f, 0.95f, 0.98f);
            for (int y = 0; y < 64; y++)
            {
                float lat = Mathf.Abs(y / 63f - 0.5f) * 2f;
                for (int x = 0; x < 128; x++)
                {
                    if (lat > 0.84f) { tex.SetPixel(x, y, pole); continue; }
                    float n = Mathf.PerlinNoise(x * 0.075f + 1.3f, y * 0.095f + 2.1f);
                    tex.SetPixel(x, y, n > 0.52f ? land : ocean);
                }
            }
            tex.Apply(true);
            AssetDatabase.CreateAsset(tex, "Assets/Materials/Tex_VR_EarthGlobe.asset");

            Shader lit = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            var mat = new Material(lit) { mainTexture = tex };
            if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", tex);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0.42f);
            AssetDatabase.CreateAsset(mat, path);
            EditorUtility.SetDirty(mat);
            return mat;
        }
    }
}
