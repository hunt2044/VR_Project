using System.Collections;
using System.Linq;
using Bai25.Lab;
using Bai25.Interaction;
using Bai25.Player;
using Bai25.VR;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.XR.Interaction.Toolkit.Inputs.Simulation;

namespace Bai25.Tests
{
    public class DeviceSimulatorTests
    {
        private static IEnumerator LoadLab()
        {
            var loading = EditorSceneManager.LoadSceneAsyncInPlayMode("Assets/Scenes/LabLesson25.unity",
                new LoadSceneParameters(LoadSceneMode.Single));
            float deadline = Time.realtimeSinceStartup + 30f;
            while (!loading.isDone || GameObject.Find("StartExpBtn") == null)
            {
                Assert.Less(Time.realtimeSinceStartup, deadline, "Configuration did not load");
                yield return null;
            }
            yield return null;
            yield return null;
        }

        private static IEnumerator KeyPress(Keyboard keyboard, Key key)
        {
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(key));
            yield return null;
            yield return null;
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            yield return null;
            yield return null;
        }

        private static IEnumerator MoveMouse(Mouse mouse, Vector2 delta, ushort buttons = 0)
        {
            InputSystem.QueueStateEvent(mouse, new MouseState { delta = delta, buttons = buttons });
            yield return null;
            yield return null;
        }

        private static IEnumerator Aim(QuestVRRig rig, Mouse mouse, Vector3 target)
        {
            var right = rig.RightHandTransform;
            // Re-aim if the character settles onto the floor during the first movement.
            for (int i = 0; i < 3; i++)
            {
                var direction = target - right.position;
                if (Vector3.Angle(right.forward, direction) < .1f) break;
                var angles = Quaternion.LookRotation(rig.transform.InverseTransformDirection(direction)).eulerAngles;
                var change = new Vector2(Mathf.DeltaAngle(right.localEulerAngles.y, angles.y),
                    -Mathf.DeltaAngle(right.localEulerAngles.x, angles.x));
                yield return MoveMouse(mouse, change / .12f);
            }
            Assert.Less(Vector3.Angle(right.forward, target - right.position), 1f, "Right laser aim");
        }

        [UnityTest]
        public IEnumerator DeviceSimulator_DrivesSeparateHandsAndStartsLab()
        {
            yield return new EnterPlayMode();
            yield return ExerciseSimulator(CheckControls);
        }

        [UnityTest]
        public IEnumerator DeviceSimulator_CompletesDefaultLesson()
        {
            yield return new EnterPlayMode();
            yield return ExerciseSimulator(CompleteLesson);
        }

        [UnityTearDown]
        public IEnumerator RestoreEditor()
        {
            if (Application.isPlaying) yield return new ExitPlayMode();
        }

        private static IEnumerator ExerciseSimulator(System.Func<QuestVRRig, Keyboard, Mouse, IEnumerator> exercise)
        {
            var settings = InputSystem.settings;
            var focus = settings.editorInputBehaviorInPlayMode;
            var background = settings.backgroundBehavior;
            bool devices = LabPlatform.UseDeviceSimulator;
            Keyboard kb = null;
            Mouse mouse = null;
            try
            {
                settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
                settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
                LabPlatform.UseDeviceSimulator = true;
                yield return LoadLab();
                var rig = Object.FindAnyObjectByType<QuestVRRig>();
                if (rig.IsRealHeadsetActive) Assert.Ignore("A real headset has priority over simulation.");
                Assert.AreEqual(1, InputSystem.devices.OfType<XRSimulatedHMD>().Count());
                Assert.AreEqual(2, InputSystem.devices.OfType<XRSimulatedController>().Count());
                kb = InputSystem.AddDevice<Keyboard>();
                mouse = InputSystem.AddDevice<Mouse>();
                yield return exercise(rig, kb, mouse);
            }
            finally
            {
                if (mouse != null && mouse.added) InputSystem.RemoveDevice(mouse);
                if (kb != null && kb.added) InputSystem.RemoveDevice(kb);
                settings.editorInputBehaviorInPlayMode = focus;
                settings.backgroundBehavior = background;
                LabPlatform.UseDeviceSimulator = devices;
            }
        }

        private static IEnumerator CheckControls(QuestVRRig rig, Keyboard kb, Mouse mouse)
        {
            var left = rig.LeftHandTransform;
            var right = rig.RightHandTransform;
            var eye = rig.RigCamera.transform;
            var start = rig.transform.position;
            yield return KeyPress(kb, Key.W);
            Assert.AreEqual(start, rig.transform.position);
            var originalRight = right.localPosition;
            var originalLeft = left.localPosition;
            var rotation = eye.localRotation;
            yield return KeyPress(kb, Key.Digit1);
            yield return MoveMouse(mouse, new Vector2(60f, -40f), 2);
            yield return MoveMouse(mouse, Vector2.zero);
            Assert.Greater(Vector3.Distance(originalLeft, left.localPosition), .01f, "Left hand translation");
            Assert.AreEqual(originalRight, right.localPosition);
            Assert.AreEqual(rotation, eye.localRotation);
            yield return KeyPress(kb, Key.Digit2);
            var button = (RectTransform)GameObject.Find("StartExpBtn").transform;
            var target = button.TransformPoint(button.rect.center);
            yield return Aim(rig, mouse, target);
            Assert.AreEqual(rotation, eye.localRotation);
            yield return MoveMouse(mouse, Vector2.zero, 1);
            Assert.IsTrue(rig.TriggerHeld);
            yield return MoveMouse(mouse, Vector2.zero);
            Assert.IsFalse(rig.TriggerHeld);
            var bench = Object.FindAnyObjectByType<LabBenchController>();
            Assert.AreEqual(LessonStage.Stage1Guided, bench.Lesson.Stage);
            var notebook = Object.FindAnyObjectByType<VRWristNotebook>();
            notebook.ShowContextualTooltip(eye.position + eye.forward, "Bảng đen");
            var tooltip = GameObject.Find("VRContextualTooltip").transform;
            float nearScale = tooltip.localScale.x;
            notebook.ShowContextualTooltip(eye.position + eye.forward * 2f, "Bảng đen");
            Assert.AreEqual(nearScale * 2f, tooltip.localScale.x, .00001f, "Maintain angular size at 2 m");
            notebook.ShowContextualTooltip(Vector3.zero, string.Empty);
            yield return KeyPress(kb, Key.Tab);
            Assert.IsTrue(notebook.IsMenuOpen);
            yield return KeyPress(kb, Key.Tab);
            Assert.IsFalse(notebook.IsMenuOpen);
            var meter = Object.FindObjectsByType<InteractableObject>().First(o => o.DeviceKind == LabDeviceKind.Ammeter);
            yield return Aim(rig, mouse, meter.GetComponentInChildren<Collider>().bounds.center);
            bool initial = meter.IsReversedPolarity;
            yield return KeyPress(kb, Key.R);
            Assert.AreNotEqual(initial, meter.IsReversedPolarity, "Reverse on the table");
            yield return Aim(rig, mouse, meter.GetComponentInChildren<Collider>().bounds.center);
            yield return KeyPress(kb, Key.R);
            Assert.AreEqual(initial, meter.IsReversedPolarity, "Restore on the table");
            yield return Aim(rig, mouse, meter.GetComponentInChildren<Collider>().bounds.center);
            InputSystem.QueueStateEvent(kb, new KeyboardState(Key.G));
            yield return null;
            yield return null;
            Assert.IsTrue(rig.GripHeld);
            Assert.IsTrue(rig.GetComponent<QuestHandRayInteractor>().IsHandlingDevice, "Grip pickup");
            bool reversed = meter.IsReversedPolarity;
            for (int i = 0; i < 2; i++)
            {
                InputSystem.QueueStateEvent(kb, new KeyboardState(Key.G, Key.R));
                yield return null;
                yield return null;
                Assert.AreEqual(i == 0 ? !reversed : reversed, meter.IsReversedPolarity, "Secondary button while carrying");
                InputSystem.QueueStateEvent(kb, new KeyboardState(Key.G));
                yield return null;
                yield return null;
            }
            yield return Aim(rig, mouse, bench.FirstAmmeterSlotTransform.position);
            InputSystem.QueueStateEvent(kb, new KeyboardState());
            yield return null;
            yield return null;
            Assert.IsTrue(bench.IsInstalled(meter), "Release into A (1)");
            Assert.IsTrue(tooltip.gameObject.activeSelf, "Releasing should preserve the newer polarity message");
            Assert.Less(tooltip.localScale.x, nearScale * 1.5f, "Toasts must reset the distance-scaled tooltip");
            yield return Aim(rig, mouse, meter.GetComponentInChildren<Collider>().bounds.center);
            yield return KeyPress(kb, Key.E);
            Assert.AreEqual("Device inspector", Object.FindAnyObjectByType<QuestWorldHudAdapter>().ActiveDialog?.name);
            yield return KeyPress(kb, Key.Digit3);
            Assert.IsFalse(rig.GripHeld);
            // XRI ignores body mouse deltas during the first second of Play Mode.
            while (Time.time < 1.1f) yield return null;
            yield return MoveMouse(mouse, new Vector2(40, 20));
            Assert.Greater(Quaternion.Angle(rotation, eye.localRotation), 1f);
            var eyeBefore = eye.localRotation;
            var handBefore = right.localPosition;
            InputSystem.QueueStateEvent(kb, new KeyboardState(Key.Space));
            yield return null;
            yield return MoveMouse(mouse, new Vector2(75, -20));
            InputSystem.QueueStateEvent(kb, new KeyboardState());
            yield return null;
            yield return null;
            Assert.Greater(Quaternion.Angle(eyeBefore, eye.localRotation), 1f);
            Assert.Less(Vector3.Distance(handBefore, right.localPosition), .001f, "Head-only yaw must leave the hand in place");
            LabPlatform.UseDeviceSimulator = false;
            yield return LoadLab();
            Assert.IsFalse(InputSystem.devices.Any(d => d is XRSimulatedController || d is XRSimulatedHMD));
            Assert.IsTrue(Object.FindAnyObjectByType<FirstPersonController>().enabled);
        }

        // The driver submits mouse and keyboard events only. The simulator and the
        // right-hand ray must perform every placement, button press and repair.
        private static IEnumerator CompleteLesson(QuestVRRig rig, Keyboard kb, Mouse mouse)
        {
            var bench = Object.FindAnyObjectByType<LabBenchController>();
            var sim = bench.Lesson;
            var items = Object.FindObjectsByType<InteractableObject>();
            var ray = rig.GetComponent<QuestHandRayInteractor>();
            var notebook = Object.FindAnyObjectByType<VRWristNotebook>();
            var hud = Object.FindAnyObjectByType<QuestWorldHudAdapter>();
            var batteries = items.Where(o => o.DeviceKind == LabDeviceKind.Battery)
                .OrderBy(o => o.GetComponent<BatteryItem>().Voltage).ToArray();
            var ammeter = items.Single(o => o.DeviceKind == LabDeviceKind.Ammeter);
            var voltmeter = items.Single(o => o.DeviceKind == LabDeviceKind.Voltmeter);
            var jumper = items.Where(o => o.DeviceKind == LabDeviceKind.JumperWire)
                .OrderBy(o => (o.transform.position - rig.transform.position).sqrMagnitude).First();
            var lever = items.Single(o => o.DeviceKind == LabDeviceKind.Switch).transform.Find("LeverPivot/LeverHandle");
            var a1 = bench.FirstAmmeterSlotTransform;
            var a2 = bench.SecondAmmeterSlotTransform;
            var board = a1.parent;

            IEnumerator Trigger(Vector3 target)
            {
                yield return Aim(rig, mouse, target);
                yield return MoveMouse(mouse, Vector2.zero, 1);
                yield return MoveMouse(mouse, Vector2.zero);
            }

            IEnumerator Click(string name)
            {
                Canvas.ForceUpdateCanvases();
                var control = GameObject.Find(name);
                Assert.IsNotNull(control, $"Missing {name} at {sim.Stage}");
                var rect = (RectTransform)control.transform;
                yield return Trigger(rect.TransformPoint(rect.rect.center));
            }

            IEnumerator ToggleK()
            {
                bool closed = bench.IsSwitchClosed;
                yield return Trigger(lever.position);
                Assert.AreNotEqual(closed, bench.IsSwitchClosed, "Switch K");
            }

            IEnumerator Place(InteractableObject item, Transform slot)
            {
                yield return Aim(rig, mouse, item.GetComponentInChildren<Collider>().bounds.center);
                InputSystem.QueueStateEvent(kb, new KeyboardState(Key.G));
                yield return null;
                yield return null;
                Assert.IsTrue(ray.IsHandlingDevice, "Grip " + item.name);
                Assert.IsNotNull(GameObject.Find("VRContextualTooltip"), "Pickup prompt");
                yield return Aim(rig, mouse, slot == null ? item.HomePosition : slot.position);
                InputSystem.QueueStateEvent(kb, new KeyboardState());
                yield return null;
                yield return null;
                Assert.IsFalse(ray.IsHandlingDevice);
                notebook.ShowContextualTooltip(Vector3.zero, string.Empty);
                Assert.IsNull(GameObject.Find("VRContextualTooltip"), "Placement must dismiss the pickup prompt");
                Assert.AreEqual(slot != null, bench.IsInstalled(item), $"Release {item.name} at {slot}");
                if (slot != null) Assert.Less(Vector3.Distance(item.transform.position, slot.position), .01f);
            }

            IEnumerator SelectBattery(int index)
            {
                var battery = batteries[index];
                if (bench.ActiveBattery == battery.GetComponent<BatteryItem>()) yield break;
                yield return Trigger(battery.GetComponentInChildren<Collider>().bounds.center);
                Assert.AreSame(battery.GetComponent<BatteryItem>(), bench.ActiveBattery, "Battery " + index);
            }

            IEnumerator Swap()
            {
                yield return Place(jumper, null);
                bool first = bench.BuildSnapshot().AmmeterAtPos1;
                yield return Place(ammeter, first ? a2 : a1);
                yield return Place(jumper, first ? a1 : a2);
            }

            IEnumerator OpenSheet()
            {
                yield return KeyPress(kb, Key.Tab);
                yield return Click("OpenReportBtn");
                Assert.AreEqual("ReportOverlay", hud.ActiveDialog?.name);
            }

            IEnumerator Record(ReportCellId cell, string reading)
            {
                var evaluation = sim.LatestEvaluation;
                Assert.IsTrue(evaluation.CanRecord, evaluation.StatusMessage);
                Assert.AreEqual(cell, evaluation.TargetCell);
                int count = sim.RecordedValues.Count;
                yield return OpenSheet();
                Assert.IsNull(GameObject.Find("OpenReport"), "The bench shortcut must hide behind the sheet");
                if (count == 0)
                {
                    yield return Click("Key_9");
                    yield return Click("Key_C");
                }
                foreach (char digit in reading) yield return Click("Key_" + digit);
                yield return Click("Ghi số đo");
                Assert.AreEqual(count + 1, sim.RecordedValues.Count, $"Record {cell} = {reading}");
                Assert.AreEqual(decimal.Parse(reading.Replace(',', '.'), System.Globalization.CultureInfo.InvariantCulture),
                    sim.RecordedValues[cell], cell.ToString());
                Debug.Log($"[XRFull] {count + 1}/10 {cell} = {reading}");
                if (count == 1) yield return Click("Tiếp tục chặng 2");
                else if (count < 9) yield return Click("Đóng");
                Assert.IsNull(hud.ActiveDialog);
            }

            IEnumerator MeasureCurrent(int battery, ReportCellId cell, string reading)
            {
                yield return SelectBattery(battery);
                var bulb = bench.LampBulbTransform.GetComponent<Renderer>().sharedMaterial;
                Assert.IsTrue(bulb.IsKeywordEnabled("_EMISSION"));
                Assert.AreEqual(0f, bulb.GetColor("_EmissionColor").maxColorComponent);
                yield return ToggleK();
                Assert.Greater(bulb.GetColor("_EmissionColor").maxColorComponent, 0f);
                yield return Record(cell, reading);
                yield return ToggleK();
                Assert.AreEqual(0f, bulb.GetColor("_EmissionColor").maxColorComponent);
            }

            yield return KeyPress(kb, Key.Digit2);
            yield return Click("StartExpBtn");
            Assert.AreEqual(LessonStage.Stage1Guided, sim.Stage);
            yield return Place(jumper, a2);
            yield return Place(ammeter, a1);
            yield return MeasureCurrent(0, ReportCellId.I_B0_Pos1, "0,13");
            yield return Swap();
            yield return MeasureCurrent(0, ReportCellId.I_B0_Pos2, "0,13");
            yield return MeasureCurrent(1, ReportCellId.I_B1_Pos2, "0,25");
            yield return MeasureCurrent(2, ReportCellId.I_B2_Pos2, "0,50");
            yield return Swap();
            yield return MeasureCurrent(2, ReportCellId.I_B2_Pos1, "0,50");
            yield return MeasureCurrent(1, ReportCellId.I_B1_Pos1, "0,25");

            yield return Place(voltmeter, board.Find("Slot_Voltmeter_Source"));
            yield return Record(ReportCellId.U_B_Source, "3,0");
            yield return SelectBattery(0);
            yield return Record(ReportCellId.U_A_Source, "1,5");
            yield return Place(voltmeter, board.Find("Slot_Voltmeter"));
            Assert.IsFalse(sim.LatestEvaluation.CanRecord, "Lamp with K open");
            yield return OpenSheet();
            Assert.IsNull(GameObject.Find("Key_0"));
            yield return Click("Đóng");
            Assert.AreEqual(8, sim.RecordedValues.Count);
            yield return ToggleK();
            yield return Record(ReportCellId.U_A_Lamp, "1,5");
            yield return ToggleK();
            yield return SelectBattery(1);
            yield return ToggleK();
            yield return Record(ReportCellId.U_B_Lamp, "3,0");

            Assert.AreEqual(LessonStage.Stage3FaultFinding, sim.Stage);
            void CheckDiagnosisPanel()
            {
                Canvas.ForceUpdateCanvases();
                Assert.IsNull(hud.ActiveDialog, "Repairing the circuit must remain possible");
                var eye = rig.RigCamera.transform;
                foreach (string name in new[] { "FaultPanel", "Diag_0", "Diag_1", "Diag_2" })
                {
                    var rt = (RectTransform)GameObject.Find(name).transform;
                    var center = rt.TransformPoint(rt.rect.center);
                    Assert.Less(Vector3.Distance(eye.position, center), 1.5f, name);
                    Assert.Greater(Vector3.Dot(center - eye.position, eye.forward), 0f, name);
                }
            }
            CheckDiagnosisPanel();
            yield return KeyPress(kb, Key.H);
            CheckDiagnosisPanel();
            yield return OpenSheet();
            Assert.IsNull(GameObject.Find("Key_0"));
            Assert.IsNull(GameObject.Find("FaultPanel"));
            yield return Click("Đóng");
            CheckDiagnosisPanel();
            for (int fault = 0; fault < 4; fault++)
            {
                yield return Click("Diag_" + sim.GetCurrentFaultPreset().CorrectDiagnosisIndex);
                if (bench.IsSwitchClosed) yield return ToggleK();
                if (fault == 1 || fault == 2)
                {
                    var meter = fault == 1 ? ammeter : voltmeter;
                    yield return Aim(rig, mouse, meter.GetComponentInChildren<Collider>().bounds.center);
                    yield return KeyPress(kb, Key.R);
                    Assert.IsFalse(meter.IsReversedPolarity);
                }
                if (fault == 3)
                    yield return Place(items.Single(o => o.DeviceKind == LabDeviceKind.Lamp), board.Find("Slot_Lamp"));
                yield return ToggleK();
                yield return Click("ConfirmFaultBtn");
                Assert.AreEqual(fault + 1, sim.FaultFixedCount);
                if (fault < 3) yield return Click("CloseSol");
            }

            for (int i = 0; i < 3; i++)
            {
                Assert.AreEqual(LessonStage.Quiz, sim.Stage);
                yield return Click("Option_" + sim.GetCurrentQuizQuestion().CorrectIndex);
                Assert.AreEqual(i + 1, sim.QuizCorrectCount);
                if (i < 2) yield return Click("ModalBtn");
            }
            Assert.AreEqual(LessonStage.Results, sim.Stage);
            Assert.AreEqual(10, sim.RecordedValues.Count);
            Assert.AreEqual(0, sim.HintCount);
            Assert.AreEqual(100, sim.CalculateScore().TotalScore);
            Assert.IsNotNull(GameObject.Find("ResultDiagramsRow"));
            Assert.IsNull(GameObject.Find("OpenReport"), "No bench shortcut on top of results");
            Debug.Log("[XRFull] PASS 10/10, 4/4 faults, 3/3 quiz, 100/100");

            // The rightmost results button replays with the current parameters.
            var replay = hud.ActiveDialog.GetComponentsInChildren<RectTransform>()
                .Where(t => t.name == "ModalBtn").OrderBy(t => t.anchorMin.x).Last();
            yield return Trigger(replay.TransformPoint(replay.rect.center));
            Assert.AreEqual(LessonStage.Stage1Guided, sim.Stage);
            Assert.IsEmpty(sim.RecordedValues);
            Assert.AreEqual(0, sim.FaultFixedCount);
            Assert.AreEqual(0, sim.QuizCorrectCount);
            Assert.IsNull(hud.ActiveDialog);
        }
    }
}
