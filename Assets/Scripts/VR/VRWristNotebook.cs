using Bai25.Audio;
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
        private TMP_Text _bgmBtnLabel;

        // Minimal contextual floating tooltip over hovered objects
        private Canvas _tooltipCanvas;
        private TMP_Text _tooltipText;
        private float _statusToastUntil;
        private bool _pickupPrompt;
        private const float ToastScale = 0.00095f;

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

            if (_props != null) _props.PropFeedback += ShowToast;
            LabAmbientAudio.BgmChanged += OnBgmChanged;
        }

        private void OnDestroy()
        {
            if (_props != null) _props.PropFeedback -= ShowToast;
            LabAmbientAudio.BgmChanged -= OnBgmChanged;
        }

        private void OnBgmChanged()
        {
            RefreshBgmLabel();
            if (!HasDialog)
                ShowToast(LabAmbientAudio.IsBgmEnabled ? "Nhạc nền: Đã bật (B)" : "Nhạc nền: Đã tắt (B)", 1.8f);
        }

        private void RefreshBgmLabel()
        {
            if (_bgmBtnLabel != null)
                _bgmBtnLabel.text = LabAmbientAudio.IsBgmEnabled ? "Nhạc nền: Bật" : "Nhạc nền: Tắt";
        }

        public void ShowContextualTooltip(Vector3 worldPos, string text)
        {
            if (_tooltipCanvas == null || _tooltipText == null) return;
            if (Time.unscaledTime < _statusToastUntil) return;

            bool show = !string.IsNullOrEmpty(text);
            if (_tooltipCanvas.gameObject.activeSelf != show) _tooltipCanvas.gameObject.SetActive(show);
            if (!show) return;

            _tooltipText.text = text;
            Transform tip = _tooltipCanvas.transform;
            tip.position = worldPos + Vector3.up * 0.14f;
            if (_rig != null && _rig.RigCamera != null)
            {
                Transform head = _rig.RigCamera.transform;
                float distance = Vector3.Distance(head.position, worldPos);
                // Keep the text readable across the bench without covering nearby objects.
                tip.localScale = Vector3.one * Mathf.Clamp(distance * 0.00105f, 0.00065f, 0.0032f);
                tip.rotation = head.rotation;
            }
        }

        public void ShowToast(string msg) => ShowToast(msg, 3.0f);

        public void ShowToast(string msg, float duration, bool pickup = false)
        {
            if (_tooltipCanvas == null || _tooltipText == null || string.IsNullOrEmpty(msg)) return;
            _pickupPrompt = pickup;
            _statusToastUntil = Time.unscaledTime + duration;
            _tooltipCanvas.transform.localScale = Vector3.one * ToastScale;
            _tooltipCanvas.gameObject.SetActive(true);
            _tooltipText.text = msg;
            PositionToastInFrontOfHead();
        }

        internal void DismissPickupPrompt()
        {
            // A more recent polarity, error or audio notification owns the same canvas.
            if (!_pickupPrompt) return;
            _pickupPrompt = false;
            _statusToastUntil = 0f;
            _tooltipCanvas.gameObject.SetActive(false);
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
            RefreshBgmLabel();
            if (_menuPhaseText == null || _menuBodyText == null || _props == null) return;
            _menuPhaseText.text = $"BÀI 25   ·   {_bench.Lesson.RecordedValues.Count}/10 số đo   ·   {_props.DiscoveredCount}/{VRClassroomProps.TotalDiscoverableProps} đồ vật";
#if UNITY_EDITOR
            if (Bai25.Player.LabPlatform.UseDeviceSimulator && !_rig.IsRealHeadsetActive)
            {
                _menuBodyText.text = "1 tay trái · 2 tay phải · 3 cả người · WASD để đi.\nRê chuột để xoay, giữ chuột phải để dịch chuyển tay.\nTay phải: nhấp dùng, G cầm, E xem, R đảo cực · B nhạc nền · M tắt tiếng.";
                return;
            }
#endif
            _menuBodyText.text = "Trigger để dùng hoặc viết phấn. Grip để cầm và thả.\nA để xem dụng cụ hoặc hướng dẫn. B để đảo cực đồng hồ.\nCần trái để đi, cần phải để xoay · Bàn phím: B nhạc nền, M tắt tiếng.";
        }

        private void BuildOptionalQuickMenu()
        {
            var go = new GameObject("VRQuickMenuCanvas");
            _menuCanvas = go.AddComponent<Canvas>();
            _menuCanvas.renderMode = RenderMode.WorldSpace;
            _menuCanvas.worldCamera = _rig != null ? _rig.RigCamera : Camera.main;
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(640f, 270f);

            CreateBg(go.transform, new Color(0.08f, 0.14f, 0.18f, 0.90f));
            _menuPhaseText = CreateTxt("Phase", go.transform, string.Empty, 19,
                new Color(0.98f, 0.88f, 0.48f), TextAlignmentOptions.Center,
                new Vector2(0.04f, 0.75f), new Vector2(0.96f, 0.93f), true);
            _menuBodyText = CreateTxt("Body", go.transform, string.Empty, 15,
                Color.white, TextAlignmentOptions.Center,
                new Vector2(0.05f, 0.34f), new Vector2(0.95f, 0.72f), false);

            CreateBtn("OpenReportBtn", go.transform, "Phiếu kết quả", new Color(0.18f, 0.58f, 0.38f, 1f),
                new Vector2(0.04f, 0.09f), new Vector2(0.28f, 0.28f), 14, () =>
                {
                    _menuCanvas.gameObject.SetActive(false);
                    _hudAdapter?.OpenReport();
                });

            CreateBtn("HudBtn", go.transform, "Đưa bảng gần", new Color(0.20f, 0.46f, 0.66f, 1f),
                new Vector2(0.295f, 0.09f), new Vector2(0.535f, 0.28f), 14, () =>
                {
                    _menuCanvas.gameObject.SetActive(false);
                    if (_hudAdapter != null && _rig.RigCamera != null)
                        _hudAdapter.ToggleOrRecenter(_rig.RigCamera.transform);
                });

            Button bgmBtn = CreateBtn("BgmToggleBtn", go.transform, "Nhạc nền: Bật", new Color(0.54f, 0.40f, 0.20f, 1f),
                new Vector2(0.55f, 0.09f), new Vector2(0.79f, 0.28f), 14, () =>
                {
                    LabAmbientAudio.ToggleBgm();
                    RefreshBgmLabel();
                });
            _bgmBtnLabel = bgmBtn.GetComponentInChildren<TMP_Text>();
            RefreshBgmLabel();

            CreateBtn("CloseBtn", go.transform, "Đóng", new Color(0.42f, 0.44f, 0.48f, 1f),
                new Vector2(0.805f, 0.09f), new Vector2(0.96f, 0.28f), 14, () => _menuCanvas.gameObject.SetActive(false));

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
            rt.localScale = Vector3.one * ToastScale;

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
