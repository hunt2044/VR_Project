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
        [SerializeField] private float snapRadius = 0.42f;
        [SerializeField] private Transform tableSurfaceTransform;

        private InteractableObject _hovered;
        private InteractableObject _heldObject;
        private Collider[] _heldColliders;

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

            if (hud != null)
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

            if (ePressed)
            {
                if (_hovered != null)
                {
                    ExecutePrimaryUse(_hovered);
                }
                else if (hud != null && hud.IsGuideOpen)
                {
                    hud.SetGuideVisible(false);
                }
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
                    BatteryItem battery = target.GetComponent<BatteryItem>();
                    if (battery != null && labBench != null)
                    {
                        labBench.SelectBattery(battery, target.HomePosition, target.HomeRotation);
                    }
                    break;
                case LabDeviceKind.Blackboard:
                    hud?.ToggleGuide();
                    break;
            }
        }

        private void BeginHold(InteractableObject target)
        {
            _heldObject = target;
            _hovered = null;
            target.SetHighlighted(false);

            if (target.DeviceKind == LabDeviceKind.Battery && labBench != null)
            {
                BatteryItem bat = target.GetComponent<BatteryItem>();
                labBench.ClearActiveBatteryIfMatches(bat);
            }

            _heldColliders = target.GetComponentsInChildren<Collider>();
            for (int i = 0; i < _heldColliders.Length; i++)
            {
                _heldColliders[i].enabled = false;
            }

            if (hud != null)
            {
                hud.SetPrompt("Thả chuột trái để đặt xuống bàn hoặc gắn vào bảng mạch");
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

            // 1. Kiểm tra snap vào ô tương ứng trên bảng mạch
            if (labBench != null)
            {
                Transform snapSlot = labBench.GetSnapSlot(obj.DeviceKind);
                if (snapSlot != null && Vector3.Distance(obj.transform.position, snapSlot.position) <= snapRadius)
                {
                    if (obj.DeviceKind == LabDeviceKind.Battery)
                    {
                        BatteryItem bat = obj.GetComponent<BatteryItem>();
                        labBench.SelectBattery(bat, obj.HomePosition, obj.HomeRotation);
                    }
                    else
                    {
                        obj.transform.SetPositionAndRotation(snapSlot.position, snapSlot.rotation);
                    }
                    return;
                }
            }

            // 2. Thả xuống mặt bàn tại vị trí hiện tại nếu phía dưới là mặt bàn; nếu ngoài bàn thì về chỗ cũ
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
    }
}
