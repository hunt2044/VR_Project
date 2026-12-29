using System.Collections.Generic;
using Bai25.Lab;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Bai25.VR
{
    public sealed class VRWristNotebook : MonoBehaviour
    {
        private QuestVRRig _rig;
        private VRClassroomProps _props;
        private QuestWorldHudAdapter _hudAdapter;
        private LabBenchController _bench;
        private TMP_FontAsset _font;

        // Left-wrist mini notebook
        private Canvas _wristCanvas;
        private TMP_Text _wristPhaseText;
        private TMP_Text _wristTaskText;
        private Button _wristStartClassBtn;

        // Interactive 4-step onboarding popup (World Space in front of player)
        private Canvas _tutorialCanvas;
        private TMP_Text _tutTitle;
        private TMP_Text _tutBody;
        private TMP_Text _tutProgress;
        private int _tutStep; // 0: Move, 1: Look/Turn, 2: Point & Trigger, 3: Grip

        // Contextual floating 3D tooltip near hovered object
        private Canvas _tooltipCanvas;
        private TMP_Text _tooltipText;
        private float _statusToastUntil;

        private readonly List<Canvas> _vrUiCanvases = new List<Canvas>();
        private Vector3 _startPlayerPos;
        private float _startYaw;
        private float _farWarningCooldown;

        public IReadOnlyList<Canvas> ExtraUiCanvases => _vrUiCanvases;

        public void Initialize(QuestVRRig rig, VRClassroomProps props, QuestWorldHudAdapter hudAdapter, LabBenchController bench)
        {
            _rig = rig;
            _props = props;
            _hudAdapter = hudAdapter;
            _bench = bench;
            _font = TMP_Settings.instance != null ? TMP_Settings.defaultFontAsset : null;

            _startPlayerPos = rig != null ? rig.transform.position : Vector3.zero;
            _startYaw = rig != null ? rig.transform.eulerAngles.y : 0f;

            BuildWristNotebook();
            BuildTutorialPopup();
            BuildFloatingTooltip();

            if (_props != null)
            {
                _props.PhaseChanged += RefreshWristContent;
                _props.DiscoveryUpdated += RefreshWristContent;
                _props.PropFeedback += ShowToast;
            }
            if (_bench != null && _bench.Lesson != null)
            {
                _bench.Lesson.StageChanged += RefreshWristContent;
            }

            RefreshWristContent();
            RefreshTutorialStep();
        }

        private void OnDestroy()
        {
            if (_props != null)
            {
                _props.PhaseChanged -= RefreshWristContent;
                _props.DiscoveryUpdated -= RefreshWristContent;
                _props.PropFeedback -= ShowToast;
            }
            if (_bench != null && _bench.Lesson != null)
            {
                _bench.Lesson.StageChanged -= RefreshWristContent;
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

        public void ShowToast(string msg)
        {
            if (_tooltipCanvas == null || _tooltipText == null || string.IsNullOrEmpty(msg)) return;
            _statusToastUntil = Time.unscaledTime + 2.8f;
            _tooltipCanvas.gameObject.SetActive(true);
            _tooltipText.text = msg;
            PositionToastInFrontOfHead();
        }

        private void Update()
        {
            if (_rig == null) return;

            if (Time.unscaledTime < _statusToastUntil)
            {
                PositionToastInFrontOfHead();
            }

            if (_tutorialCanvas != null && _tutorialCanvas.gameObject.activeSelf)
            {
                UpdateTutorialCompletion();
            }

            // Gentle focus reminder if player wanders far from bench during ClassFocused
            if (_props != null && _props.Phase == ClassroomPhase.ClassFocused && _bench != null)
            {
                float dist = Vector3.Distance(_rig.transform.position, _bench.transform.position);
                if (dist > 3.4f && Time.unscaledTime >= _farWarningCooldown)
                {
                    _farWarningCooldown = Time.unscaledTime + 5f;
                    ShowToast("Đang trong giờ học — mời em quay lại bàn thí nghiệm!");
                }
            }
        }

        private void PositionToastInFrontOfHead()
        {
            if (_rig == null || _rig.RigCamera == null || _tooltipCanvas == null) return;
            Transform cam = _rig.RigCamera.transform;
            _tooltipCanvas.transform.position = cam.position + cam.forward * 1.15f + Vector3.down * 0.18f;
            _tooltipCanvas.transform.rotation = cam.rotation;
        }

        private void UpdateTutorialCompletion()
        {
            if (_rig == null) return;
            switch (_tutStep)
            {
                case 0:
                    if (Vector3.Distance(_rig.transform.position, _startPlayerPos) > 0.35f)
                        AdvanceTutorialStep();
                    break;
                case 1:
                    if (Mathf.Abs(Mathf.DeltaAngle(_rig.transform.eulerAngles.y, _startYaw)) > 16f)
                        AdvanceTutorialStep();
                    break;
                case 2:
                    if (_rig.TriggerDown)
                        AdvanceTutorialStep();
                    break;
                case 3:
                    if (_rig.GripDown)
                        FinishTutorial();
                    break;
            }
        }

        private void AdvanceTutorialStep()
        {
            _tutStep++;
            if (_tutStep >= 4)
            {
                FinishTutorial();
                return;
            }
            _startYaw = _rig.transform.eulerAngles.y;
            RefreshTutorialStep();
        }

        private void FinishTutorial()
        {
            if (_tutorialCanvas != null) _tutorialCanvas.gameObject.SetActive(false);
            _props?.CompleteTutorial();
            RefreshWristContent();
        }

        private void ReopenTutorial()
        {
            _tutStep = 0;
            if (_rig != null)
            {
                _startPlayerPos = _rig.transform.position;
                _startYaw = _rig.transform.eulerAngles.y;
            }
            if (_tutorialCanvas != null)
            {
                _tutorialCanvas.gameObject.SetActive(true);
                PositionPopupInFrontOfPlayer(_tutorialCanvas.transform, 1.35f);
            }
            RefreshTutorialStep();
        }

        private void RefreshTutorialStep()
        {
            if (_tutTitle == null || _tutBody == null || _tutProgress == null) return;
            _tutProgress.text = $"Hướng dẫn làm quen VR  ·  Bước {_tutStep + 1} / 4";
            switch (_tutStep)
            {
                case 0:
                    _tutTitle.text = "1. Di chuyển trong phòng học";
                    _tutBody.text = "Đẩy Cần gạt trái (hoặc bấm W A S D trên máy tính) để bước đi vài bước quanh phòng.";
                    break;
                case 1:
                    _tutTitle.text = "2. Xoay góc nhìn";
                    _tutBody.text = "Xoay đầu / gạt Cần phải (hoặc giữ Chuột phải + kéo / bấm Q, Z trên máy tính) để nhìn quanh lớp học.";
                    break;
                case 2:
                    _tutTitle.text = "3. Trỏ tia & Tương tác";
                    _tutBody.text = "Hướng tay phải vào vật tương tác (tia sáng xanh/vàng sẽ tự hiện) rồi bấm Cò Trigger (hoặc Click chuột trái).";
                    break;
                case 3:
                    _tutTitle.text = "4. Cầm nắm dụng cụ";
                    _tutBody.text = "Bóp nút Grip ở tay cầm phải (hoặc giữ phím G trên máy tính) để bàn tay nắm lại và nhấc đồ vật. Bóp thử ngay để vào Giờ ra chơi!";
                    break;
            }
        }

        private void RefreshWristContent()
        {
            if (_wristPhaseText == null || _wristTaskText == null || _props == null) return;

            switch (_props.Phase)
            {
                case ClassroomPhase.Tutorial:
                    _wristPhaseText.text = "SỔ TAY · LÀM QUEN";
                    _wristTaskText.text = "Hoàn thành 4 bước trên bảng trước mặt (hoặc bấm Bỏ qua).";
                    if (_wristStartClassBtn != null) _wristStartClassBtn.gameObject.SetActive(true);
                    break;
                case ClassroomPhase.FreeExplore:
                    _wristPhaseText.text = $"GIỜ RA CHƠI ({_props.DiscoveredCount}/{VRClassroomProps.TotalDiscoverableProps} món)";
                    _wristTaskText.text = "Tự do khám phá đèn, quạt, bảng vẽ phấn, rèm, sách, thùng rác...\nBấm chuông vàng trên tường để vào tiết!";
                    if (_wristStartClassBtn != null) _wristStartClassBtn.gameObject.SetActive(true);
                    break;
                case ClassroomPhase.ClassFocused:
                    string stage = _bench != null && _bench.Lesson != null ? _bench.Lesson.Stage.ToString() : "Bài 25";
                    _wristPhaseText.text = "GIỜ HỌC TẬP TRUNG";
                    _wristTaskText.text = $"Đang thực hành Bài 25 ({stage}).\nNhìn bảng phấn cạnh bàn để đo & ghi số liệu.";
                    if (_wristStartClassBtn != null) _wristStartClassBtn.gameObject.SetActive(false);
                    break;
                case ClassroomPhase.AfterClassFree:
                    _wristPhaseText.text = $"HOÀN THÀNH ({_props.DiscoveredCount}/{VRClassroomProps.TotalDiscoverableProps} món)";
                    _wristTaskText.text = "Tiết học đã xong! Cả phòng đã mở khóa tự do trở lại.";
                    if (_wristStartClassBtn != null) _wristStartClassBtn.gameObject.SetActive(false);
                    break;
            }
        }

        private void BuildWristNotebook()
        {
            if (_rig == null || _rig.LeftHandTransform == null) return;

            var go = new GameObject("WristNotebookCanvas");
            go.transform.SetParent(_rig.LeftHandTransform, false);
            go.transform.localPosition = new Vector3(0.02f, 0.095f, 0.02f);
            go.transform.localRotation = Quaternion.Euler(28f, 18f, 0f);

            _wristCanvas = go.AddComponent<Canvas>();
            _wristCanvas.renderMode = RenderMode.WorldSpace;
            _wristCanvas.worldCamera = _rig.RigCamera;
            go.AddComponent<GraphicRaycaster>();
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(340f, 220f);
            rt.localScale = Vector3.one * 0.00062f;

            CreateBg(go.transform, new Color(0.08f, 0.20f, 0.16f, 0.94f));
            _wristPhaseText = CreateTxt("Phase", go.transform, "SỔ TAY", 19, new Color(0.98f, 0.85f, 0.40f), TextAlignmentOptions.Left,
                new Vector2(0.06f, 0.76f), new Vector2(0.94f, 0.95f), true);
            _wristTaskText = CreateTxt("Task", go.transform, string.Empty, 15, Color.white, TextAlignmentOptions.TopLeft,
                new Vector2(0.06f, 0.34f), new Vector2(0.94f, 0.74f), false);

            _wristStartClassBtn = CreateBtn("StartClassBtn", go.transform, "Vào tiết", new Color(0.18f, 0.56f, 0.36f, 1f),
                new Vector2(0.05f, 0.06f), new Vector2(0.35f, 0.28f), 14, () =>
                {
                    if (_tutorialCanvas != null) _tutorialCanvas.gameObject.SetActive(false);
                    _props?.StartFocusedClass();
                });

            CreateBtn("HudBtn", go.transform, "Kéo bảng", new Color(0.20f, 0.44f, 0.62f, 1f),
                new Vector2(0.37f, 0.06f), new Vector2(0.66f, 0.28f), 14, () =>
                {
                    if (_hudAdapter != null && _rig.RigCamera != null)
                        _hudAdapter.ToggleOrRecenter(_rig.RigCamera.transform);
                });

            CreateBtn("HelpBtn", go.transform, "Hướng dẫn", new Color(0.68f, 0.48f, 0.16f, 1f),
                new Vector2(0.68f, 0.06f), new Vector2(0.95f, 0.28f), 14, ReopenTutorial);

            _vrUiCanvases.Add(_wristCanvas);
        }

        private void BuildTutorialPopup()
        {
            var go = new GameObject("VRTutorialPopupCanvas");
            _tutorialCanvas = go.AddComponent<Canvas>();
            _tutorialCanvas.renderMode = RenderMode.WorldSpace;
            _tutorialCanvas.worldCamera = _rig != null ? _rig.RigCamera : Camera.main;
            go.AddComponent<GraphicRaycaster>();
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(680f, 320f);
            rt.localScale = Vector3.one * 0.00125f;
            PositionPopupInFrontOfPlayer(go.transform, 1.35f);

            CreateBg(go.transform, new Color(0.09f, 0.21f, 0.17f, 0.96f));
            _tutProgress = CreateTxt("Prog", go.transform, string.Empty, 16, new Color(0.65f, 0.92f, 0.75f), TextAlignmentOptions.Center,
                new Vector2(0.05f, 0.80f), new Vector2(0.95f, 0.94f), true);
            _tutTitle = CreateTxt("Title", go.transform, string.Empty, 24, new Color(0.98f, 0.85f, 0.40f), TextAlignmentOptions.Center,
                new Vector2(0.05f, 0.60f), new Vector2(0.95f, 0.78f), true);
            _tutBody = CreateTxt("Body", go.transform, string.Empty, 18, Color.white, TextAlignmentOptions.Center,
                new Vector2(0.06f, 0.26f), new Vector2(0.94f, 0.58f), false);

            CreateBtn("SkipTutBtn", go.transform, "Bỏ qua hướng dẫn → Vào giờ ra chơi", new Color(0.20f, 0.44f, 0.62f, 1f),
                new Vector2(0.18f, 0.06f), new Vector2(0.82f, 0.22f), 16, FinishTutorial);

            _vrUiCanvases.Add(_tutorialCanvas);
        }

        private void BuildFloatingTooltip()
        {
            var go = new GameObject("VRContextualTooltip");
            _tooltipCanvas = go.AddComponent<Canvas>();
            _tooltipCanvas.renderMode = RenderMode.WorldSpace;
            _tooltipCanvas.worldCamera = _rig != null ? _rig.RigCamera : Camera.main;
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(560f, 84f);
            rt.localScale = Vector3.one * 0.00085f;

            CreateBg(go.transform, new Color(0.06f, 0.14f, 0.11f, 0.90f));
            _tooltipText = CreateTxt("TipTxt", go.transform, string.Empty, 20, new Color(0.98f, 0.94f, 0.78f),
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
            target.position = _rig.transform.position + Vector3.up * 1.55f + fwd * dist;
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
