using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR;
using XRInputDevice = UnityEngine.XR.InputDevice;
using CommonUsages = UnityEngine.XR.CommonUsages;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace Bai25.VR
{
    [DefaultExecutionOrder(-100)]
    public sealed class QuestVRRig : MonoBehaviour
    {
        [SerializeField] private float moveSpeed = 2.2f;
        [SerializeField] private float snapTurnAngle = 30f;
        [SerializeField] private float standingEyeHeight = 1.60f;

        private CharacterController _cc;
        private Transform _cameraOffset;
        private Camera _mainCamera;
        private Transform _leftHand;
        private Transform _rightHand;
        private VRHandModel _leftHandModel;
        private VRHandModel _rightHandModel;

        private bool _isXrActive;
        private bool _snapTurnReady = true;
        private float _simYaw;
        private float _simPitch = 10f;
        private Vector2 _simHandOffset;
        private Ray? _simulatorRay;

        internal Vector3 LaserOrigin => _rightHand.TransformPoint(new Vector3(0f, 0.004f, 0.095f));
        internal Ray InteractionRay => _simulatorRay ?? new Ray(LaserOrigin, _rightHand.forward);

        private bool _prevTrigger;
        private bool _prevGrip;
        private bool _prevPrimary;
        private bool _prevSecondary;
        private bool _prevMenu;

        public Transform RightHandTransform => _rightHand;
        public Transform LeftHandTransform => _leftHand;
        public VRHandModel RightHandModel => _rightHandModel;
        public VRHandModel LeftHandModel => _leftHandModel;
        public Camera RigCamera => _mainCamera;
        public bool IsRealHeadsetActive => _isXrActive;
        internal TrackingOriginModeFlags? TrackedOrigin { get; private set; }

        public bool TriggerHeld { get; private set; }
        public bool TriggerDown { get; private set; }
        public bool GripHeld { get; private set; }
        public bool GripDown { get; private set; }
        public bool GripUp { get; private set; }
        public bool PrimaryADown { get; private set; }
        public bool SecondaryBDown { get; private set; }
        public bool MenuDown { get; private set; }

        private VRWristNotebook _dialogs;
        internal void BindDialogs(VRWristNotebook dialogs) => _dialogs = dialogs;
        private bool DialogOpen => _dialogs != null && _dialogs.HasDialog;

        private void Awake()
        {
            if (!enabled) return;
            _cc = GetComponent<CharacterController>();
            if (_cc == null)
            {
                _cc = gameObject.AddComponent<CharacterController>();
                _cc.height = 1.7f;
                _cc.radius = 0.30f;
                _cc.center = new Vector3(0f, 0.85f, 0f);
            }

            _cameraOffset = transform.Find("CameraOffset");
            if (_cameraOffset == null)
            {
                var go = new GameObject("CameraOffset");
                go.transform.SetParent(transform, false);
                _cameraOffset = go.transform;
            }

            _mainCamera = GetComponentInChildren<Camera>(true) ?? Camera.main;
            if (_mainCamera != null && _mainCamera.transform.parent != _cameraOffset)
            {
                _mainCamera.transform.SetParent(_cameraOffset, false);
                _mainCamera.transform.localPosition = Vector3.zero;
                _mainCamera.transform.localRotation = Quaternion.identity;
            }

            _leftHand = EnsureArticulatedHand("LeftHand", isRight: false, out _leftHandModel);
            _rightHand = EnsureArticulatedHand("RightHand", isRight: true, out _rightHandModel);
            _simYaw = transform.eulerAngles.y;
        }

        private void Start()
        {
            RefreshXrActiveState();
            _cameraOffset.localPosition = Vector3.up * standingEyeHeight;
        }

        private void Update()
        {
            RefreshXrActiveState();
            if (_isXrActive)
            {
                _simulatorRay = null;
                UpdateRealQuestInput();
            }
            else UpdateDesktopSimulatorInput();
        }

        private void OnDisable() => _simulatorRay = null;

        private static readonly List<XRDisplaySubsystem> Displays = new List<XRDisplaySubsystem>();

        internal static bool HasRunningDisplay()
        {
            SubsystemManager.GetSubsystems(Displays);
            foreach (var display in Displays)
                if (display.running) return true;
            return false;
        }

        private void RefreshXrActiveState() => _isXrActive = HasRunningDisplay();

        private void UpdateRealQuestInput()
        {
            XRInputDevice head = InputDevices.GetDeviceAtXRNode(XRNode.Head);
            XRInputDevice left = InputDevices.GetDeviceAtXRNode(XRNode.LeftHand);
            XRInputDevice right = InputDevices.GetDeviceAtXRNode(XRNode.RightHand);

            if (head.isValid && _mainCamera != null &&
                (!head.TryGetFeatureValue(CommonUsages.isTracked, out bool tracked) || tracked) &&
                head.TryGetFeatureValue(CommonUsages.devicePosition, out Vector3 hPos) &&
                head.TryGetFeatureValue(CommonUsages.deviceRotation, out Quaternion hRot))
            {
                // Floor poses already include the wearer's height. Device poses are eye-relative.
                var origin = head.subsystem?.GetTrackingOriginMode() ?? TrackingOriginModeFlags.Unknown;
                if (TrackedOrigin != origin)
                {
                    TrackedOrigin = origin;
                    bool needsHeight = origin is TrackingOriginModeFlags.Device or TrackingOriginModeFlags.Unbounded;
                    _cameraOffset.localPosition = needsHeight ? Vector3.up * standingEyeHeight : Vector3.zero;
                }
                _mainCamera.transform.SetLocalPositionAndRotation(hPos, hRot);
            }

            UpdateTrackedHand(left, _leftHand, new Vector3(-0.24f, -0.26f, 0.36f));
            UpdateTrackedHand(right, _rightHand, new Vector3(0.24f, -0.24f, 0.38f));

            Vector2 moveAxis = Vector2.zero;
            left.TryGetFeatureValue(CommonUsages.primary2DAxis, out moveAxis);
            MoveRig(moveAxis);

            Vector2 turnAxis = Vector2.zero;
            right.TryGetFeatureValue(CommonUsages.primary2DAxis, out turnAxis);
            HandleSnapTurn(turnAxis.x);

            right.TryGetFeatureValue(CommonUsages.triggerButton, out bool trig);
            right.TryGetFeatureValue(CommonUsages.gripButton, out bool grip);
            right.TryGetFeatureValue(CommonUsages.primaryButton, out bool btnA);
            right.TryGetFeatureValue(CommonUsages.secondaryButton, out bool btnB);
            left.TryGetFeatureValue(CommonUsages.menuButton, out bool menu);
            if (!menu) left.TryGetFeatureValue(CommonUsages.primaryButton, out menu);

            ApplyButtonEdges(trig, grip, btnA, btnB, menu);
        }

        private void UpdateTrackedHand(XRInputDevice dev, Transform hand, Vector3 fallbackOffset)
        {
            if (hand == null) return;
            if (dev.isValid && dev.TryGetFeatureValue(CommonUsages.devicePosition, out Vector3 pos) &&
                dev.TryGetFeatureValue(CommonUsages.deviceRotation, out Quaternion rot))
            {
                hand.localPosition = pos;
                hand.localRotation = rot;
            }
            else if (_mainCamera != null)
            {
                hand.position = _mainCamera.transform.TransformPoint(fallbackOffset);
                hand.rotation = _mainCamera.transform.rotation;
            }
        }

        private void UpdateDesktopSimulatorInput()
        {
            TrackedOrigin = null;
            _cameraOffset.localPosition = Vector3.up * standingEyeHeight;
            Vector2 move = Vector2.zero;
            float turnX = 0f;
            bool trig = false, grip = false, btnA = false, btnB = false, menu = false;

#if ENABLE_INPUT_SYSTEM
            Keyboard kb = Keyboard.current;
            Mouse ms = Mouse.current;
            if (kb != null)
            {
                if (kb.wKey.isPressed) move.y += 1f;
                if (kb.sKey.isPressed) move.y -= 1f;
                if (kb.dKey.isPressed) move.x += 1f;
                if (kb.aKey.isPressed) move.x -= 1f;
                if (kb.qKey.isPressed || kb.leftArrowKey.isPressed) turnX -= 1f;
                if (kb.zKey.isPressed || kb.rightArrowKey.isPressed) turnX += 1f;
                grip = kb.gKey.isPressed;
                btnA = kb.eKey.isPressed;
                btnB = kb.rKey.isPressed;
                menu = kb.hKey.isPressed;
            }
            if (ms != null)
            {
                trig = ms.leftButton.isPressed;
                if (ms.rightButton.isPressed)
                {
                    Vector2 delta = ms.delta.ReadValue();
                    _simYaw += delta.x * 0.22f;
                    _simPitch = Mathf.Clamp(_simPitch - delta.y * 0.22f, -65f, 70f);
                }
                else
                {
                    UpdatePointer(ms.position.ReadValue());
                }
                if (ms.middleButton.isPressed) grip = true;
            }
#else
            move.x = Input.GetAxisRaw("Horizontal");
            move.y = Input.GetAxisRaw("Vertical");
            if (Input.GetKey(KeyCode.Q)) turnX -= 1f;
            if (Input.GetKey(KeyCode.Z)) turnX += 1f;
            trig = Input.GetMouseButton(0);
            grip = Input.GetKey(KeyCode.G) || Input.GetMouseButton(2);
            btnA = Input.GetKey(KeyCode.E);
            btnB = Input.GetKey(KeyCode.R);
            menu = Input.GetKey(KeyCode.H);
            if (Input.GetMouseButton(1))
            {
                _simYaw += Input.GetAxis("Mouse X") * 2.5f;
                _simPitch = Mathf.Clamp(_simPitch - Input.GetAxis("Mouse Y") * 2.5f, -65f, 70f);
            }
            else UpdatePointer(Input.mousePosition);
#endif

            transform.rotation = Quaternion.Euler(0f, _simYaw, 0f);
            if (_mainCamera != null)
            {
                _mainCamera.transform.localPosition = Vector3.zero;
                _mainCamera.transform.localRotation = Quaternion.Euler(_simPitch, 0f, 0f);
            }

            MoveRig(move);
            HandleSnapTurn(turnX);

            if (_mainCamera != null)
            {
                Transform cam = _mainCamera.transform;
                _leftHand.position = cam.TransformPoint(new Vector3(-0.27f, -0.25f, 0.44f));
                _leftHand.rotation = cam.rotation * Quaternion.Euler(14f, 22f, -12f);

                Vector3 rLocal = new Vector3(0.24f + _simHandOffset.x * 0.14f, -0.21f + _simHandOffset.y * 0.10f, 0.45f);
                _rightHand.position = cam.TransformPoint(rLocal);
                // Project the actual cursor so every button and device is reachable regardless of aspect ratio.
                // The visible laser still starts on the hand, like a tracked controller.
                Ray pointer = _mainCamera.ViewportPointToRay((_simHandOffset + Vector2.one) * .5f);
                _simulatorRay = pointer;
                _rightHand.rotation = Quaternion.LookRotation(pointer.GetPoint(1.45f) - _rightHand.position, cam.up);
            }

            ApplyButtonEdges(trig, grip, btnA, btnB, menu);
        }

        private void UpdatePointer(Vector2 position)
        {
            if (_mainCamera == null) return;
            Vector3 view = _mainCamera.ScreenToViewportPoint(position);
            _simHandOffset = new Vector2(Mathf.Clamp01(view.x), Mathf.Clamp01(view.y)) * 2f - Vector2.one;
        }

        private void MoveRig(Vector2 axis)
        {
            if (DialogOpen || _cc == null || _mainCamera == null) return;
            Vector3 fwd = _mainCamera.transform.forward;
            fwd.y = 0f;
            if (fwd.sqrMagnitude > 0.001f) fwd.Normalize();
            Vector3 right = _mainCamera.transform.right;
            right.y = 0f;
            if (right.sqrMagnitude > 0.001f) right.Normalize();

            Vector3 motion = (fwd * axis.y + right * axis.x) * moveSpeed;
            motion.y = -3.5f;
            _cc.Move(motion * Time.deltaTime);
        }

        private void HandleSnapTurn(float turnX)
        {
            if (DialogOpen) return;
            if (Mathf.Abs(turnX) > 0.65f)
            {
                if (_snapTurnReady)
                {
                    float delta = Mathf.Sign(turnX) * snapTurnAngle;
                    _simYaw += delta;
                    transform.Rotate(Vector3.up, delta, Space.World);
                    _snapTurnReady = false;
                }
            }
            else if (Mathf.Abs(turnX) < 0.25f)
            {
                _snapTurnReady = true;
            }
        }

        private void ApplyButtonEdges(bool trig, bool grip, bool btnA, bool btnB, bool menu)
        {
            TriggerDown = trig && !_prevTrigger;
            TriggerHeld = trig;
            GripDown = grip && !_prevGrip;
            GripUp = !grip && _prevGrip;
            GripHeld = grip;
            PrimaryADown = btnA && !_prevPrimary;
            SecondaryBDown = btnB && !_prevSecondary;
            MenuDown = menu && !_prevMenu;

            _prevTrigger = trig;
            _prevGrip = grip;
            _prevPrimary = btnA;
            _prevSecondary = btnB;
            _prevMenu = menu;
        }

        private Transform EnsureArticulatedHand(string name, bool isRight, out VRHandModel model)
        {
            Transform existing = _cameraOffset.Find(name);
            if (existing != null)
            {
                model = existing.GetComponent<VRHandModel>() ?? existing.gameObject.AddComponent<VRHandModel>();
                return existing;
            }

            var root = new GameObject(name);
            root.transform.SetParent(_cameraOffset, false);
            model = root.AddComponent<VRHandModel>();
            model.Build(isRight);
            return root.transform;
        }
    }
}
