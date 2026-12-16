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
            if (cameraTransform == null || _inspector.BlocksInput)
            {
                return;
            }

            if (_heldObject != null)
            {
                UpdateHeldObject();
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
            bool leftDown = false, leftUp = false, held = false;

#if ENABLE_INPUT_SYSTEM
            if (Keyboard.current != null)
            {
                ePressed = Keyboard.current.eKey.wasPressedThisFrame;
            }
            if (Mouse.current != null)
            {
                leftDown = Mouse.current.leftButton.wasPressedThisFrame;
                leftUp = Mouse.current.leftButton.wasReleasedThisFrame;
                held = Mouse.current.leftButton.isPressed;
            }
#else
            ePressed = Input.GetKeyDown(KeyCode.E);
            leftDown = Input.GetMouseButtonDown(0);
            leftUp = Input.GetMouseButtonUp(0);
            held = Input.GetMouseButton(0);
#endif

            if (Cursor.lockState != CursorLockMode.Locked || _player.LockFrame == Time.frameCount)
            {
                _pressed = null;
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
            }
            if (_pressed == null) return;

            var target = _pressed;
            if (leftUp)
            {
                _pressed = null;
                _hovered?.SetHighlighted(false);
                _hovered = null;
                _feedbackUntil = 0;
                _inspector.Open(target);
            }
            else if (!held) _pressed = null;
            else if (target.CanHoldWithMouse && Time.unscaledTime - _pressedAt >= 0.25f)
            {
                _pressed = null;
                BeginHold(target);
            }
        }

        private void ExecutePrimaryUse(InteractableObject target)
        {
            switch (target.DeviceKind)
            {
                case LabDeviceKind.Switch:
                    labBench?.ToggleSwitch();
                    break;
                case LabDeviceKind.Battery:
                    if (labBench != null && !labBench.TrySelectBattery(target, out string feedback))
                    {
                        ShowFeedback(feedback);
                    }
                    break;
            }
        }

        private void BeginHold(InteractableObject target)
        {
            if (labBench != null && !labBench.TryTakeEquipment(target))
            {
                ShowFeedback("Mở công tắc K trước khi di chuyển dụng cụ.");
                return;
            }

            _hovered?.SetHighlighted(false);
            _heldObject = target;
            _hovered = null;
            target.SetHighlighted(false);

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

            bool leftReleased = false;
#if ENABLE_INPUT_SYSTEM
            if (Mouse.current != null)
            {
                leftReleased = !Mouse.current.leftButton.isPressed;
            }
#else
            leftReleased = Input.GetMouseButtonUp(0);
#endif

            if (leftReleased)
            {
                ReleaseHeldObject();
            }
        }

        private void ReleaseHeldObject()
        {
            InteractableObject obj = _heldObject;
            _heldObject = null;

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
