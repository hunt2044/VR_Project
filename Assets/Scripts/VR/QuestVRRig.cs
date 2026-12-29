using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR;
using XRInputDevice = UnityEngine.XR.InputDevice;
using CommonUsages = UnityEngine.XR.CommonUsages;

namespace Bai25.VR
{
    [DefaultExecutionOrder(-100)]
    public sealed partial class QuestVRRig : MonoBehaviour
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

        internal Vector3 LaserOrigin => _rightHand.TransformPoint(new Vector3(0f, 0.004f, 0.095f));
        internal Ray InteractionRay => new Ray(LaserOrigin, _rightHand.forward);

        private bool _prevPrimary;
        private bool _prevSecondary;
        private bool _prevMenu;

        public Transform RightHandTransform => _rightHand;
        public Transform LeftHandTransform => _leftHand;
        public VRHandModel RightHandModel => _rightHandModel;
        public Camera RigCamera => _mainCamera;
        public bool IsRealHeadsetActive => _isXrActive;
        internal TrackingOriginModeFlags? TrackedOrigin { get; private set; }

        public bool TriggerHeld { get; private set; }
        public bool TriggerDown { get; private set; }
        public bool GripHeld { get; private set; }
        public bool GripDown { get; private set; }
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
        }

        private void Start()
        {
            RefreshXrActiveState();
#if UNITY_EDITOR
            if (!_isXrActive && Bai25.Player.LabPlatform.UseDeviceSimulator)
                StartDeviceSimulator();
#endif
            _cameraOffset.localPosition = Vector3.up * standingEyeHeight;
        }

        private void Update()
        {
            RefreshXrActiveState();
            if (_isXrActive) UpdateRealQuestInput();
#if UNITY_EDITOR
            else if (_simulator != null) ReadDeviceSimulator();
#endif
            else ApplyButtonEdges(false, false, false, false, false);
        }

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
            TriggerDown = trig && !TriggerHeld;
            TriggerHeld = trig;
            GripDown = grip && !GripHeld;
            GripHeld = grip;
            PrimaryADown = btnA && !_prevPrimary;
            SecondaryBDown = btnB && !_prevSecondary;
            MenuDown = menu && !_prevMenu;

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
