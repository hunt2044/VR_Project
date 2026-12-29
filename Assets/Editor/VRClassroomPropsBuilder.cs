using Bai25.VR;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Bai25.Editor
{
    internal static class VRClassroomPropsBuilder
    {
        public static void BuildAllInteractiveProps(Transform root, VRClassroomUpgrader.VrMeshLib g, VRClassroomUpgrader.VrMatSet m)
        {
            var propsRoot = new GameObject("VR_InteractiveProps").transform;
            propsRoot.SetParent(root, false);

            BuildWallLightAndFanSwitches(propsRoot, g, m);
            BuildAerodynamicCeilingFan(propsRoot, g, m);
            BuildDrawableBlackboardAndEraser(propsRoot, g, m);
            BuildWindowBlinds(propsRoot, g, m);
            BuildArchitectDeskLamp(propsRoot, g, m);
            BuildInteractiveBooks(propsRoot, g, m);
            BuildSpareBatteryBox(propsRoot, g, m);
            BuildSpinningGlobe(propsRoot, g, m);
            BuildGrabbableLabGlassware(propsRoot, g, m);
            BuildHollowTrashAndPaper(propsRoot, g, m);
            BuildLabClipboardStarter(propsRoot, g, m);
            BuildLabBenchCanvasCover(propsRoot, g, m);
        }

        private static void BuildWallLightAndFanSwitches(Transform root, VRClassroomUpgrader.VrMeshLib g, VRClassroomUpgrader.VrMatSet m)
        {
            // Prop 1: Tactile pivoting wall light switch
            var sw = new GameObject("Prop_LightSwitch").transform;
            sw.SetParent(root, false);
            sw.SetPositionAndRotation(new Vector3(-6.44f, 1.38f, -0.18f), Quaternion.Euler(0f, 90f, 0f));
            VRClassroomUpgrader.AddBevel("Plate", sw, Vector3.zero, new Vector3(0.18f, 0.24f, 0.025f), g.BevelBox, m.PlasticWhite, true, true);
            VRClassroomUpgrader.AddBevel("InnerBezel", sw, new Vector3(0f, 0f, 0.012f), new Vector3(0.11f, 0.15f, 0.012f), g.BevelBox, m.Trim, false, false);

            var rocker = new GameObject("Prop_LightSwitch_Rocker").transform;
            rocker.SetParent(sw, false);
            rocker.localPosition = new Vector3(0f, 0f, 0.022f);
            rocker.localRotation = Quaternion.Euler(18f, 0f, 0f);
            VRClassroomUpgrader.AddBevel("Paddle", rocker, Vector3.zero, new Vector3(0.068f, 0.11f, 0.022f), g.BevelBox, m.PlasticWhite, false, false);
            VRClassroomUpgrader.AddBox("OnStrip", rocker, new Vector3(0f, 0.036f, 0.012f), new Vector3(0.036f, 0.008f, 0.004f), m.AccentRed, false, false);

            VRClassroomUpgrader.CreateWorldText("Lbl", sw, "ĐÈN PHÒNG", new Vector3(0f, 0.17f, 0.016f), Quaternion.Euler(0f, 180f, 0f), 0.48f, 0.42f, 0.10f, Color.black);
            sw.gameObject.AddComponent<VRPropInteractable>()
                .Configure(ClassroomPropKind.CeilingLightSwitch, "Công tắc đèn trần", "[Click / Trigger] Bật / Tắt đèn phòng", allowInClass: true);

            // Prop 2a: Rotary speed regulator dial for ceiling fan
            var fanCtrl = new GameObject("Prop_FanControl").transform;
            fanCtrl.SetParent(root, false);
            fanCtrl.SetPositionAndRotation(new Vector3(-6.44f, 1.38f, 0.24f), Quaternion.Euler(0f, 90f, 0f));
            VRClassroomUpgrader.AddBevel("Box", fanCtrl, Vector3.zero, new Vector3(0.18f, 0.24f, 0.045f), g.BevelBox, m.PlasticWhite, true, true);

            var knob = new GameObject("Prop_FanControl_Knob").transform;
            knob.SetParent(fanCtrl, false);
            knob.localPosition = new Vector3(0f, -0.01f, 0.032f);
            GameObject dialCyl = VRClassroomUpgrader.AddCylinder("Dial", knob, Vector3.zero, new Vector3(0.085f, 0.020f, 0.085f), m.DarkMetal, false, false);
            dialCyl.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            VRClassroomUpgrader.AddBevel("PointerBar", knob, new Vector3(0f, 0.026f, 0.016f), new Vector3(0.014f, 0.052f, 0.014f), g.BevelBox, m.PlasticWhite, false, false);

            VRClassroomUpgrader.CreateWorldText("Lbl", fanCtrl, "QUẠT TRẦN", new Vector3(0f, 0.17f, 0.025f), Quaternion.Euler(0f, 180f, 0f), 0.48f, 0.44f, 0.10f, Color.black);
            fanCtrl.gameObject.AddComponent<VRPropInteractable>()
                .Configure(ClassroomPropKind.CeilingFanControl, "Hộp số quạt trần", "[Click / Trigger] Vặn số quạt (0 → 3)", allowInClass: true);
        }

        private static void BuildAerodynamicCeilingFan(Transform root, VRClassroomUpgrader.VrMeshLib g, VRClassroomUpgrader.VrMatSet m)
        {
            var fan = new GameObject("Prop_CeilingFan").transform;
            fan.SetParent(root, false);
            fan.position = new Vector3(0f, 3.48f, -1.60f);

            VRClassroomUpgrader.AddCylinder("Canopy", fan, new Vector3(0f, -0.03f, 0f), new Vector3(0.22f, 0.04f, 0.22f), m.Chrome, false, false);
            VRClassroomUpgrader.AddCylinder("Downrod", fan, new Vector3(0f, -0.22f, 0f), new Vector3(0.036f, 0.20f, 0.036f), m.Chrome, false, false);
            VRClassroomUpgrader.AddCustomMesh("MotorHousing", fan, g.FanHousing, new Vector3(0f, -0.44f, 0f), Quaternion.identity, Vector3.one, m.WalnutWood, false, true);
            VRClassroomUpgrader.AddCylinder("BrassTrim", fan, new Vector3(0f, -0.45f, 0f), new Vector3(0.36f, 0.012f, 0.36f), m.Brass, false, false);

            var blades = new GameObject("Prop_CeilingFan_Blades").transform;
            blades.SetParent(fan, false);
            blades.localPosition = new Vector3(0f, -0.44f, 0f);
            for (int i = 0; i < 4; i++)
            {
                var pivot = new GameObject($"BladePivot_{i}").transform;
                pivot.SetParent(blades, false);
                pivot.localRotation = Quaternion.Euler(0f, i * 90f, 0f);
                // Brass blade iron + 12° aerodynamic pitch beveled wood blade
                VRClassroomUpgrader.AddBevel("Bracket", pivot, new Vector3(0.21f, 0f, 0f), new Vector3(0.14f, 0.012f, 0.075f), g.BevelBox, m.Brass, false, false);
                GameObject blade = VRClassroomUpgrader.AddBevel("Blade", pivot, new Vector3(0.62f, 0f, 0f), new Vector3(0.84f, 0.016f, 0.165f), g.BevelBox, m.OakWood, false, true);
                blade.transform.localRotation = Quaternion.Euler(12f, 0f, 0f);
            }
        }

        private static void BuildDrawableBlackboardAndEraser(Transform root, VRClassroomUpgrader.VrMeshLib g, VRClassroomUpgrader.VrMatSet m)
        {
            var board = new GameObject("VR_Blackboard").transform;
            board.SetParent(root, false);
            board.position = new Vector3(0f, 1.94f, 5.14f);

            VRClassroomUpgrader.AddBox("BackBoard", board, new Vector3(0f, 0f, 0.02f), new Vector3(4.36f, 1.48f, 0.04f), m.ChalkGreen, false, false);
            VRClassroomUpgrader.AddBevel("FrameTop", board, new Vector3(0f, 0.77f, 0f), new Vector3(4.54f, 0.085f, 0.085f), g.BevelBox, m.WalnutWood, false, true);
            VRClassroomUpgrader.AddBevel("FrameBot", board, new Vector3(0f, -0.77f, -0.045f), new Vector3(4.54f, 0.075f, 0.18f), g.BevelBox, m.WalnutWood, false, true);
            VRClassroomUpgrader.AddBevel("ChalkRail", board, new Vector3(0f, -0.73f, -0.11f), new Vector3(4.36f, 0.022f, 0.04f), g.BevelBox, m.Chrome, false, false);
            VRClassroomUpgrader.AddBevel("FrameL", board, new Vector3(-2.23f, 0f, 0f), new Vector3(0.085f, 1.62f, 0.085f), g.BevelBox, m.WalnutWood, false, true);
            VRClassroomUpgrader.AddBevel("FrameR", board, new Vector3(2.23f, 0f, 0f), new Vector3(0.085f, 1.62f, 0.085f), g.BevelBox, m.WalnutWood, false, true);

            GameObject c1 = VRClassroomUpgrader.AddCylinder("ChalkWhite", board, new Vector3(-0.65f, -0.71f, -0.095f), new Vector3(0.015f, 0.048f, 0.015f), m.PaperWhite, false, false);
            c1.transform.localRotation = Quaternion.Euler(0f, 12f, 90f);
            GameObject c2 = VRClassroomUpgrader.AddCylinder("ChalkYellow", board, new Vector3(-0.48f, -0.71f, -0.095f), new Vector3(0.015f, 0.042f, 0.015f), m.Brass, false, false);
            c2.transform.localRotation = Quaternion.Euler(0f, -15f, 90f);

            GameObject quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            quad.name = "Prop_ChalkDrawSurface";
            quad.transform.SetParent(board, false);
            quad.transform.localPosition = new Vector3(0f, 0f, -0.015f);
            quad.transform.localScale = new Vector3(4.26f, 1.40f, 1f);
            quad.GetComponent<Renderer>().sharedMaterial = m.ChalkGreen;
            quad.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            quad.AddComponent<VRPropInteractable>()
                .Configure(ClassroomPropKind.BlackboardDrawSurface, "Bảng đen viết phấn", "[Giữ Click / Trigger] Viết phấn liền nét lên bảng");

            var eraser = new GameObject("Prop_BlackboardEraser").transform;
            eraser.SetParent(board, false);
            eraser.localPosition = new Vector3(1.55f, -0.695f, -0.095f);
            VRClassroomUpgrader.AddBevel("WoodGrip", eraser, new Vector3(0f, 0.018f, 0f), new Vector3(0.18f, 0.034f, 0.07f), g.BevelBox, m.OakWood, true, false);
            VRClassroomUpgrader.AddBevel("FeltPad", eraser, new Vector3(0f, -0.008f, 0f), new Vector3(0.18f, 0.022f, 0.07f), g.BevelBox, m.DarkMetal, false, false);
            eraser.gameObject.AddComponent<VRPropInteractable>()
                .Configure(ClassroomPropKind.BlackboardEraser, "Khăn lau bảng", "[Click / Trigger] Lau sạch bảng đen");
        }

        private static void BuildWindowBlinds(Transform root, VRClassroomUpgrader.VrMeshLib g, VRClassroomUpgrader.VrMatSet m)
        {
            BuildSingleBlind(root, "Prop_Blinds_Left", new Vector3(-6.36f, 2.52f, 1.70f), 90f, g, m);
            BuildSingleBlind(root, "Prop_Blinds_Right", new Vector3(6.36f, 2.52f, 1.70f), -90f, g, m);
        }

        private static void BuildSingleBlind(Transform root, string pivotName, Vector3 topPos, float yaw, VRClassroomUpgrader.VrMeshLib g, VRClassroomUpgrader.VrMatSet m)
        {
            var holder = new GameObject($"{pivotName}_Root").transform;
            holder.SetParent(root, false);
            holder.SetPositionAndRotation(topPos, Quaternion.Euler(0f, yaw, 0f));

            VRClassroomUpgrader.AddBevel("HeadRail", holder, Vector3.zero, new Vector3(2.24f, 0.075f, 0.075f), g.BevelBox, m.Trim, true, false);

            var pivot = new GameObject(pivotName).transform;
            pivot.SetParent(holder, false);
            pivot.localPosition = new Vector3(0f, -0.04f, 0f);
            pivot.localScale = new Vector3(1f, 0.14f, 1f);
            for (int i = 0; i < 10; i++)
            {
                GameObject slat = VRClassroomUpgrader.AddBevel($"Slat_{i}", pivot, new Vector3(0f, -0.08f - i * 0.14f, 0f),
                    new Vector3(2.16f, 0.095f, 0.018f), g.BevelBox, m.Trim, false, false);
                slat.transform.localRotation = Quaternion.Euler(8f, 0f, 0f);
            }

            VRClassroomUpgrader.AddCylinder("PullWand", holder, new Vector3(0.96f, -0.60f, 0.045f), new Vector3(0.022f, 0.58f, 0.022f), m.PlasticWhite, true, false);
            VRClassroomUpgrader.AddBevel("Tassel", holder, new Vector3(0.96f, -1.20f, 0.045f), new Vector3(0.036f, 0.055f, 0.036f), g.BevelBox, m.WalnutWood, false, false);
            holder.gameObject.AddComponent<VRPropInteractable>()
                .Configure(ClassroomPropKind.WindowBlinds, "Rèm sáo cửa sổ", "[Click / Trigger] Kéo mở / đóng rèm", allowInClass: true);
        }

        private static void BuildArchitectDeskLamp(Transform root, VRClassroomUpgrader.VrMeshLib g, VRClassroomUpgrader.VrMatSet m)
        {
            var lamp = new GameObject("Prop_TeacherDeskLamp").transform;
            lamp.SetParent(root, false);
            lamp.position = new Vector3(2.96f, 0.965f, 4.12f);

            VRClassroomUpgrader.AddCylinder("WeightedBase", lamp, new Vector3(0f, 0.014f, 0f), new Vector3(0.19f, 0.014f, 0.19f), m.DarkMetal, true, true);
            VRClassroomUpgrader.AddCylinder("BaseRim", lamp, new Vector3(0f, 0.028f, 0f), new Vector3(0.14f, 0.010f, 0.14f), m.Brass, false, false);
            GameObject arm1 = VRClassroomUpgrader.AddCylinder("ArmLower", lamp, new Vector3(0.02f, 0.17f, 0.02f), new Vector3(0.016f, 0.15f, 0.016f), m.Brass, false, false);
            arm1.transform.localRotation = Quaternion.Euler(-15f, 0f, 10f);
            GameObject joint = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            joint.name = "ElbowJoint";
            joint.transform.SetParent(lamp, false);
            joint.transform.localPosition = new Vector3(0.048f, 0.305f, -0.020f);
            joint.transform.localScale = Vector3.one * 0.034f;
            Object.DestroyImmediate(joint.GetComponent<Collider>());
            joint.GetComponent<Renderer>().sharedMaterial = m.DarkMetal;

            GameObject arm2 = VRClassroomUpgrader.AddCylinder("ArmUpper", lamp, new Vector3(-0.03f, 0.37f, -0.05f), new Vector3(0.014f, 0.14f, 0.014f), m.Brass, false, false);
            arm2.transform.localRotation = Quaternion.Euler(28f, 0f, -24f);

            // Smooth Lathe parabolic lamp shade
            GameObject shade = VRClassroomUpgrader.AddCustomMesh("Shade", lamp, g.LampShade,
                new Vector3(-0.10f, 0.36f, -0.10f), Quaternion.Euler(22f, 0f, -18f), Vector3.one, m.ChalkGreen, true, true);
            EditorUtility.SetDirty(shade);

            GameObject bulb = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            bulb.name = "Prop_DeskLamp_Bulb";
            bulb.transform.SetParent(lamp, false);
            bulb.transform.localPosition = new Vector3(-0.12f, 0.38f, -0.11f);
            bulb.transform.localScale = Vector3.one * 0.052f;
            Object.DestroyImmediate(bulb.GetComponent<Collider>());
            Shader lit = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            var bulbMat = new Material(lit) { color = new Color(1f, 0.94f, 0.70f) };
            bulbMat.SetColor("_EmissionColor", new Color(1f, 0.86f, 0.48f) * 1.4f);
            bulbMat.EnableKeyword("_EMISSION");
            bulb.GetComponent<Renderer>().sharedMaterial = bulbMat;

            var lGo = new GameObject("Prop_DeskLamp_Light");
            lGo.transform.SetParent(lamp, false);
            lGo.transform.localPosition = new Vector3(-0.13f, 0.31f, -0.12f);
            Light l = lGo.AddComponent<Light>();
            l.type = LightType.Point;
            l.range = 4.2f;
            l.intensity = 1.4f;
            l.color = new Color(1f, 0.89f, 0.62f);
            l.shadows = LightShadows.None;

            lamp.gameObject.AddComponent<VRPropInteractable>()
                .Configure(ClassroomPropKind.TeacherDeskLamp, "Đèn bàn giáo viên", "[Click / Trigger] Đổi 3 mức sáng (Tắt / 50% / 100%)", allowInClass: true);
        }

        private static void BuildInteractiveBooks(Transform root, VRClassroomUpgrader.VrMeshLib g, VRClassroomUpgrader.VrMatSet m)
        {
            // Book 1 on Teacher Desk: SGK KHTN 8 – Bài 25 (real 2-page hinged 3D openable book, ZERO floating panel!)
            BuildSingleOpenableBook(
                root, "Prop_TextbookKHTN8", new Vector3(1.88f, 0.975f, 4.18f), Quaternion.Euler(0f, -10f, 0f),
                "SGK KHTN 8 – Bài 25", "KHTN 8\nBÀI 25", m.BlueBook, g, m,
                leftPageText:
                    "BÀI 25 · DÒNG ĐIỆN (I)\n\n" +
                    "• Cường độ dòng điện:\n   I = U / R  (Ampe, A)\n" +
                    "• Ampe kế mắc NỐI TIẾP\n   chốt (+) về cực (+) pin.\n" +
                    "• Bóng đèn R = 12 Ω:\n   1,5 V → 0,13 A\n   3,0 V → 0,25 A\n   6,0 V → 0,50 A",
                rightPageText:
                    "HIỆU ĐIỆN THẾ (U)\n\n" +
                    "• Đơn vị: Vôn (V).\n" +
                    "• Vôn kế mắc SONG SONG\n   hai đầu nguồn hoặc đèn.\n" +
                    "• Đo U nguồn: K có thể mở.\n" +
                    "• Đo U đèn: PHẢI đóng K.\n" +
                    "• Không vượt quá thang đo\n   (0,5 A và 6,0 V).");

            // Book 2 on Front-Left Student Desk: Sổ tay an toàn thực hành
            BuildSingleOpenableBook(
                root, "Prop_LabGuideBook", new Vector3(-3.95f, 0.775f, -0.92f), Quaternion.Euler(0f, 18f, 0f),
                "Sổ tay thực hành Điện học", "SỔ TAY\nTHÍ NGHIỆM", m.AccentRed, g, m,
                leftPageText:
                    "QUY TẮC AN TOÀN\n\n" +
                    "1. Luôn MỞ công tắc K trước\n   khi lắp hoặc tháo dụng cụ.\n" +
                    "2. Kiểm tra đúng cực (+)/(−)\n   trên ampe kế và vôn kế.\n" +
                    "3. Chọn đúng thang đo phù\n   hợp với mức pin.",
                rightPageText:
                    "MẸO ĐỌC KIM ĐỒNG HỒ\n\n" +
                    "• Nhìn thẳng vuông góc mặt\n   chia độ để tránh lệch số.\n" +
                    "• Đọc chính xác đến 0,01 A\n   và 0,1 V trước khi ghi bảng.\n" +
                    "• Giữ [G / Grip] để cầm đồ\n   vật trong phòng học!");
        }

        private static void BuildSingleOpenableBook(Transform root, string name, Vector3 pos, Quaternion rot,
            string displayTitle, string coverText, Material coverMat,
            VRClassroomUpgrader.VrMeshLib g, VRClassroomUpgrader.VrMatSet m,
            string leftPageText, string rightPageText)
        {
            var book = new GameObject(name).transform;
            book.SetParent(root, false);
            book.SetPositionAndRotation(pos, rot);

            // Spine centered at x = 0 along Z axis (length 0.30, page width 0.21)
            VRClassroomUpgrader.AddBevel("Spine", book, new Vector3(0f, 0.015f, 0f), new Vector3(0.022f, 0.032f, 0.305f), g.BevelBox, coverMat, false, true);

            // Right half (back cover + right inner page printed directly onto paper!)
            var rightPivot = new GameObject("RightCoverPivot").transform;
            rightPivot.SetParent(book, false);
            rightPivot.localPosition = new Vector3(0.008f, 0.005f, 0f);
            VRClassroomUpgrader.AddBevel("BackCover", rightPivot, new Vector3(0.105f, 0f, 0f), new Vector3(0.215f, 0.008f, 0.305f), g.BevelBox, coverMat, false, true);
            VRClassroomUpgrader.AddBox("RightPages", rightPivot, new Vector3(0.102f, 0.009f, 0f), new Vector3(0.200f, 0.012f, 0.288f), m.PaperWhite, false, false);
            var rTxt = VRClassroomUpgrader.CreateWorldText("RightPageText", rightPivot, rightPageText,
                new Vector3(0.102f, 0.0165f, 0f), Quaternion.Euler(90f, 0f, 0f), 0.145f, 0.180f, 0.265f, new Color(0.12f, 0.14f, 0.18f));
            rTxt.alignment = TMPro.TextAlignmentOptions.TopLeft;

            // Left half (front cover + left inner page tucked underneath when closed; swings +164° open so -Y faces +Y!)
            var leftPivot = new GameObject("LeftCoverPivot").transform;
            leftPivot.SetParent(book, false);
            leftPivot.localPosition = new Vector3(0.008f, 0.026f, 0f);
            VRClassroomUpgrader.AddBevel("FrontCover", leftPivot, new Vector3(0.105f, 0.006f, 0f), new Vector3(0.215f, 0.008f, 0.305f), g.BevelBox, coverMat, false, true);
            VRClassroomUpgrader.AddBox("LeftPages", leftPivot, new Vector3(0.102f, -0.003f, 0f), new Vector3(0.200f, 0.010f, 0.288f), m.PaperWhite, false, false);
            VRClassroomUpgrader.CreateWorldText("CoverTitle", leftPivot, coverText,
                new Vector3(0.105f, 0.012f, 0f), Quaternion.Euler(90f, 0f, 0f), 0.30f, 0.18f, 0.22f, Color.white);
            // Underside (-Y) becomes upright (+Y) when rotated +164° around Z!
            var lTxt = VRClassroomUpgrader.CreateWorldText("LeftPageText", leftPivot, leftPageText,
                new Vector3(0.102f, -0.0095f, 0f), Quaternion.Euler(-90f, 180f, 0f), 0.145f, 0.180f, 0.265f, new Color(0.12f, 0.14f, 0.18f));
            lTxt.alignment = TMPro.TextAlignmentOptions.TopLeft;

            var col = book.gameObject.AddComponent<BoxCollider>();
            col.center = new Vector3(0.11f, 0.018f, 0f);
            col.size = new Vector3(0.23f, 0.042f, 0.31f);

            book.gameObject.AddComponent<VRInteractiveBook>().Configure(displayTitle, leftPivot, rightPivot);
            book.gameObject.AddComponent<VRPropInteractable>()
                .Configure(ClassroomPropKind.TextbookKHTN8, displayTitle, "[Click / Trigger] Cầm sách mở đọc", allowInClass: true);
            book.gameObject.AddComponent<VRPhysicsGrabbable>().Configure(displayTitle, GrabWeightClass.Light, 0.45f, upright: false);
        }

        private static void BuildGrabbableLabGlassware(Transform root, VRClassroomUpgrader.VrMeshLib g, VRClassroomUpgrader.VrMatSet m)
        {
            // Two loose desktop lab flasks on the side equipment table for physics grabbing / dropping
            var flask1 = new GameObject("Prop_GrabbableErlenmeyer").transform;
            flask1.SetParent(root, false);
            flask1.position = new Vector3(5.45f, 0.88f, -0.82f);
            VRClassroomUpgrader.AddCustomMesh("Glass", flask1, g.Erlenmeyer, Vector3.zero, Quaternion.identity, Vector3.one * 1.15f, m.Glass, false, true);
            VRClassroomUpgrader.AddCustomMesh("Liquid", flask1, g.Erlenmeyer, new Vector3(0f, 0.004f, 0f), Quaternion.identity, new Vector3(0.95f, 0.42f, 0.95f), m.LiqBlue, false, false);
            var c1 = flask1.gameObject.AddComponent<BoxCollider>();
            c1.center = new Vector3(0f, 0.125f, 0f);
            c1.size = new Vector3(0.15f, 0.25f, 0.15f);
            flask1.gameObject.AddComponent<VRPhysicsGrabbable>().Configure("Bình tam giác thí nghiệm", GrabWeightClass.Light, 0.42f, upright: true);

            var beaker1 = new GameObject("Prop_GrabbableBeaker").transform;
            beaker1.SetParent(root, false);
            beaker1.position = new Vector3(5.60f, 0.88f, 0.94f);
            VRClassroomUpgrader.AddCustomMesh("Glass", beaker1, g.Beaker, Vector3.zero, Quaternion.identity, Vector3.one * 1.18f, m.Glass, false, true);
            VRClassroomUpgrader.AddCustomMesh("Liquid", beaker1, g.Beaker, new Vector3(0f, 0.005f, 0f), Quaternion.identity, new Vector3(0.98f, 0.50f, 0.98f), m.LiqAmber, false, false);
            var c2 = beaker1.gameObject.AddComponent<BoxCollider>();
            c2.center = new Vector3(0f, 0.082f, 0f);
            c2.size = new Vector3(0.12f, 0.165f, 0.12f);
            beaker1.gameObject.AddComponent<VRPhysicsGrabbable>().Configure("Cốc thủy tinh chia vạch", GrabWeightClass.Light, 0.35f, upright: true);
        }

        private static void BuildSpareBatteryBox(Transform root, VRClassroomUpgrader.VrMeshLib g, VRClassroomUpgrader.VrMatSet m)
        {
            var box = new GameObject("Prop_SpareBatteryBox").transform;
            box.SetParent(root, false);
            box.SetPositionAndRotation(new Vector3(5.50f, 0.875f, 0.55f), Quaternion.Euler(0f, -90f, 0f));

            VRClassroomUpgrader.AddBevel("Bottom", box, new Vector3(0f, 0.01f, 0f), new Vector3(0.33f, 0.022f, 0.23f), g.BevelBox, m.WalnutWood, true, true);
            VRClassroomUpgrader.AddBevel("WallF", box, new Vector3(0f, 0.052f, 0.105f), new Vector3(0.33f, 0.082f, 0.02f), g.BevelBox, m.OakWood, false, false);
            VRClassroomUpgrader.AddBevel("WallB", box, new Vector3(0f, 0.052f, -0.105f), new Vector3(0.33f, 0.082f, 0.02f), g.BevelBox, m.OakWood, false, false);
            VRClassroomUpgrader.AddBevel("WallL", box, new Vector3(-0.155f, 0.052f, 0f), new Vector3(0.02f, 0.082f, 0.21f), g.BevelBox, m.OakWood, false, false);
            VRClassroomUpgrader.AddBevel("WallR", box, new Vector3(0.155f, 0.052f, 0f), new Vector3(0.02f, 0.082f, 0.21f), g.BevelBox, m.OakWood, false, false);

            for (int i = 0; i < 4; i++)
            {
                float bx = -0.096f + i * 0.064f;
                GameObject body = VRClassroomUpgrader.AddCylinder($"CellBody_{i}", box, new Vector3(bx, 0.046f, -0.014f), new Vector3(0.042f, 0.054f, 0.042f), m.DarkMetal, false, false);
                body.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                GameObject top = VRClassroomUpgrader.AddCylinder($"CellCopper_{i}", box, new Vector3(bx, 0.046f, 0.052f), new Vector3(0.043f, 0.018f, 0.043f), m.Brass, false, false);
                top.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                GameObject nub = VRClassroomUpgrader.AddCylinder($"CellNub_{i}", box, new Vector3(bx, 0.046f, 0.075f), new Vector3(0.016f, 0.008f, 0.016f), m.Chrome, false, false);
                nub.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            }

            var lidPivot = new GameObject("Prop_BatteryBox_Lid").transform;
            lidPivot.SetParent(box, false);
            lidPivot.localPosition = new Vector3(0f, 0.096f, -0.105f);
            VRClassroomUpgrader.AddBevel("LidFrame", lidPivot, new Vector3(0f, 0f, 0.105f), new Vector3(0.34f, 0.018f, 0.23f), g.BevelBox, m.Glass, true, false);
            VRClassroomUpgrader.AddBevel("LidClasp", lidPivot, new Vector3(0f, 0.012f, 0.205f), new Vector3(0.095f, 0.016f, 0.022f), g.BevelBox, m.Brass, false, false);

            box.gameObject.AddComponent<VRPropInteractable>()
                .Configure(ClassroomPropKind.SpareBatteryBox, "Hộp pin dự phòng 1,5 V", "[Click / Trigger] Mở / Đóng nắp hộp pin");
            box.gameObject.AddComponent<VRPhysicsGrabbable>().Configure("Hộp pin dự phòng", GrabWeightClass.Light, 0.75f, upright: true);
        }

        private static void BuildSpinningGlobe(Transform root, VRClassroomUpgrader.VrMeshLib g, VRClassroomUpgrader.VrMatSet m)
        {
            var globe = new GameObject("Prop_Globe").transform;
            globe.SetParent(root, false);
            globe.position = new Vector3(5.50f, 0.875f, -0.35f);

            VRClassroomUpgrader.AddCustomMesh("Pedestal", globe, g.GlobePedestal, Vector3.zero, Quaternion.identity, Vector3.one, m.WalnutWood, true, true);
            VRClassroomUpgrader.AddCustomMesh("MeridianArc", globe, g.GlobeArc, new Vector3(0f, 0.295f, 0f), Quaternion.Euler(0f, 0f, -23.5f), Vector3.one, m.Brass, false, true);

            Texture2D earthTex = VRPbrTextureFactory.CreateWorldGlobeTexture();
            Shader lit = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            Material earthMat = VRClassroomUpgrader.MakePbr("Mat_VR_EarthGlobe512", lit, Color.white, 0.05f, 0.48f, earthTex, Vector2.one);

            GameObject sphere = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            sphere.name = "Prop_Globe_Sphere";
            sphere.transform.SetParent(globe, false);
            sphere.transform.localPosition = new Vector3(0f, 0.295f, 0f);
            sphere.transform.localRotation = Quaternion.Euler(0f, 0f, -23.5f);
            sphere.transform.localScale = Vector3.one * 0.295f;
            sphere.GetComponent<Renderer>().sharedMaterial = earthMat;

            globe.gameObject.AddComponent<VRPropInteractable>()
                .Configure(ClassroomPropKind.GlobeModel, "Quả địa cầu", "[Click / Trigger] Đẩy quay quả địa cầu");
            globe.gameObject.AddComponent<VRPhysicsGrabbable>().Configure("Quả địa cầu", GrabWeightClass.Medium, 2.0f, upright: true);
        }

        private static void BuildHollowTrashAndPaper(Transform root, VRClassroomUpgrader.VrMeshLib g, VRClassroomUpgrader.VrMatSet m)
        {
            var bin = new GameObject("Prop_TrashBin").transform;
            bin.SetParent(root, false);
            bin.position = new Vector3(-2.35f, 0.005f, -0.90f);
            VRClassroomUpgrader.AddCustomMesh("HollowBin", bin, g.HollowBin, Vector3.zero, Quaternion.identity, Vector3.one, m.DarkMetal, false, true);
            var binCol = bin.gameObject.AddComponent<BoxCollider>();
            binCol.center = new Vector3(0f, 0.215f, 0f);
            binCol.size = new Vector3(0.34f, 0.43f, 0.34f);
            bin.gameObject.AddComponent<VRPropInteractable>()
                .Configure(ClassroomPropKind.TrashPaperGame, "Thùng rác lớp học", "[Click / Trigger] Ném giấy nháp vào thùng");
            bin.gameObject.AddComponent<VRPhysicsGrabbable>().Configure("Thùng rác lớp học", GrabWeightClass.Medium, 2.2f, upright: true);

            GameObject paper = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            paper.name = "Prop_PaperBall";
            paper.transform.SetParent(root, false);
            paper.transform.position = new Vector3(-3.25f, 0.80f, -0.88f);
            paper.transform.localScale = new Vector3(0.082f, 0.068f, 0.078f);
            paper.GetComponent<Renderer>().sharedMaterial = m.PaperWhite;
            paper.AddComponent<VRPropInteractable>()
                .Configure(ClassroomPropKind.TrashPaperGame, "Cục giấy nháp", "[Click / Trigger] Ném vào thùng rác!");
        }

        private static void BuildLabClipboardStarter(Transform root, VRClassroomUpgrader.VrMeshLib g, VRClassroomUpgrader.VrMatSet m)
        {
            // Natural replacement for the unnatural red wall bell: Lab Assignment Clipboard on teacher desk!
            var clip = new GameObject("Prop_LabClipboard").transform;
            clip.SetParent(root, false);
            clip.SetPositionAndRotation(new Vector3(2.44f, 0.975f, 3.98f), Quaternion.Euler(0f, 12f, 0f));

            VRClassroomUpgrader.AddBevel("Board", clip, new Vector3(0f, 0.008f, 0f), new Vector3(0.26f, 0.014f, 0.35f), g.BevelBox, m.WalnutWood, true, true);
            VRClassroomUpgrader.AddBox("Sheet", clip, new Vector3(0f, 0.017f, -0.01f), new Vector3(0.225f, 0.004f, 0.305f), m.PaperWhite, false, false);
            VRClassroomUpgrader.AddBevel("MetalClip", clip, new Vector3(0f, 0.025f, 0.145f), new Vector3(0.11f, 0.016f, 0.036f), g.BevelBox, m.Chrome, false, false);
            VRClassroomUpgrader.CreateWorldText("SheetTitle", clip, "PHIẾU THỰC HÀNH\nBÀI 25 · KHTN 8\n\n[Bấm để bắt đầu]",
                new Vector3(0f, 0.022f, -0.01f), Quaternion.Euler(90f, 0f, 0f), 0.28f, 0.21f, 0.28f, new Color(0.12f, 0.20f, 0.30f));

            clip.gameObject.AddComponent<VRPropInteractable>()
                .Configure(ClassroomPropKind.ClassBell, "Phiếu thực hành Bài 25", "[Click / Trigger] Nhận phiếu & bắt đầu tiết thực hành", allowInClass: true);
        }

        private static void BuildLabBenchCanvasCover(Transform root, VRClassroomUpgrader.VrMeshLib g, VRClassroomUpgrader.VrMatSet m)
        {
            var cover = new GameObject("Prop_LabBenchCover").transform;
            cover.SetParent(root, false);
            cover.position = new Vector3(0f, 1.07f, 0.20f);

            // Tailored cream protective canvas cover with wooden corner trim (slides off smoothly when starting class)
            VRClassroomUpgrader.AddBevel("CanvasSheet", cover, Vector3.zero, new Vector3(2.06f, 0.32f, 0.96f), g.BevelBox, m.CoverCloth, false, false);
            VRClassroomUpgrader.AddBevel("CenterTag", cover, new Vector3(0f, 0.17f, -0.14f), new Vector3(0.84f, 0.018f, 0.26f), g.BevelBox, m.WalnutWood, false, false);
            VRClassroomUpgrader.CreateWorldText("CoverBadge", cover,
                "BÀN THÍ NGHIỆM BÀI 25\nNhấn để mở tấm phủ & bắt đầu tiết học",
                new Vector3(0f, 0.185f, -0.14f), Quaternion.Euler(90f, 0f, 0f), 0.38f, 0.80f, 0.24f, new Color(0.98f, 0.95f, 0.86f));
        }
    }
}
