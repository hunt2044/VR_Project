using System.Collections;
using Bai25.Interaction;
using Bai25.Lab;
using Bai25.Player;
using Bai25.UI;
using Bai25.VR;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Bai25.Tests
{
    public class LabPlatformTests
    {
        [UnityTest]
        public IEnumerator SharedScene_UsesOneControllerAndStartsWithParameters()
        {
            yield return new EnterPlayMode();
            yield return CheckStartup(false);
            yield return CheckStartup(true);
        }

        [UnityTearDown]
        public IEnumerator RestoreEditor()
        {
            if (Application.isPlaying) yield return new ExitPlayMode();
        }

        private static IEnumerator CheckStartup(bool simulate)
        {
            bool devices = LabPlatform.UseDeviceSimulator;
            try
            {
                LabPlatform.UseDeviceSimulator = simulate;
                var loading = EditorSceneManager.LoadSceneAsyncInPlayMode("Assets/Scenes/LabLesson25.unity",
                    new LoadSceneParameters(LoadSceneMode.Single));
                float deadline = Time.realtimeSinceStartup + 30f;
                while (!loading.isDone || GameObject.Find("StartExpBtn") == null)
                {
                    Assert.Less(Time.realtimeSinceStartup, deadline, "Configuration did not open after loading the lab.");
                    yield return null;
                }
                yield return null;

                var platform = Object.FindAnyObjectByType<LabPlatform>();
                Assert.IsNotNull(platform);
                var rig = platform.GetComponent<QuestVRRig>();
                var hud = Object.FindAnyObjectByType<CrosshairHUD>();
                var adapter = hud.GetComponent<QuestWorldHudAdapter>();
                bool quest = simulate || rig.IsRealHeadsetActive;
                Assert.AreEqual(quest, rig.enabled);
                Assert.AreEqual(quest, platform.GetComponent<QuestHandRayInteractor>().enabled);
                Assert.AreEqual(!quest, platform.GetComponent<FirstPersonController>().enabled);
                Assert.AreEqual(!quest, platform.GetComponent<PlayerInteractor>().enabled);
                Assert.IsTrue(platform.ActiveInteractor.isActiveAndEnabled);
                Assert.AreEqual(quest, platform.ActiveInteractor is QuestHandRayInteractor);
                Assert.AreEqual(quest, adapter.enabled);
                Assert.AreEqual(quest, adapter.HudCanvas.renderMode == RenderMode.WorldSpace);
                Assert.AreEqual(quest, platform.transform.Find("CameraOffset") != null);
                Assert.AreEqual(quest, hud.transform.Find("ReportOverlay/VR_Numpad") != null);
                Assert.IsTrue(platform.GetComponent<VRClassroomProps>().enabled);
                CheckEraserHighlight();
                Assert.AreEqual(LessonStage.ConfigureParams, Object.FindAnyObjectByType<LabBenchController>().Lesson.Stage);
                Assert.IsNotNull(GameObject.Find("StartExpBtn"));
                Assert.IsNull(GameObject.Find("Prop_LabBenchCover"));
                Assert.IsNull(GameObject.Find("VRWelcomePopupCanvas"));
                if (quest)
                {
                    Assert.AreEqual("LessonModal", adapter.ActiveDialog.name);
                    if (simulate && !rig.IsRealHeadsetActive)
                        CheckPanelClearance(adapter, rig.RigCamera.transform);
                }
            }
            finally
            {
                LabPlatform.UseDeviceSimulator = devices;
            }
        }

        private static void CheckEraserHighlight()
        {
            var eraser = GameObject.Find("Prop_BlackboardEraser").GetComponent<VRPropInteractable>();
            var parts = eraser.GetComponentsInChildren<Renderer>();
            Assert.IsNotEmpty(parts);
            eraser.SetHighlighted(true);
            foreach (var part in parts)
            {
                var material = part.sharedMaterial;
                Assert.IsFalse(material.IsKeywordEnabled("_EMISSION"), part.name);
                Assert.AreEqual(0f, material.GetColor("_EmissionColor").maxColorComponent, part.name);
            }
            eraser.SetHighlighted(false);
        }

        private static void CheckPanelClearance(QuestWorldHudAdapter adapter, Transform head)
        {
            var board = GameObject.Find("Prop_ChalkDrawSurface").transform;
            var panel = adapter.HudCanvas.transform;
            Vector3 originalPosition = head.position;
            Quaternion originalRotation = head.rotation;
            try
            {
                head.SetPositionAndRotation(board.position - Vector3.forward * 2f, Quaternion.identity);
                adapter.ToggleOrRecenter(head);
                float fullSize = panel.localScale.x;
                float fullDistance = panel.position.z - head.position.z;

                head.position = board.position - Vector3.forward * 0.9f;
                adapter.ToggleOrRecenter(head);
                float nearDistance = panel.position.z - head.position.z;
                Assert.That(nearDistance, Is.InRange(0.7f, 0.89f), "The guide should stay in front of the chalkboard.");
                Assert.AreEqual(fullSize / fullDistance, panel.localScale.x / nearDistance, 0.000001f);
                adapter.ToggleOrRecenter(head);
                Assert.AreEqual(nearDistance, panel.position.z - head.position.z, 0.0001f);
            }
            finally
            {
                head.SetPositionAndRotation(originalPosition, originalRotation);
                adapter.ToggleOrRecenter(head);
            }
        }
    }
}
