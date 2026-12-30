using System.Linq;
using Bai25.Interaction;
using Bai25.Lab;
using Bai25.UI;
using Bai25.Player;
using Bai25.VR;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Bai25.Tests
{
    public class BoardGeometryTests
    {
        private Scene _scene;
        private Transform _board;

        [SetUp]
        public void OpenLabPreview()
        {
            _scene = EditorSceneManager.OpenPreviewScene("Assets/Scenes/LabLesson25.unity");
            var table = _scene.GetRootGameObjects().Single(go => go.name == "LabTable");
            _board = table.transform.Find("CircuitLayout");
        }

        [TearDown]
        public void CloseLabPreview()
        {
            EditorSceneManager.ClosePreviewScene(_scene);
        }

        [Test]
        public void Lab_HasOneListenerAndAnInteractiveBlackboard()
        {
            var roots = _scene.GetRootGameObjects();
            var listener = roots.SelectMany(go => go.GetComponentsInChildren<AudioListener>()).Single();
            Assert.IsTrue(listener.enabled && listener.CompareTag("MainCamera"));
            var board = roots.SelectMany(go => go.GetComponentsInChildren<InteractableObject>())
                .Single(item => item.DeviceKind == LabDeviceKind.Blackboard);
            Assert.IsTrue(board.enabled && board.GetComponent<Collider>().enabled);
            Assert.IsFalse(board.CanHoldWithMouse);
        }

        [Test]
        public void Classroom_BookCoversFaceOutward()
        {
            var books = _scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<VRInteractiveBook>());
            var meshes = books.Select(book => book.transform.Find("LeftCoverPivot/FrontCover")
                .GetComponent<MeshFilter>().sharedMesh).Distinct().ToArray();
            Assert.IsNotEmpty(meshes);
            foreach (Mesh mesh in meshes)
            {
                var vertices = mesh.vertices;
                var indices = mesh.triangles;
                for (int i = 0; i < indices.Length; i += 3)
                {
                    Vector3 a = vertices[indices[i]];
                    Vector3 b = vertices[indices[i + 1]];
                    Vector3 c = vertices[indices[i + 2]];
                    Vector3 normal = Vector3.Cross(b - a, c - a);
                    Assert.Greater(Vector3.Dot(normal, a - mesh.bounds.center), 0f,
                        $"Inward face on {mesh.name} can expose the inside pages of a closed book.");
                }
            }
        }

        [Test]
        public void Rheostat_DragMovesContactWithinLimitsAndChangesCurrent()
        {
            decimal ohms = PlayerInteractor.ResistanceAfterDrag(0m, 60f, false);
            Assert.AreEqual(12m, ohms);
            Assert.AreEqual(0.13m, CircuitMath.RoundCurrent(CircuitMath.Solve(3m, ohms, true).Current));
            Assert.AreEqual(11.9m, PlayerInteractor.ResistanceAfterDrag(ohms, -1f, true));
            Assert.AreEqual(ohms, PlayerInteractor.ResistanceAfterDrag(ohms, 0f, false));
            Assert.AreEqual(48m, PlayerInteractor.ResistanceAfterDrag(ohms, 500f, false));
            Assert.AreEqual(0m, PlayerInteractor.ResistanceAfterDrag(ohms, -500f, false));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void Rheostat_ClearsBatteryAndSwitchRegardlessOfWireStylingOrder(bool styledFirst)
        {
            var wire = _board.Find("SourcePositive").GetComponent<LineRenderer>();
            var battery = wire.GetPosition(0);
            var terminal = wire.GetPosition(wire.positionCount - 1);
            var midpoint = (battery + terminal) * 0.5f;
            if (styledFirst)
            {
                wire.positionCount = 3;
                wire.SetPositions(new[] { battery, midpoint + Vector3.down * .012f, terminal });
            }

            Vector3 center = CircuitWire.SplitAroundRheostat(wire);
            Assert.AreEqual(midpoint, center);
            var positive = _board.Find("BatteryPositive");
            float batteryEdge = positive.localPosition.x - positive.localScale.x * .5f;
            float halfWidth = CircuitWire.RheostatWidth * .5f;
            Assert.Greater(batteryEdge - (center.x + halfWidth), .10f);
            Assert.Greater(center.x - halfWidth - terminal.x, .10f);

            var toSwitch = _board.Find("RheostatToSwitch").GetComponent<LineRenderer>();
            Assert.AreEqual(3, wire.positionCount);
            Assert.AreEqual(3, toSwitch.positionCount);
            Assert.AreEqual(battery, wire.GetPosition(0));
            Assert.AreEqual(terminal, toSwitch.GetPosition(2));
            Assert.AreEqual(center + Vector3.right * .129f, wire.GetPosition(2));
            Assert.AreEqual(center - Vector3.right * .129f, toSwitch.GetPosition(0));
            Assert.Greater(wire.GetPosition(1).x, center.x + halfWidth);
            Assert.Less(toSwitch.GetPosition(1).x, center.x - halfWidth);
        }

        [Test]
        public void MeterDials_UseConfiguredScales()
        {
            CollectionAssert.AreEqual(new[] { "0", "0,1", "0,2", "0,3", "0,4", "0,5", "0,6" }, MeterDialTexture.Labels(0.6m));
            CollectionAssert.AreEqual(new[] { "0", "1,5", "3", "4,5", "6", "7,5" }, MeterDialTexture.Labels(7.5m));
            Assert.AreEqual("15", MeterDialTexture.Labels(15m)[5]);
            Assert.AreEqual("3", MeterDialTexture.Labels(3m)[5]);
        }

        [Test]
        public void SourceVoltmeter_HasItsOwnPlateClearOfTheSecondAmmeter()
        {
            var bench = _board.parent.GetComponent<LabBenchController>();
            // Preview scenes do not run the bench's slot initialization automatically.
            bench.EnsureExtraSlots();
            var source = _board.Find("Slot_Voltmeter_Source");
            var lampMeter = _board.Find("Slot_Voltmeter");
            var second = _board.Find("Slot_Ammeter_2");
            Assert.AreEqual(lampMeter.localPosition.y, source.localPosition.y, 0.0001f);
            Assert.AreEqual(lampMeter.localPosition.z, source.localPosition.z, 0.0001f);
            Assert.AreEqual(second.localPosition.x, source.localPosition.x, 0.0001f);
            var plate = _board.Find("Slot_Voltmeter_Source_Plate");
            Assert.Greater(Mathf.Abs(source.localPosition.z - second.localPosition.z), plate.localScale.z);
            Assert.Greater(Mathf.Abs(source.localPosition.x - lampMeter.localPosition.x), plate.localScale.x);
        }

        [Test]
        public void LooseLamp_RestsOnTableClearOfBoardAndVoltmeter()
        {
            var table = _board.parent;
            var rest = table.GetComponent<LabBenchController>().LooseLampPosition;
            var top = table.Find("TableTop");
            const float radius = 0.06f;
            Assert.AreEqual(top.TransformPoint(0, 0.5f, 0).y, rest.y, 0.0001f);
            Assert.Less(rest.x + radius, top.TransformPoint(0.5f, 0, 0).x);
            Assert.Greater(rest.z - radius, top.TransformPoint(0, 0, -0.5f).z);
            var plate = _board.Find("CircuitBoardBase");
            Assert.Greater(rest.x - radius, plate.TransformPoint(0.5f, 0, 0).x);
            Assert.Less(rest.z + radius, table.Find("Voltmeter_6V").position.z - 0.13f);
        }

        [Test]
        public void FaultPanel_AvoidsBulbEdgesAndLeavesRoomForSolution()
        {
            var camera = _scene.GetRootGameObjects().SelectMany(go => go.GetComponentsInChildren<Camera>())
                .Single(cam => cam.CompareTag("MainCamera"));
            Vector3 Point(float x, float y) => camera.ViewportToWorldPoint(new Vector3(x, y, 1f));
            var bulb = new Bounds(Point(.90f, .37f), Vector3.zero);
            bulb.Encapsulate(Point(.88f, .45f));
            Rect compact = LessonHUDController.GetFaultPanelRect(camera, bulb);
            Assert.Greater(compact.xMin, .5f);
            Assert.Greater(compact.yMin, .45f);
            bulb.Encapsulate(Point(.88f, .6f));
            Rect left = LessonHUDController.GetFaultPanelRect(camera, bulb, compact);
            Assert.Less(left.xMax, .5f);
            Assert.Less(left.yMax, .76f);

            var edge = new Bounds(Point(.67f, .55f), Vector3.zero);
            Assert.AreEqual(left, LessonHUDController.GetFaultPanelRect(camera, edge, left));
            var center = new Bounds(Point(.5f, .5f), Vector3.zero);
            Rect right = LessonHUDController.GetFaultPanelRect(camera, center, left);
            Assert.Greater(right.xMin, .5f);
            Assert.Less(right.yMin, compact.yMin);
            Assert.AreEqual(right, LessonHUDController.GetFaultPanelRect(camera, edge, right));
            Assert.AreEqual(right, LessonHUDController.GetFaultPanelRect(camera,
                new Bounds(Point(.9f, .2f), Vector3.zero)));
        }

        [Test]
        public void Board_FrontRestsOnTableAndBackIsRaised()
        {
            var table = _board.parent.Find("TableTop");
            var plate = _board.Find("CircuitBoardBase");
            var front = plate.TransformPoint(0, -0.5f, -0.5f);
            var back = plate.TransformPoint(0, -0.5f, 0.5f);
            Assert.AreEqual(table.TransformPoint(0, 0.5f, 0).y, front.y, 0.0001f);
            Assert.Greater(back.y, front.y);
            Assert.Greater(Vector3.Dot(plate.up, _board.Find("Slot_Ammeter_1").up), 0.999f);
        }

        [Test]
        public void Switch_HorizontalBladeRestsOnRightContactOnlyWhenClosed()
        {
            var body = _board.Find("Switch_K");
            var pivot = body.Find("LeverPivot");
            var blade = pivot.Find("LeverBlade");
            var contact = body.Find("SwitchJawFront").TransformPoint(0, 0.5f, 0);
            Assert.Greater(Vector3.Dot(blade.TransformPoint(0.5f, -0.5f, 0) - contact, body.up), 0.01f);

            pivot.localRotation = Quaternion.identity;
            Assert.Greater(Vector3.Dot(blade.right, body.right), 0.999f);
            // The contact center must lie inside the lower face of the unit cube.
            var point = blade.InverseTransformPoint(contact);
            Assert.Less(Mathf.Abs(point.x), 0.5f);
            Assert.AreEqual(-0.5f, point.y, 0.0001f);
            Assert.AreEqual(0, point.z, 0.0001f);
        }

        [Test]
        public void SharedClassroom_HasOnePlayerWithBothInputStacks()
        {
            var roots = _scene.GetRootGameObjects();
            T Single<T>() where T : Component =>
                roots.SelectMany(root => root.GetComponentsInChildren<T>(true)).Single();

            var player = Single<LabPlatform>();
            Assert.IsTrue(player.enabled);
            Assert.AreSame(player.gameObject, Single<PlayerInteractor>().gameObject);
            Assert.AreSame(player.gameObject, Single<QuestVRRig>().gameObject);
            Assert.IsTrue(Single<PlayerInteractor>().enabled);
            Assert.IsTrue(Single<FirstPersonController>().enabled);
            Assert.IsFalse(Single<QuestVRRig>().enabled);
            Assert.IsFalse(Single<QuestHandRayInteractor>().enabled);
            var adapter = Single<QuestWorldHudAdapter>();
            Assert.IsFalse(adapter.enabled);
            Assert.AreSame(Single<CrosshairHUD>().GetComponent<Canvas>(), adapter.HudCanvas);
            var bench = Single<LabBenchController>();
            Assert.IsNotNull(bench.transform.Find("LabNotebook").GetComponent<Collider>());
            Assert.IsNotNull(bench.FirstAmmeterSlotTransform);
            Assert.IsNotNull(bench.SecondAmmeterSlotTransform);
            Assert.IsTrue(Single<VRClassroomProps>().enabled);
            Assert.IsTrue(Single<VRWallClock>().enabled);
            Assert.IsTrue(roots.Any(r => r.GetComponentInChildren<VRInteractiveBook>() != null));
            Assert.IsFalse(roots.Any(r => r.name == "Room"));
        }

        [Test]
        public void SharedClassroom_AllPropKindsHaveEnabledColliders()
        {
            var props = _scene.GetRootGameObjects().SelectMany(go => go.GetComponentsInChildren<VRPropInteractable>()).ToArray();
            CollectionAssert.AreEquivalent(System.Enum.GetValues(typeof(ClassroomPropKind)), props.Select(p => p.PropKind).Distinct());
            foreach (var prop in props)
                Assert.IsTrue(prop.GetComponentsInChildren<Collider>().Any(c => c.enabled), prop.name);
            var board = props.Single(p => p.PropKind == ClassroomPropKind.BlackboardDrawSurface);
            Assert.IsNotNull(board.GetComponent<MeshCollider>());
            Assert.AreEqual(LabDeviceKind.Blackboard, board.GetComponent<InteractableObject>().DeviceKind);
            foreach (var book in props.Where(p => p.PropKind == ClassroomPropKind.TextbookKHTN8))
                Assert.IsNotNull(book.GetComponent<VRPhysicsGrabbable>());
        }

        [Test]
        public void QuestDrag_MapsTravelToResistanceAndClampsEnds()
        {
            Assert.AreEqual(24m, Bai25.VR.QuestHandRayInteractor.ResistanceAfterDrag(0m, .09f));
            Assert.AreEqual(48m, Bai25.VR.QuestHandRayInteractor.ResistanceAfterDrag(24m, .18f));
            Assert.AreEqual(0m, Bai25.VR.QuestHandRayInteractor.ResistanceAfterDrag(24m, -.18f));
        }
    }
}
