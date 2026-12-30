using Bai25.Interaction;
using Bai25.Lab;
using Bai25.Player;
using Bai25.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Bai25.VR
{
    public sealed class QuestWorldHudAdapter : MonoBehaviour
    {
        [SerializeField] private Canvas hudCanvas;
        [SerializeField] private float boardScale = 0.00112f;

        private LessonHUDController _lesson;
        private GameObject _keypadRoot;
        private TMP_InputField _readingInput;
        private DeviceInspector _inspector;
        private Transform _lastDialog;
        private bool _lastFaultPanel;
        private Transform _head;
        private QuestVRRig _rig;
        private UnityEngine.XR.TrackingOriginModeFlags? _lastOrigin;

        public Canvas HudCanvas => hudCanvas;

        public void Configure(Canvas canvas) => hudCanvas = canvas;

        public Transform ActiveDialog => !isActiveAndEnabled || _lesson == null ? null
            : _inspector != null && _inspector.ActiveDialog != null ? _inspector.ActiveDialog : _lesson.ActiveDialog;

        public void OpenReport()
        {
            if (ActiveDialog == null) _lesson?.OpenReport();
        }

        public void OpenInspector(InteractableObject device)
        {
            if (ActiveDialog == null && _inspector != null)
                _inspector.Open(device);
        }

        // Build the keypad only after the shared lesson UI has created its report.
        internal void Initialize(LessonHUDController lesson, LabBenchController bench, FirstPersonController player)
        {
            _lesson = lesson;
            _rig = player.GetComponent<QuestVRRig>();
            var camera = player.GetComponentInChildren<Camera>();
            _head = camera.transform;
            ConvertToWorldSpaceBoard();
            BuildVrNumpad();
            _inspector = gameObject.AddComponent<DeviceInspector>();
            _inspector.Initialize(camera, bench, hudCanvas.GetComponent<CrosshairHUD>(), player, worldSpace: true);
            PositionDialog();
        }

        private void PositionDialog()
        {
            if (_lesson == null) return;
            Transform dialog = ActiveDialog;
            // OpenXR can supply its first head pose after the configuration card has opened.
            // Re-anchor it once on acquiring tracking, then keep it stationary as the head moves.
            var origin = _rig != null ? _rig.TrackedOrigin : null;
            bool faultPanel = dialog == null && _lesson.IsFindingFaults;
            if (dialog == _lastDialog && origin == _lastOrigin && faultPanel == _lastFaultPanel) return;
            _lastOrigin = origin;
            _lastDialog = dialog;
            _lastFaultPanel = faultPanel;
            _lesson.UpdateBenchControls(dialog != null);
            // Keep the diagnosis controls near the player without making them modal.
            if (dialog == null && !faultPanel) PlaceAboveLabBench();
            else ToggleOrRecenter(_head);
        }

        private void ConvertToWorldSpaceBoard()
        {
            hudCanvas.renderMode = RenderMode.WorldSpace;
            hudCanvas.worldCamera = _head.GetComponent<Camera>();
            // Only the controller ray should submit buttons, even with a mouse in the simulator.
            if (hudCanvas.TryGetComponent<GraphicRaycaster>(out var raycaster)) raycaster.enabled = false;

            RectTransform rt = hudCanvas.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(1280f, 800f);
            PlaceAboveLabBench();

            Transform dot = hudCanvas.transform.Find("CrosshairDot");
            if (dot != null) dot.gameObject.SetActive(false);

            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        private void PlaceAboveLabBench()
        {
            if (hudCanvas == null) return;
            RectTransform rt = hudCanvas.GetComponent<RectTransform>();
            rt.localScale = Vector3.one * boardScale;
            rt.position = new Vector3(0.05f, 1.62f, 1.18f);
            rt.rotation = Quaternion.Euler(5f, 0f, 0f);
        }

        public void ToggleOrRecenter(Transform head)
        {
            if (hudCanvas == null || head == null) return;
            if (!hudCanvas.gameObject.activeSelf)
            {
                hudCanvas.gameObject.SetActive(true);
            }

            bool faultPanel = ActiveDialog == null && _lesson != null && _lesson.IsFindingFaults;
            PlacePanel(head, hudCanvas.GetComponent<RectTransform>(), faultPanel ? 1.12f : 1.45f, boardScale);
        }

        internal static void PlacePanel(Transform head, RectTransform panel, float distance, float scale)
        {
            Vector3 forward = Vector3.ProjectOnPlane(head.forward, Vector3.up);
            if (forward.sqrMagnitude < 0.001f) forward = Vector3.forward;
            Quaternion facing = Quaternion.LookRotation(forward);
            Vector3 center = facing * new Vector3(0f, -0.05f, distance);

            // Check the center, edges and corners once on open. Pull in both the
            // distance and size so the buttons keep their angular size near a wall.
            float fraction = 1f;
            Vector2 half = panel.rect.size * (scale * 0.5f);
            for (int x = -1; x <= 1; x++)
            for (int y = -1; y <= 1; y++)
            {
                Vector3 delta = center + facing * new Vector3(x * half.x, y * half.y, 0f);
                float length = delta.magnitude;
                if (Physics.Raycast(head.position, delta, out var hit, length, Physics.DefaultRaycastLayers,
                    QueryTriggerInteraction.Ignore) && !hit.transform.IsChildOf(head.root))
                    fraction = Mathf.Min(fraction, (hit.distance - 0.045f) / length);
            }

            fraction = Mathf.Max(0.15f, fraction);
            panel.localScale = Vector3.one * (scale * fraction);
            panel.SetPositionAndRotation(head.position + center * fraction, facing);
        }

        private void BuildVrNumpad()
        {
            var sheet = _lesson.Report;
            _readingInput = sheet.Reading;

            TMP_FontAsset font = TMP_Settings.instance != null ? TMP_Settings.defaultFontAsset : null;
            _keypadRoot = new GameObject("VR_Numpad");
            _keypadRoot.SetActive(false);
            _keypadRoot.transform.SetParent(sheet.Root, false);
            RectTransform rootRt = _keypadRoot.AddComponent<RectTransform>();
            rootRt.anchorMin = new Vector2(0.83f, 0.30f);
            rootRt.anchorMax = new Vector2(0.995f, 0.70f);
            rootRt.offsetMin = Vector2.zero;
            rootRt.offsetMax = Vector2.zero;

            var bg = _keypadRoot.AddComponent<Image>();
            bg.color = new Color(0.09f, 0.21f, 0.17f, 0.94f);

            string[] keys = { "7", "8", "9", "4", "5", "6", "1", "2", "3", "0", ",", "C" };
            for (int i = 0; i < keys.Length; i++)
            {
                int col = i % 3;
                int row = i / 3;
                string key = keys[i];

                var btnGo = new GameObject($"Key_{key}");
                btnGo.transform.SetParent(_keypadRoot.transform, false);
                RectTransform brt = btnGo.AddComponent<RectTransform>();
                float x0 = 0.05f + col * 0.31f;
                float y1 = 0.94f - row * 0.22f;
                brt.anchorMin = new Vector2(x0, y1 - 0.19f);
                brt.anchorMax = new Vector2(x0 + 0.28f, y1);
                brt.offsetMin = Vector2.zero;
                brt.offsetMax = Vector2.zero;

                var img = btnGo.AddComponent<Image>();
                img.color = key == "C" ? new Color(0.68f, 0.24f, 0.22f, 1f) : new Color(0.20f, 0.44f, 0.62f, 1f);
                Button btn = btnGo.AddComponent<Button>();
                btn.onClick.AddListener(() => OnNumpadKey(key));

                var txtGo = new GameObject("Lbl");
                txtGo.transform.SetParent(btnGo.transform, false);
                RectTransform trt = txtGo.AddComponent<RectTransform>();
                trt.anchorMin = Vector2.zero;
                trt.anchorMax = Vector2.one;
                trt.offsetMin = Vector2.zero;
                trt.offsetMax = Vector2.zero;
                var tmp = txtGo.AddComponent<TextMeshProUGUI>();
                tmp.text = key;
                tmp.fontSize = 18;
                tmp.fontStyle = FontStyles.Bold;
                tmp.color = Color.white;
                tmp.alignment = TextAlignmentOptions.Center;
                if (font != null) tmp.font = font;
                tmp.raycastTarget = false;
            }
        }

        private void LateUpdate()
        {
            PositionDialog();
            if (_keypadRoot == null) return;
            bool visible = _readingInput != null && _readingInput.isActiveAndEnabled && _readingInput.interactable;
            if (_keypadRoot.activeSelf == visible) return;
            _keypadRoot.SetActive(visible);
            float left = visible ? .02f : .10f;
            ChalkboardStyle.SetRect(_lesson.Report.PaperRect, new Vector2(left, .065f), new Vector2(left + .80f, .935f));
        }

        private void OnNumpadKey(string key)
        {
            if (_readingInput == null || !_readingInput.isActiveAndEnabled || !_readingInput.interactable) return;
            if (key == "C")
            {
                _readingInput.text = string.Empty;
                return;
            }
            if (_readingInput.text.Length < 8)
            {
                _readingInput.text += key;
            }
        }
    }
}
