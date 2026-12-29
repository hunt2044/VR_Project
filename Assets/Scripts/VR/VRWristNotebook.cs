using Bai25.Lab;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace Bai25.VR
{
    public sealed class VRWristNotebook : MonoBehaviour
    {
        private QuestVRRig _rig;
        private VRClassroomProps _props;
        private QuestWorldHudAdapter _hudAdapter;
        private LabBenchController _bench;
        private TMP_FontAsset _font;

        private Canvas _menuCanvas;
        private TMP_Text _menuPhaseText;
        private TMP_Text _menuBodyText;

        // Minimal contextual floating tooltip over hovered objects
        private Canvas _tooltipCanvas;
        private TMP_Text _tooltipText;
        private float _statusToastUntil;

        public Canvas MenuCanvas => _menuCanvas;
        public bool IsMenuOpen => _menuCanvas != null && _menuCanvas.gameObject.activeSelf;
        public bool HasDialog => IsMenuOpen || (_hudAdapter != null && _hudAdapter.ActiveDialog != null);

        public void Initialize(QuestVRRig rig, VRClassroomProps props, QuestWorldHudAdapter hudAdapter, LabBenchController bench)
        {
            _rig = rig;
            _props = props;
            _hudAdapter = hudAdapter;
            _bench = bench;
            _font = TMP_Settings.instance != null ? TMP_Settings.defaultFontAsset : null;

            BuildOptionalQuickMenu();
            BuildFloatingTooltip();

            if (_props != null)
            {
                _props.DiscoveryUpdated += RefreshMenuContent;
                _props.PropFeedback += ShowToast;
            }
            if (_bench != null && _bench.Lesson != null)
            {
                _bench.Lesson.StageChanged += RefreshMenuContent;
            }

            RefreshMenuContent();
        }

        private void OnDestroy()
        {
            if (_props != null)
            {
                _props.DiscoveryUpdated -= RefreshMenuContent;
                _props.PropFeedback -= ShowToast;
            }
            if (_bench != null && _bench.Lesson != null)
            {
                _bench.Lesson.StageChanged -= RefreshMenuContent;
            }
        }

        public void ShowContextualTooltip(Vector3 worldPos, string text)
        {
            if (_tooltipCanvas == null || _tooltipText == null) return;
            if (Time.unscaledTime < _statusToastUntil) return;

            bool show = !string.IsNullOrEmpty(text);
            _tooltipCanvas.gameObject.SetActive(show);
            if (!show) return;

            _tooltipText.text = text;
            _tooltipCanvas.transform.position = worldPos + Vector3.up * 0.14f;
            if (_rig != null && _rig.RigCamera != null)
            {
                _tooltipCanvas.transform.rotation = _rig.RigCamera.transform.rotation;
            }
        }

        public void ShowToast(string msg) => ShowToast(msg, 3.0f);

        public void ShowToast(string msg, float duration)
        {
            if (_tooltipCanvas == null || _tooltipText == null || string.IsNullOrEmpty(msg)) return;
            _statusToastUntil = Time.unscaledTime + duration;
            _tooltipCanvas.gameObject.SetActive(true);
            _tooltipText.text = msg;
            PositionToastInFrontOfHead();
        }

        private void Update()
        {
            if (_rig == null) return;
            if (HasDialog)
            {
                _statusToastUntil = 0f;
                if (_tooltipCanvas.gameObject.activeSelf) _tooltipCanvas.gameObject.SetActive(false);
            }
            else if (Time.unscaledTime < _statusToastUntil)
            {
                PositionToastInFrontOfHead();
            }
        }

        public bool MenuRequested() => WasMenuTogglePressed() || (_rig.IsRealHeadsetActive && _rig.MenuDown);

        private static bool WasMenuTogglePressed()
        {
#if ENABLE_INPUT_SYSTEM
            return Keyboard.current != null && Keyboard.current.tabKey.wasPressedThisFrame;
#else
            return Input.GetKeyDown(KeyCode.Tab);
#endif
        }

        public void ToggleQuickMenu()
        {
            if (_menuCanvas == null) return;
            bool next = !_menuCanvas.gameObject.activeSelf;
            _menuCanvas.gameObject.SetActive(next);
            if (next)
            {
                _props?.PauseInteractions();
                RefreshMenuContent();
                if (_rig != null && _rig.RigCamera != null)
                    QuestWorldHudAdapter.PlacePanel(_rig.RigCamera.transform,
                        _menuCanvas.GetComponent<RectTransform>(), 1.30f, 0.00115f);
            }
        }

        private void PositionToastInFrontOfHead()
        {
            if (_rig == null || _rig.RigCamera == null || _tooltipCanvas == null) return;
            Transform cam = _rig.RigCamera.transform;
            _tooltipCanvas.transform.position = cam.position + cam.forward * 1.15f + Vector3.down * 0.22f;
            _tooltipCanvas.transform.rotation = cam.rotation;
        }

        private void RefreshMenuContent()
        {
            if (_menuPhaseText == null || _menuBodyText == null || _props == null) return;
            _menuPhaseText.text = $"BÀI 25   ·   {_bench.Lesson.RecordedValues.Count}/10 số đo   ·   {_props.DiscoveredCount}/{VRClassroomProps.TotalDiscoverableProps} đồ vật";
            _menuBodyText.text = _rig.IsRealHeadsetActive
                ? "Trigger để dùng hoặc viết phấn. Grip để cầm và thả.\nA để xem dụng cụ hoặc hướng dẫn trên bảng đen.\nB để đảo cực đồng hồ. Cần trái để đi, cần phải để xoay."
                : "WASD để đi, giữ chuột phải để nhìn. Chuột trái để dùng hoặc viết phấn.\nGiữ G để cầm. E để xem dụng cụ hoặc hướng dẫn. R để đảo cực.\nTab mở trình đơn. H đưa bảng lại gần. M bật hoặc tắt tiếng.";
        }

        private void BuildOptionalQuickMenu()
        {
            var go = new GameObject("VRQuickMenuCanvas");
            _menuCanvas = go.AddComponent<Canvas>();
            _menuCanvas.renderMode = RenderMode.WorldSpace;
            _menuCanvas.worldCamera = _rig != null ? _rig.RigCamera : Camera.main;
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(600f, 270f);

            CreateBg(go.transform, new Color(0.08f, 0.14f, 0.18f, 0.90f));
            _menuPhaseText = CreateTxt("Phase", go.transform, string.Empty, 19,
                new Color(0.98f, 0.88f, 0.48f), TextAlignmentOptions.Center,
                new Vector2(0.05f, 0.75f), new Vector2(0.95f, 0.93f), true);
            _menuBodyText = CreateTxt("Body", go.transform, string.Empty, 16,
                Color.white, TextAlignmentOptions.Center,
                new Vector2(0.06f, 0.34f), new Vector2(0.94f, 0.72f), false);

            CreateBtn("OpenReportBtn", go.transform, "Phiếu kết quả", new Color(0.18f, 0.58f, 0.38f, 1f),
                new Vector2(0.06f, 0.09f), new Vector2(0.36f, 0.28f), 15, () =>
                {
                    _menuCanvas.gameObject.SetActive(false);
                    _hudAdapter?.OpenReport();
                });

            CreateBtn("HudBtn", go.transform, "Đưa bảng lại gần", new Color(0.20f, 0.46f, 0.66f, 1f),
                new Vector2(0.38f, 0.09f), new Vector2(0.68f, 0.28f), 15, () =>
                {
                    _menuCanvas.gameObject.SetActive(false);
                    if (_hudAdapter != null && _rig.RigCamera != null)
                        _hudAdapter.ToggleOrRecenter(_rig.RigCamera.transform);
                });

            CreateBtn("CloseBtn", go.transform, "Đóng", new Color(0.42f, 0.44f, 0.48f, 1f),
                new Vector2(0.70f, 0.09f), new Vector2(0.94f, 0.28f), 15, () => _menuCanvas.gameObject.SetActive(false));

            go.SetActive(false);
        }

        private void BuildFloatingTooltip()
        {
            var go = new GameObject("VRContextualTooltip");
            _tooltipCanvas = go.AddComponent<Canvas>();
            _tooltipCanvas.renderMode = RenderMode.WorldSpace;
            _tooltipCanvas.worldCamera = _rig != null ? _rig.RigCamera : Camera.main;
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(540f, 76f);
            rt.localScale = Vector3.one * 0.00078f;

            CreateBg(go.transform, new Color(0.07f, 0.12f, 0.16f, 0.80f));
            _tooltipText = CreateTxt("TipTxt", go.transform, string.Empty, 18, new Color(0.96f, 0.96f, 0.92f),
                TextAlignmentOptions.Center, new Vector2(0.04f, 0.08f), new Vector2(0.96f, 0.92f), true);
            go.SetActive(false);
        }

        private static void CreateBg(Transform parent, Color color)
        {
            var bg = new GameObject("Bg");
            bg.transform.SetParent(parent, false);
            RectTransform rt = bg.AddComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            var img = bg.AddComponent<Image>();
            img.color = color;
            img.raycastTarget = false;
        }

        private TMP_Text CreateTxt(string name, Transform parent, string text, float size, Color color,
            TextAlignmentOptions align, Vector2 min, Vector2 max, bool bold)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.anchorMin = min;
            rt.anchorMax = max;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            var tmp = go.AddComponent<TextMeshProUGUI>();
            tmp.text = text;
            tmp.fontSize = size;
            tmp.fontStyle = bold ? FontStyles.Bold : FontStyles.Normal;
            tmp.color = color;
            tmp.alignment = align;
            tmp.raycastTarget = false;
            if (_font != null) tmp.font = _font;
            return tmp;
        }

        private Button CreateBtn(string name, Transform parent, string label, Color bg, Vector2 min, Vector2 max, float size, System.Action onClick)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.anchorMin = min;
            rt.anchorMax = max;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            go.AddComponent<Image>().color = bg;
            Button btn = go.AddComponent<Button>();
            btn.onClick.AddListener(() => onClick?.Invoke());
            CreateTxt("Lbl", go.transform, label, size, Color.white, TextAlignmentOptions.Center, Vector2.zero, Vector2.one, true);
            return btn;
        }
    }
}
