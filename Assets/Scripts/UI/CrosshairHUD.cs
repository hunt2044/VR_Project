using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Bai25.UI
{
    public sealed class CrosshairHUD : MonoBehaviour
    {
        [SerializeField] private Image crosshairDot;
        [SerializeField] private TMP_Text promptText;
        private Image _plate;
        private Material _outlinedFont;
        private bool _inspecting;

        public void Configure(Image dot, TMP_Text prompt)
        {
            crosshairDot = dot;
            promptText = prompt;
            SetPrompt(string.Empty);
        }

        private void Start()
        {
            var scaler = GetComponent<CanvasScaler>();
            scaler.referenceResolution = new Vector2(1280, 800);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            var rim = crosshairDot.gameObject.AddComponent<Outline>();
            rim.effectColor = InspectorLayout.Ink;
            rim.effectDistance = new Vector2(2, -2);
            var rect = promptText.rectTransform;
            rect.anchorMax = rect.anchorMin = new Vector2(0.5f, 0);
            rect.anchoredPosition = new Vector2(0, 74);
            rect.sizeDelta = new Vector2(1060, 62);
            promptText.fontStyle = FontStyles.Bold;
            promptText.fontSize = 22;
            promptText.color = Color.white;
            _plate = InspectorLayout.Box(transform, "Prompt background", 0, 74, 1080, 62).gameObject.AddComponent<Image>();
            _plate.rectTransform.anchorMax = _plate.rectTransform.anchorMin = rect.anchorMin;
            _plate.transform.SetAsFirstSibling();
            _plate.color = InspectorLayout.Ink;
            _plate.raycastTarget = false;
            _plate.enabled = false;
            var bench = FindAnyObjectByType<Bai25.Lab.LabBenchController>();
            if (bench != null) ApplyWorldContrast(bench.transform);
            var platform = FindAnyObjectByType<Bai25.Player.LabPlatform>();
            var interactor = platform.ActiveInteractor;
            var player = platform.GetComponent<Bai25.Player.FirstPersonController>();
            if (bench != null)
            {
                var lessonHud = gameObject.AddComponent<LessonHUDController>();
                lessonHud.Initialize(bench, interactor, player);
                if (TryGetComponent(out Bai25.VR.QuestWorldHudAdapter adapter) && adapter.enabled)
                    adapter.Initialize(lessonHud, bench, player);
            }
            if (bench != null && bench.GetComponent<Bai25.Visuals.LabVisualEffects>() == null)
            {
                var vfx = bench.gameObject.AddComponent<Bai25.Visuals.LabVisualEffects>();
                vfx.Initialize(bench, interactor);
            }
            if (bench != null && bench.GetComponent<Bai25.Audio.LabAudioFeedback>() == null)
            {
                var sfx = bench.gameObject.AddComponent<Bai25.Audio.LabAudioFeedback>();
                sfx.Initialize(bench, interactor);
            }
            if (bench != null && bench.GetComponent<Bai25.Audio.LabAmbientAudio>() == null)
            {
                var amb = bench.gameObject.AddComponent<Bai25.Audio.LabAmbientAudio>();
                amb.Initialize(platform != null ? platform.GetComponent<CharacterController>() : null);
            }
        }

        private void ApplyWorldContrast(Transform bench)
        {
            foreach (var label in bench.GetComponentsInChildren<TextMeshPro>())
            {
                if (_outlinedFont == null)
                {
                    _outlinedFont = new Material(label.fontSharedMaterial);
                    _outlinedFont.SetColor("_OutlineColor", new Color32(2, 9, 18, 255));
                    _outlinedFont.SetFloat("_OutlineWidth", 0.19f);
                    _outlinedFont.EnableKeyword("OUTLINE_ON");
                }
                label.fontSharedMaterial = _outlinedFont;
                label.fontStyle |= FontStyles.Bold;
                label.color = label.name == "DigitalReadout" ? InspectorLayout.Mint :
                    label.name.EndsWith("Heading") ? InspectorLayout.Gold : Color.white;
                label.textWrappingMode = TextWrappingModes.NoWrap;
                if (label.name == "DigitalReadout")
                {
                    // Keep longer warnings inside the LCD, clear of the adjacent meter name.
                    label.fontSizeMin = 0.14f;
                    label.fontSizeMax = 0.33f;
                    label.enableAutoSizing = true;
                }
                if (label.name == "MeterName") label.fontSize = 0.127f;
                if (label.name == "Setup") label.text = "Nhấp để xem và chỉnh. Nhấn E để lắp nguồn hoặc bật, tắt K.";
                if (label.name == "Controls") label.text = "Giữ chuột trái để kéo · Mở K trước khi lắp, tháo dụng cụ.";
                label.UpdateMeshPadding();
            }
        }

        public void SetInspecting(bool inspecting)
        {
            _inspecting = inspecting;
            crosshairDot.enabled = !inspecting;
            SetPrompt(string.Empty);
        }

        public void SetPrompt(string text)
        {
            if (promptText == null) return;
            if (!_inspecting && GetComponent<Canvas>().renderMode != RenderMode.WorldSpace && Cursor.lockState != CursorLockMode.Locked)
                text = "Nhấp vào màn hình để điều khiển";
            text ??= string.Empty;
            if (_plate != null && promptText.text != text)
                _plate.rectTransform.sizeDelta = new Vector2(Mathf.Min(1080, promptText.GetPreferredValues(text).x + 56), 62);
            promptText.text = text;
            promptText.enabled = text.Length > 0;
            if (_plate != null) _plate.enabled = promptText.enabled;
        }

        private void OnDestroy()
        {
            if (_outlinedFont != null) Destroy(_outlinedFont);
        }
    }
}
