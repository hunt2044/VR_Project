using System.Linq;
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
    }
}
