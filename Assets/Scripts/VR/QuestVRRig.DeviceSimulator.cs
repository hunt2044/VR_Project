#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR.Interaction.Toolkit.Inputs.Simulation;

// XRI 3.6 still ships the legacy XR Device Simulator. Keep this adapter Editor-only.
#pragma warning disable CS0618
namespace Bai25.VR
{
    public sealed partial class QuestVRRig
    {
        private XRDeviceSimulator _simulator;
        private InputActionAsset _bindings;
        private readonly List<InputActionReference> _actions = new();
        private XRSimulatedHMD _head;
        private float _bodyYaw, _previousEyeYaw;
        private XRSimulatedController _left, _right;

        private void StartDeviceSimulator()
        {
            var root = new GameObject("XR Device Simulator");
            root.SetActive(false);
            root.transform.SetParent(transform, false);
            root.AddComponent<SimulatedDeviceLifecycleManager>().removeOtherHMDDevices = false;
            _simulator = root.AddComponent<XRDeviceSimulator>();
            _simulator.cameraTransform = _mainCamera.transform;
            _bindings = ScriptableObject.CreateInstance<InputActionAsset>();
            var map = _bindings.AddActionMap("Lab XR");
            InputActionReference Bind(string name, string path, InputActionType type = InputActionType.Button)
            {
                var reference = InputActionReference.Create(map.AddAction(name, type, path));
                _actions.Add(reference);
                return reference;
            }

            var left = Bind("Left", "<Keyboard>/1");
            var right = Bind("Right", "<Keyboard>/2");
            var body = Bind("Body", "<Keyboard>/3");
            var head = Bind("Head", "<Keyboard>/space");
            var delta = Bind("Rotate", "<Mouse>/delta", InputActionType.Value);
            var scroll = Bind("Depth", "<Mouse>/scroll", InputActionType.Value);
            var translate = Bind("Translate", "<Mouse>/rightButton");
            var trigger = Bind("Trigger", "<Mouse>/leftButton");
            var grip = Bind("Grip", "<Keyboard>/g");
            grip.action.AddBinding("<Mouse>/middleButton");
            var primary = Bind("Inspect", "<Keyboard>/e");
            var secondary = Bind("Reverse", "<Keyboard>/r");
            var reset = Bind("Reset", "<Keyboard>/backspace");
            var cursor = Bind("Lock", "<Keyboard>/l");

            _simulator.deviceSimulatorActionAsset = _bindings;
            _simulator.controllerActionAsset = _bindings;
            _simulator.handActionAsset = _bindings;
            root.SetActive(true);
            // XRI property setters subscribe immediately. Assign after OnEnable to avoid double toggles.
            _simulator.toggleManipulateLeftAction = left;
            _simulator.toggleManipulateRightAction = right;
            _simulator.toggleManipulateBodyAction = body;
            _simulator.manipulateHeadAction = head;
            _simulator.mouseDeltaAction = delta;
            _simulator.mouseScrollAction = scroll;
            _simulator.negateModeAction = translate;
            _simulator.triggerAction = trigger;
            _simulator.gripAction = grip;
            _simulator.primaryButtonAction = primary;
            _simulator.secondaryButtonAction = secondary;
            _simulator.resetAction = reset;
            _simulator.toggleCursorLockAction = cursor;
            _simulator.mouseXRotateSensitivity = _simulator.mouseYRotateSensitivity = 0.12f;
            _simulator.mouseScrollRotateSensitivity = 0f;
            _simulator.mouseScrollTranslateSensitivity = 0.00025f;
            _simulator.mouseXTranslateSensitivity = _simulator.mouseYTranslateSensitivity = 0.001f;
            FindSimulatedDevices();
            PrimeSimulatorCamera();
        }

        // On a cold Editor start the first camera render can lack room lighting.
        // Prime just the simulated view, leaving the Game view and XR targets intact.
        private void PrimeSimulatorCamera()
        {
            if (SystemInfo.graphicsDeviceType == UnityEngine.Rendering.GraphicsDeviceType.Null) return;
            var previous = _mainCamera.targetTexture;
            var active = RenderTexture.active;
            var preview = RenderTexture.GetTemporary(128, 80, 24);
            try
            {
                _mainCamera.targetTexture = preview;
                _mainCamera.Render();
            }
            finally
            {
                _mainCamera.targetTexture = previous;
                RenderTexture.active = active;
                RenderTexture.ReleaseTemporary(preview);
            }
        }

        private bool DevicesReady => _head?.added == true && _left?.added == true && _right?.added == true;

        private void FindSimulatedDevices()
        {
            foreach (var device in InputSystem.devices)
            {
                if (device is XRSimulatedHMD hmd) _head = hmd;
                if (device is not XRSimulatedController controller) continue;
                foreach (var usage in controller.usages)
                {
                    if (usage == CommonUsages.LeftHand) _left = controller;
                    if (usage == CommonUsages.RightHand) _right = controller;
                }
            }
        }

        private void ReadDeviceSimulator()
        {
            if (!DevicesReady)
                FindSimulatedDevices();
            if (!DevicesReady)
            {
                ApplyButtonEdges(false, false, false, false, false);
                return;
            }

            _mainCamera.transform.SetLocalPositionAndRotation(_head.centerEyePosition.ReadValue(), _head.centerEyeRotation.ReadValue());
            // XRI starts only 10 cm either side of the eyes. Rest the lab's sleeved hands
            // below the configuration card while preserving the simulated pose deltas.
            // Space rotates the headset independently. Only follow yaw while rotating the whole body.
            float eyeYaw = _mainCamera.transform.localEulerAngles.y;
            if (_simulator.manipulatingFPS)
            {
                if (_simulator.resetAction.action.IsPressed()) _bodyYaw = 0f;
                else _bodyYaw += Mathf.DeltaAngle(_previousEyeYaw, eyeYaw);
            }
            _previousEyeYaw = eyeYaw;
            var yaw = Quaternion.Euler(0f, _bodyYaw, 0f);
            _leftHand.SetLocalPositionAndRotation(_left.devicePosition.ReadValue() + yaw * new Vector3(-.19f, -.19f, .08f),
                _left.deviceRotation.ReadValue());
            _rightHand.SetLocalPositionAndRotation(_right.devicePosition.ReadValue() + yaw * new Vector3(.19f, -.19f, .08f),
                _right.deviceRotation.ReadValue());
            _leftHandModel.SetPose(_left.gripButton.isPressed ? VRHandPose.Grab : VRHandPose.Relaxed);

            // Keep walking subject to the bench's collision and modal rules.
            var kb = Keyboard.current;
            if (kb != null)
            {
                MoveRig(new Vector2(kb.dKey.ReadValue() - kb.aKey.ReadValue(), kb.wKey.ReadValue() - kb.sKey.ReadValue()));
                HandleSnapTurn(kb.rightArrowKey.ReadValue() - kb.leftArrowKey.ReadValue());
            }

            // XRI retains button states on an unselected controller. Never leave the lesson holding an item.
            bool active = _simulator.manipulatingRightController;
            ApplyButtonEdges(active && _right.triggerButton.isPressed, active && _right.gripButton.isPressed,
                active && _right.primaryButton.isPressed, active && _right.secondaryButton.isPressed,
                kb != null && kb.hKey.isPressed);
        }

        private void OnGUI()
        {
            if (_simulator == null || _isXrActive || Event.current.type != EventType.Repaint) return;
            string target = _simulator.manipulatingRightController ? "Tay phải" :
                _simulator.manipulatingLeftController ? "Tay trái" : "Cả người";
            GUI.Box(new Rect(6, 6, Mathf.Min(414, Screen.width - 12), 44),
                $"XR · {target}   |   1 Trái    2 Phải    3 Cả người    L Khóa chuột\n" +
                "2 → Nhấp để chọn · G Cầm · E Xem · R Đảo cực · Tab Menu");
        }

        private void OnDestroy()
        {
            if (_bindings == null) return;
            _bindings.Disable();
            foreach (var action in _actions) Destroy(action);
            Destroy(_bindings);
        }
    }
}
#pragma warning restore CS0618
#endif
