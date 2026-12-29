using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace Bai25.Player
{
    /// <summary>
    /// Điều khiển người chơi góc nhìn thứ nhất (WASD + Shift + Chuột),
    /// hỗ trợ cả Input System mới và Input Manager cũ, và bật pointer lock sau khi click trên WebGL.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public sealed class FirstPersonController : MonoBehaviour
    {
        [SerializeField] private Transform cameraTransform;
        [SerializeField] private float walkSpeed = 3.2f;
        [SerializeField] private float sprintSpeed = 5.2f;
#if ENABLE_INPUT_SYSTEM
        [SerializeField] private float mouseSensitivity = 0.14f;
#else
        [SerializeField] private float legacyMouseSensitivity = 2.2f;
#endif
        [SerializeField] private float gravity = -18f;

        private CharacterController _controller;
        private float _pitch;
#if UNITY_WEBGL && !UNITY_EDITOR && ENABLE_INPUT_SYSTEM
        private float _lastPointerChange;
#endif
        private float _verticalVelocity;

        public bool Inspecting { get; set; }
        public bool DraggingControl { get; set; }
        public int LockFrame { get; private set; } = -1;

        public Transform CameraTransform => cameraTransform;

        public void Configure(Transform camTransform)
        {
            cameraTransform = camTransform;
        }

        private void Awake()
        {
            _controller = GetComponent<CharacterController>();
            if (cameraTransform == null)
            {
                Camera cam = GetComponentInChildren<Camera>();
                if (cam != null)
                {
                    cameraTransform = cam.transform;
                }
            }
        }

        private void Update()
        {
            if (Inspecting) return;
            HandleCursorLock();
            if (DraggingControl) return;
            HandleLook();
            HandleMovement();
        }

        private void HandleCursorLock()
        {
            bool escapePressed = false;
            bool tabPressed = false;
            bool leftClickPressed = false;

#if ENABLE_INPUT_SYSTEM
            if (Keyboard.current != null)
            {
                escapePressed = Keyboard.current.escapeKey.wasPressedThisFrame;
                tabPressed = Keyboard.current.tabKey.wasPressedThisFrame;
            }
            if (Mouse.current != null)
            {
                leftClickPressed = Mouse.current.leftButton.wasPressedThisFrame;
            }
#else
            escapePressed = Input.GetKeyDown(KeyCode.Escape);
            tabPressed = Input.GetKeyDown(KeyCode.Tab);
            leftClickPressed = Input.GetMouseButtonDown(0);
#endif

            if (tabPressed)
            {
                if (Cursor.lockState == CursorLockMode.Locked)
                {
                    Cursor.lockState = CursorLockMode.None;
                    Cursor.visible = true;
                }
                else
                {
                    CaptureCursor();
                }
            }
            else if (escapePressed)
            {
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
            }
            else if (leftClickPressed && Cursor.lockState != CursorLockMode.Locked &&
                     (UnityEngine.EventSystems.EventSystem.current == null ||
                      !UnityEngine.EventSystems.EventSystem.current.IsPointerOverGameObject()))
            {
                CaptureCursor();
            }
        }

        public void CaptureCursor()
        {
            LockFrame = Time.frameCount;
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }

        private void HandleLook()
        {
            // The browser reports a synthetic mouse delta when it recentres the pointer.
            if (Cursor.lockState != CursorLockMode.Locked || cameraTransform == null ||
                Time.frameCount - LockFrame <= 3)
            {
                return;
            }

            Vector2 lookDelta = Vector2.zero;
#if ENABLE_INPUT_SYSTEM
            if (Mouse.current != null)
            {
                var mouse = Mouse.current;
                Vector2 delta = mouse.delta.ReadValue();
#if UNITY_WEBGL && !UNITY_EDITOR
                // Chromium can deliver a delayed jump to the viewport origin on a button edge.
                if (mouse.leftButton.wasPressedThisFrame || mouse.leftButton.wasReleasedThisFrame)
                    _lastPointerChange = Time.unscaledTime;
                if ((Time.unscaledTime - _lastPointerChange < 0.3f || Time.frameCount - LockFrame < 10) &&
                    delta.x < 0 && delta.y > 0 && delta.sqrMagnitude > Screen.height * Screen.height * 0.25f)
                    return;
#endif
                lookDelta = delta * mouseSensitivity;
            }
#else
            lookDelta = new Vector2(Input.GetAxis("Mouse X"), Input.GetAxis("Mouse Y")) * legacyMouseSensitivity;
#endif

            transform.Rotate(Vector3.up * lookDelta.x);
            _pitch = Mathf.Clamp(_pitch - lookDelta.y, -80f, 80f);
            cameraTransform.localEulerAngles = new Vector3(_pitch, 0f, 0f);
        }

        private void HandleMovement()
        {
            if (_controller == null)
            {
                return;
            }

            Vector2 moveInput = Vector2.zero;
            bool isSprinting = false;

#if ENABLE_INPUT_SYSTEM
            if (Keyboard.current != null)
            {
                if (Keyboard.current.wKey.isPressed) moveInput.y += 1f;
                if (Keyboard.current.sKey.isPressed) moveInput.y -= 1f;
                if (Keyboard.current.dKey.isPressed) moveInput.x += 1f;
                if (Keyboard.current.aKey.isPressed) moveInput.x -= 1f;
                isSprinting = Keyboard.current.leftShiftKey.isPressed || Keyboard.current.rightShiftKey.isPressed;
            }
#else
            moveInput = new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical"));
            isSprinting = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
#endif

            if (moveInput.sqrMagnitude > 1f)
            {
                moveInput.Normalize();
            }

            float speed = isSprinting ? sprintSpeed : walkSpeed;
            Vector3 move = (transform.right * moveInput.x + transform.forward * moveInput.y) * speed;

            if (_controller.isGrounded && _verticalVelocity < 0f)
            {
                _verticalVelocity = -2f;
            }
            _verticalVelocity += gravity * Time.deltaTime;
            move.y = _verticalVelocity;

            _controller.Move(move * Time.deltaTime);
        }
    }
}
