using Bai25.Player;
using Bai25.Lab;
using Bai25.UI;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace Bai25.Interaction
{
    /// <summary>
    /// Bắn raycast từ giữa camera trong tầm 2,5 m để highlight, bấm [E] tương tác,
    /// và giữ chuột trái để nhấc/thả/snap dụng cụ vào bảng mạch.
    /// </summary>
    public sealed class PlayerInteractor : MonoBehaviour
    {
        [SerializeField] private Transform cameraTransform;
        [SerializeField] private LabBenchController labBench;
        [SerializeField] private CrosshairHUD hud;
        [SerializeField] private float interactDistance = 2.5f;
        [SerializeField] private float holdDistance = 1.15f;
        [SerializeField] private float snapRadius = 0.14f;
        [SerializeField] private Transform tableSurfaceTransform;

        private InteractableObject _hovered;
        private InteractableObject _heldObject;
        private Collider[] _heldColliders;
        private readonly RaycastHit[] _holdHits = new RaycastHit[32];
        private Bounds _heldBounds;
        private float _heldDistance;
        private float _feedbackUntil;
        private FirstPersonController _player;
        private DeviceInspector _inspector;
        private InteractableObject _pressed;
        private float _pressedAt;

        public event System.Action BlackboardInteracted;
        public event System.Action ReportRequested;

        // Visual-only state and events for LabVisualEffects (Stage 2)
        public InteractableObject HoveredObject => _hovered;
        public bool IsHandlingDevice => _heldObject != null || _pressed != null ||
                                        (_inspector != null && _inspector.BlocksInput);
        public event System.Action<InteractableObject> HeldDeviceChanged;
        public event System.Action<InteractableObject> ErrorFeedbackTriggered;
        public event System.Action<InteractableObject> DevicePunched;

        private void Start()
        {
            _player = GetComponent<FirstPersonController>();
            _inspector = gameObject.AddComponent<DeviceInspector>();
            _inspector.Initialize(cameraTransform.GetComponent<Camera>(), labBench, hud, _player);
        }

        public void Configure(Transform cam, LabBenchController bench, CrosshairHUD crosshairHud, Transform tableSurface)
        {
            cameraTransform = cam;
            labBench = bench;
            hud = crosshairHud;
            tableSurfaceTransform = tableSurface;
        }

        private void Update()
        {
            if (cameraTransform == null || _inspector.BlocksInput || _player.Inspecting)
            {
                return;
            }

            if (_heldObject != null)
            {
                UpdateHeldObject();
                return;
            }

            if (_player.DraggingControl)
            {
                UpdateRheostatDrag();
                return;
            }

            UpdateHover();
            HandleActions();
        }

        private void UpdateHover()
        {
            InteractableObject hitObj = null;
            Ray ray = new Ray(cameraTransform.position, cameraTransform.forward);
            if (Physics.Raycast(ray, out RaycastHit hit, interactDistance))
            {
                hitObj = hit.collider.GetComponentInParent<InteractableObject>();
            }

            if (_hovered != hitObj)
            {
                if (_hovered != null)
                {
                    _hovered.SetHighlighted(false);
                }

                _hovered = hitObj;

                if (_hovered != null)
                {
                    _hovered.SetHighlighted(true);
                }
            }

            if (hud != null && Time.unscaledTime >= _feedbackUntil)
            {
                hud.SetPrompt(_hovered != null ? _hovered.PromptText : string.Empty);
            }
        }

        private void HandleActions()
        {
            bool ePressed = false;
            bool rPressed = false;
            bool leftDown = false, leftUp = false, held = false;

#if ENABLE_INPUT_SYSTEM
            if (Keyboard.current != null)
            {
                ePressed = Keyboard.current.eKey.wasPressedThisFrame;
                rPressed = Keyboard.current.rKey.wasPressedThisFrame;
            }
            if (Mouse.current != null)
            {
                leftDown = Mouse.current.leftButton.wasPressedThisFrame;
                leftUp = Mouse.current.leftButton.wasReleasedThisFrame;
                held = Mouse.current.leftButton.isPressed;
            }
#else
            ePressed = Input.GetKeyDown(KeyCode.E);
            rPressed = Input.GetKeyDown(KeyCode.R);
            leftDown = Input.GetMouseButtonDown(0);
            leftUp = Input.GetMouseButtonUp(0);
            held = Input.GetMouseButton(0);
#endif

            if (Cursor.lockState != CursorLockMode.Locked || _player.LockFrame == Time.frameCount)
            {
                _pressed = null;
                return;
            }

            if (rPressed && _hovered != null &&
                (_hovered.DeviceKind == LabDeviceKind.Ammeter || _hovered.DeviceKind == LabDeviceKind.Voltmeter))
            {
                if (labBench != null && labBench.IsSwitchClosed && labBench.IsInstalled(_hovered))
                {
                    ErrorFeedbackTriggered?.Invoke(_hovered);
                    ShowFeedback("Công tắc K đang đóng. Hãy mở K trước khi xoay cực.");
                }
                else
                {
                    _hovered.TogglePolarity();
                    DevicePunched?.Invoke(_hovered);
                    labBench?.RefreshCircuit();
                    ShowFeedback(_hovered.IsReversedPolarity ? "Đã xoay sang cực NGƯỢC (- / +)." : "Đã xoay về cực ĐÚNG (+ / -).");
                }
                return;
            }

            if (ePressed && _hovered != null && _pressed == null)
            {
                ExecutePrimaryUse(_hovered);
                return;
            }

            if (leftDown)
            {
                _pressed = _hovered;
                _pressedAt = Time.unscaledTime;
                if (_pressed != null && _pressed.DeviceKind == LabDeviceKind.Rheostat && labBench != null)
                {
                    // Ignore the button edge itself: WebGL may send a pointer recenter delta.
                    _player.DraggingControl = held && !leftUp;
                    if (_player.DraggingControl) ShowResistance();
                    else _pressed = null;
                    return;
                }
            }
            if (_pressed == null) return;

            var target = _pressed;
            if (leftUp)
            {
                _pressed = null;
                _hovered?.SetHighlighted(false);
                _hovered = null;
                _feedbackUntil = 0;
                if (target.DeviceKind is LabDeviceKind.Blackboard or LabDeviceKind.ReportSheet)
                {
                    ExecutePrimaryUse(target);
                }
                else
                {
                    _inspector.Open(target);
                }
            }
            else if (!held) _pressed = null;
            else if (target.CanHoldWithMouse && Time.unscaledTime - _pressedAt >= 0.25f)
            {
                _pressed = null;
                BeginHold(target);
            }
        }

        private void UpdateRheostatDrag()
        {
#if ENABLE_INPUT_SYSTEM
            var mouse = Mouse.current;
            bool held = mouse != null && mouse.leftButton.isPressed;
            bool fine = Keyboard.current != null && Keyboard.current.shiftKey.isPressed;
            float dx = held ? mouse.delta.ReadValue().x : 0f;
#else
            bool held = Input.GetMouseButton(0);
            bool fine = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
            float dx = Input.GetAxisRaw("Mouse X") * 10f;
#endif
            if (!held || Cursor.lockState != CursorLockMode.Locked || _pressed == null || labBench == null)
            {
                EndRheostatDrag();
                return;
            }

            if (dx == 0f) return;
            // Keep the contact moving in the direction of the mouse from either side of the table.
            float direction = Mathf.Sign(Vector3.Dot(cameraTransform.right, _pressed.transform.right));
            decimal next = ResistanceAfterDrag(labBench.RheostatOhms, dx * direction, fine);
            if (next == labBench.RheostatOhms) return;
            labBench.SetRheostat(next);
            ShowResistance();
        }

        public static decimal ResistanceAfterDrag(decimal current, float horizontalDelta, bool fine)
        {
            decimal step = fine ? 0.1m : 0.2m;
            return CircuitMath.RoundSetting(current + (decimal)horizontalDelta * step, CircuitMath.MaxRheostatOhms);
        }

        private void ShowResistance()
        {
            _feedbackUntil = 0;
            hud?.SetPrompt($"Biến trở   {LessonFormat.Ohms(labBench.RheostatOhms)} Ω   ·   Shift để chỉnh chậm   ·   Thả chuột để giữ mức này");
        }

        private void EndRheostatDrag()
        {
            if (_player == null || !_player.DraggingControl) return;
            _player.DraggingControl = false;
            _pressed = null;
        }

        private void OnDisable() => EndRheostatDrag();

        private void OnApplicationFocus(bool focused)
        {
            if (!focused) EndRheostatDrag();
        }

        private void ExecutePrimaryUse(InteractableObject target)
        {
            switch (target.DeviceKind)
            {
                case LabDeviceKind.Switch:
                    labBench?.ToggleSwitch();
                    DevicePunched?.Invoke(target);
                    break;
                case LabDeviceKind.Rheostat:
                    _inspector.Open(target);
                    break;
                case LabDeviceKind.Battery:
                    if (labBench != null && !labBench.TrySelectBattery(target, out string feedback))
                    {
                        ErrorFeedbackTriggered?.Invoke(target);
                        ShowFeedback(feedback);
                    }
                    break;
                case LabDeviceKind.ReportSheet:
                    ReportRequested?.Invoke();
                    break;
                case LabDeviceKind.Blackboard:
                    BlackboardInteracted?.Invoke();
                    break;
            }
        }

        private void BeginHold(InteractableObject target)
        {
            if (labBench != null && !labBench.TryTakeEquipment(target))
            {
                ErrorFeedbackTriggered?.Invoke(target);
                ShowFeedback("Mở công tắc K trước khi di chuyển dụng cụ.");
                return;
            }

            _hovered?.SetHighlighted(false);
            _heldObject = target;
            _hovered = null;
            target.SetHighlighted(false);
            HeldDeviceChanged?.Invoke(_heldObject);

            _heldColliders = target.GetComponentsInChildren<Collider>();
            // The root may be at the foot of a meter or behind a jumper's plugs.
            // Rotation stays fixed during a drag, so measure the whole model just once.
            _heldBounds = _heldColliders[0].bounds;
            foreach (Renderer part in target.GetComponentsInChildren<Renderer>())
                _heldBounds.Encapsulate(part.bounds);
            _heldBounds.center -= target.transform.position;
            for (int i = 0; i < _heldColliders.Length; i++)
            {
                _heldColliders[i].enabled = false;
            }
            _heldDistance = holdDistance;
            UpdateHeldPose();

            if (hud != null)
            {
                hud.SetPrompt("Ngắm vào vị trí lắp và thả chuột trái.");
            }
        }

        private void UpdateHeldPose()
        {
            // Sweep the full device along the crosshair ray, including a small air gap.
            Ray aim = new Ray(cameraTransform.position, cameraTransform.forward);
            float limit = holdDistance;
            int count = Physics.BoxCastNonAlloc(aim.origin, _heldBounds.extents + Vector3.one * 0.015f,
                aim.direction, _holdHits, Quaternion.identity, holdDistance,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                var hit = _holdHits[i];
                if (!hit.collider.transform.IsChildOf(transform))
                    limit = Mathf.Min(limit, hit.distance);
            }

            // Pull in immediately when looking down. Only smooth the return to full reach.
            _heldDistance = Mathf.Min(limit, _heldDistance + 4f * Time.deltaTime);
            _heldObject.transform.position = aim.GetPoint(_heldDistance) - _heldBounds.center;
        }

        private void UpdateHeldObject()
        {
            UpdateHeldPose();

            bool rPressed = false;
            bool leftReleased = false;
#if ENABLE_INPUT_SYSTEM
            if (Keyboard.current != null)
            {
                rPressed = Keyboard.current.rKey.wasPressedThisFrame;
            }
            if (Mouse.current != null)
            {
                leftReleased = !Mouse.current.leftButton.isPressed;
            }
#else
            rPressed = Input.GetKeyDown(KeyCode.R);
            leftReleased = Input.GetMouseButtonUp(0);
#endif

            if (rPressed && (_heldObject.DeviceKind == LabDeviceKind.Ammeter || _heldObject.DeviceKind == LabDeviceKind.Voltmeter))
            {
                _heldObject.TogglePolarity();
                DevicePunched?.Invoke(_heldObject);
                if (hud != null)
                {
                    hud.SetPrompt(_heldObject.IsReversedPolarity
                        ? "Cực: NGƯỢC (- / +) · Bấm [R] để xoay lại · Thả chuột để đặt"
                        : "Cực: ĐÚNG (+ / -) · Bấm [R] xoay · Thả chuột để đặt");
                }
            }

            if (leftReleased)
            {
                ReleaseHeldObject();
            }
        }

        private void ReleaseHeldObject()
        {
            InteractableObject obj = _heldObject;
            _heldObject = null;
            HeldDeviceChanged?.Invoke(null);

            // Resolve the drop under the crosshair while the held colliders are disabled.
            Ray aim = new Ray(cameraTransform.position, cameraTransform.forward);
            bool onTable = Physics.Raycast(aim, out RaycastHit hit, interactDistance) &&
                           hit.collider.transform == tableSurfaceTransform;

            // Khôi phục collider
            if (_heldColliders != null)
            {
                for (int i = 0; i < _heldColliders.Length; i++)
                {
                    if (_heldColliders[i] != null)
                    {
                        _heldColliders[i].enabled = true;
                    }
                }
                _heldColliders = null;
            }

            if (labBench != null)
            {
                if (labBench.TryPlaceEquipment(obj, aim, interactDistance, snapRadius, out string feedback))
                {
                    return;
                }

                if (feedback != null)
                {
                    obj.ReturnHome();
                    ErrorFeedbackTriggered?.Invoke(obj);
                    ShowFeedback(feedback);
                    return;
                }
            }

            // Place loose equipment on the tabletop or return it to its staging position.
            if (onTable)
            {
                obj.transform.SetPositionAndRotation(
                    new Vector3(hit.point.x, obj.HomePosition.y, hit.point.z), obj.HomeRotation);
            }
            else
            {
                obj.ReturnHome();
            }
        }

        private void ShowFeedback(string message)
        {
            _feedbackUntil = Time.unscaledTime + 2f;
            hud?.SetPrompt(message);
        }
    }
}
