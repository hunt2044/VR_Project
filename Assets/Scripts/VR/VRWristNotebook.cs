using System.Collections.Generic;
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

        // Clean optional quick-menu toggled via Tab / M / Left Menu (NO wrist-stuck card!)
        private Canvas _menuCanvas;
        private TMP_Text _menuPhaseText;
        private TMP_Text _menuBodyText;
        private Button _menuStartClassBtn;

        // Clean initial welcome popup (dismissed immediately once user chooses)
        private Canvas _welcomeCanvas;

        // Minimal contextual floating tooltip over hovered objects
        private Canvas _tooltipCanvas;
        private TMP_Text _tooltipText;
        private float _statusToastUntil;
        private float _farWarningCooldown;

        private readonly List<Canvas> _vrUiCanvases = new List<Canvas>();
        public IReadOnlyList<Canvas> ExtraUiCanvases => _vrUiCanvases;

        public void Initialize(QuestVRRig rig, VRClassroomProps props, QuestWorldHudAdapter hudAdapter, LabBenchController bench)
        {
            _rig = rig;
            _props = props;
            _hudAdapter = hudAdapter;
            _bench = bench;
            _font = TMP_Settings.instance != null ? TMP_Settings.defaultFontAsset : null;

            BuildWelcomePopup();
            BuildOptionalQuickMenu();
            BuildFloatingTooltip();

            if (_props != null)
            {
                _props.PhaseChanged += RefreshMenuContent;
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
                _props.PhaseChanged -= RefreshMenuContent;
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

            if (WasMenuTogglePressed() || (_rig.IsRealHeadsetActive && _rig.MenuDown))
            {
                ToggleQuickMenu();
            }

            if (Time.unscaledTime < _statusToastUntil)
            {
                PositionToastInFrontOfHead();
            }

            if (_props != null && _props.Phase == ClassroomPhase.ClassFocused && _bench != null)
            {
                float dist = Vector3.Distance(_rig.transform.position, _bench.transform.position);
                if (dist > 4.8f && Time.unscaledTime >= _farWarningCooldown)
                {
                    _farWarningCooldown = Time.unscaledTime + 18f;
                    ShowToast("Đang trong giờ thực hành — mời em quay lại bàn thí nghiệm.", 3.0f);
                }
            }
        }

        private bool WasMenuTogglePressed()
        {
#if ENABLE_INPUT_SYSTEM
            Keyboard kb = Keyboard.current;
            if (kb != null && (kb.tabKey.wasPressedThisFrame || kb.mKey.wasPressedThisFrame))
                return true;
#else
            if (Input.GetKeyDown(KeyCode.Tab) || Input.GetKeyDown(KeyCode.M))
                return true;
#endif
            return false;
        }

        private void ToggleQuickMenu()
        {
            if (_menuCanvas == null) return;
            bool next = !_menuCanvas.gameObject.activeSelf;
            _menuCanvas.gameObject.SetActive(next);
            if (next)
            {
                RefreshMenuContent();
                PositionPopupInFrontOfPlayer(_menuCanvas.transform, 1.30f);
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
            if (_props != null && _props.Phase == ClassroomPhase.ClassFocused && _welcomeCanvas != null)
            {
                _welcomeCanvas.gameObject.SetActive(false);
            }
            if (_menuPhaseText == null || _menuBodyText == null || _props == null) return;
            switch (_props.Phase)
            {
                case ClassroomPhase.Tutorial:
                case ClassroomPhase.FreeExplore:
                    _menuPhaseText.text = $"PHÒNG THÍ NGHIỆM · TỰ DO ({_props.DiscoveredCount}/{VRClassroomProps.TotalDiscoverableProps} đồ vật)";
                    _menuBodyText.text = "Em có thể tự do khám phá đèn trần, quạt, rèm cửa, bảng vẽ phấn, đồng hồ, sách giáo khoa...\nKhi sẵn sàng, hãy cầm Phiếu thực hành trên bàn giáo viên hoặc bấm nút bên dưới.";
                    if (_menuStartClassBtn != null) _menuStartClassBtn.gameObject.SetActive(true);
                    break;
                case ClassroomPhase.ClassFocused:
                    _menuPhaseText.text = "TIẾT THỰC HÀNH BÀI 25 · ĐANG DIỄN RA";
                    _menuBodyText.text = "Hãy tiến tới bàn thí nghiệm ở giữa phòng để lắp mạch, đo cường độ dòng điện và hiệu điện thế.";
                    if (_menuStartClassBtn != null) _menuStartClassBtn.gameObject.SetActive(false);
                    break;
                case ClassroomPhase.AfterClassFree:
                    _menuPhaseText.text = "ĐÃ HOÀN THÀNH BÀI 25";
                    _menuBodyText.text = "Xuất sắc! Toàn bộ phòng thí nghiệm đã mở khóa tự do trở lại.";
                    if (_menuStartClassBtn != null) _menuStartClassBtn.gameObject.SetActive(false);
                    break;
            }
        }

        private void BuildWelcomePopup()
        {
            var go = new GameObject("VRWelcomePopupCanvas");
            _welcomeCanvas = go.AddComponent<Canvas>();
            _welcomeCanvas.renderMode = RenderMode.WorldSpace;
            _welcomeCanvas.worldCamera = _rig != null ? _rig.RigCamera : Camera.main;
            go.AddComponent<GraphicRaycaster>();
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(680f, 310f);
            rt.localScale = Vector3.one * 0.00120f;
            PositionPopupInFrontOfPlayer(go.transform, 1.38f);

            CreateBg(go.transform, new Color(0.08f, 0.14f, 0.18f, 0.88f));
            CreateTxt("Title", go.transform, "PHÒNG THỰC HÀNH VẬT LÍ ẢO · BÀI 25", 22,
                new Color(0.98f, 0.88f, 0.48f), TextAlignmentOptions.Center,
                new Vector2(0.05f, 0.74f), new Vector2(0.95f, 0.92f), true);

            bool isQuest = _rig != null && _rig.IsRealHeadsetActive;
            string controlsBody = isQuest
                ? "• Di chuyển: Cần gạt trái   ·   Xoay nhìn: Xoay đầu / Cần gạt phải\n" +
                  "• Tương tác / Mở sách: Cò Trigger tay phải   ·   Nhấc ghế/đồ vật: Giữ nút Grip\n" +
                  "• Bật/tắt menu nhanh bất cứ lúc nào: Nút Menu tay trái"
                : "• Di chuyển: W A S D   ·   Xoay nhìn: Giữ chuột phải + kéo (hoặc Q, Z)\n" +
                  "• Tương tác / Mở sách: Click chuột trái   ·   Nhấc ghế/bàn/đồ vật: Giữ phím G\n" +
                  "• Bật/tắt menu nhanh bất cứ lúc nào: Phím Tab hoặc M";

            CreateTxt("Body", go.transform, controlsBody,
                16, new Color(0.94f, 0.96f, 0.98f), TextAlignmentOptions.Left,
                new Vector2(0.08f, 0.30f), new Vector2(0.92f, 0.70f), false);

            CreateBtn("ExploreBtn", go.transform, "Khám phá phòng học trước", new Color(0.20f, 0.48f, 0.66f, 0.96f),
                new Vector2(0.08f, 0.08f), new Vector2(0.48f, 0.25f), 16, () =>
                {
                    _welcomeCanvas.gameObject.SetActive(false);
                    _props?.CompleteTutorial();
                });

            CreateBtn("StartNowBtn", go.transform, "Bắt đầu thí nghiệm ngay", new Color(0.18f, 0.58f, 0.38f, 0.96f),
                new Vector2(0.52f, 0.08f), new Vector2(0.92f, 0.25f), 16, () =>
                {
                    _welcomeCanvas.gameObject.SetActive(false);
                    _props?.StartFocusedClass();
                });

            _vrUiCanvases.Add(_welcomeCanvas);
        }

        private void BuildOptionalQuickMenu()
        {
            var go = new GameObject("VRQuickMenuCanvas");
            _menuCanvas = go.AddComponent<Canvas>();
            _menuCanvas.renderMode = RenderMode.WorldSpace;
            _menuCanvas.worldCamera = _rig != null ? _rig.RigCamera : Camera.main;
            go.AddComponent<GraphicRaycaster>();
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(600f, 270f);
            rt.localScale = Vector3.one * 0.00115f;

            CreateBg(go.transform, new Color(0.08f, 0.14f, 0.18f, 0.90f));
            _menuPhaseText = CreateTxt("Phase", go.transform, string.Empty, 19,
                new Color(0.98f, 0.88f, 0.48f), TextAlignmentOptions.Center,
                new Vector2(0.05f, 0.75f), new Vector2(0.95f, 0.93f), true);
            _menuBodyText = CreateTxt("Body", go.transform, string.Empty, 16,
                Color.white, TextAlignmentOptions.Center,
                new Vector2(0.06f, 0.34f), new Vector2(0.94f, 0.72f), false);

            _menuStartClassBtn = CreateBtn("StartClassBtn", go.transform, "Bắt đầu tiết học", new Color(0.18f, 0.58f, 0.38f, 1f),
                new Vector2(0.06f, 0.09f), new Vector2(0.36f, 0.28f), 15, () =>
                {
                    _menuCanvas.gameObject.SetActive(false);
                    _props?.StartFocusedClass();
                });

            CreateBtn("HudBtn", go.transform, "Kéo bảng số liệu", new Color(0.20f, 0.46f, 0.66f, 1f),
                new Vector2(0.38f, 0.09f), new Vector2(0.68f, 0.28f), 15, () =>
                {
                    _menuCanvas.gameObject.SetActive(false);
                    if (_hudAdapter != null && _rig.RigCamera != null)
                        _hudAdapter.ToggleOrRecenter(_rig.RigCamera.transform);
                });

            CreateBtn("CloseBtn", go.transform, "Đóng [Tab]", new Color(0.42f, 0.44f, 0.48f, 1f),
                new Vector2(0.70f, 0.09f), new Vector2(0.94f, 0.28f), 15, () => _menuCanvas.gameObject.SetActive(false));

            go.SetActive(false);
            _vrUiCanvases.Add(_menuCanvas);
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

        private void PositionPopupInFrontOfPlayer(Transform target, float dist)
        {
            if (_rig == null || _rig.RigCamera == null) return;
            Vector3 fwd = _rig.RigCamera.transform.forward;
            fwd.y = 0f;
            if (fwd.sqrMagnitude < 0.001f) fwd = Vector3.forward;
            fwd.Normalize();
            target.position = _rig.transform.position + Vector3.up * 1.54f + fwd * dist;
            target.rotation = Quaternion.LookRotation(fwd, Vector3.up);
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
