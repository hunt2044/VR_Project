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
        private float _feedbackUntil;

        public void Configure(Transform cam, LabBenchController bench, CrosshairHUD crosshairHud, Transform tableSurface)
        {
            cameraTransform = cam;
            labBench = bench;
            hud = crosshairHud;
            tableSurfaceTransform = tableSurface;
        }

        private void Update()
        {
            if (cameraTransform == null)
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
            bool leftDown = false;

#if ENABLE_INPUT_SYSTEM
            if (Keyboard.current != null)
            {
                ePressed = Keyboard.current.eKey.wasPressedThisFrame;
            }
            if (Mouse.current != null)
            {
                leftDown = Mouse.current.leftButton.wasPressedThisFrame;
            }
#else
            ePressed = Input.GetKeyDown(KeyCode.E);
            leftDown = Input.GetMouseButtonDown(0);
#endif

            if (ePressed && _hovered != null)
            {
                ExecutePrimaryUse(_hovered);
            }

            // Chỉ cho phép nhấc vật khi chuột đã khóa (sau click đầu vào WebGL)
            if (leftDown && Cursor.lockState == CursorLockMode.Locked && _hovered != null && _hovered.CanHoldWithMouse)
            {
                BeginHold(_hovered);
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

            _heldObject = target;
            _hovered = null;
            target.SetHighlighted(false);

            _heldColliders = target.GetComponentsInChildren<Collider>();
            for (int i = 0; i < _heldColliders.Length; i++)
            {
                _heldColliders[i].enabled = false;
            }

            if (hud != null)
            {
                hud.SetPrompt("Ngắm vào vị trí lắp và thả chuột trái.");
            }
        }

        private void UpdateHeldObject()
        {
            Vector3 targetPos = cameraTransform.position + cameraTransform.forward * holdDistance;
            _heldObject.transform.position = Vector3.Lerp(_heldObject.transform.position, targetPos, Time.deltaTime * 18f);

            bool leftReleased = false;
#if ENABLE_INPUT_SYSTEM
            if (Mouse.current != null)
            {
                leftReleased = Mouse.current.leftButton.wasReleasedThisFrame;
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
                Ray aim = new Ray(cameraTransform.position, cameraTransform.forward);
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
            Vector3 rayOrigin = obj.transform.position + Vector3.up * 0.25f;
            if (Physics.Raycast(rayOrigin, Vector3.down, out RaycastHit hit, 2.5f) &&
                tableSurfaceTransform != null &&
                hit.collider.transform == tableSurfaceTransform)
            {
                Bounds bounds = obj.GetComponentInChildren<Collider>()?.bounds ?? new Bounds(obj.transform.position, Vector3.one * 0.1f);
                float halfHeight = bounds.extents.y;
                obj.transform.position = new Vector3(hit.point.x, hit.point.y + halfHeight, hit.point.z);
                obj.transform.rotation = obj.HomeRotation;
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
