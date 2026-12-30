using Bai25.Lab;
using Bai25.UI;
using UnityEngine;

namespace Bai25.Interaction
{
    /// <summary>
    /// Đánh dấu một vật thể 3D có thể nhìn/highlight, bấm E tương tác, hoặc giữ chuột trái để cầm/thả.
    /// </summary>
    public sealed class InteractableObject : MonoBehaviour
    {
        [SerializeField] private LabDeviceKind deviceKind = LabDeviceKind.None;
        [SerializeField] private string promptText = "[E] Tương tác";
        [SerializeField] private bool canHoldWithMouse;
        [SerializeField] private Renderer[] highlightRenderers;

        private Vector3 _homePosition;
        private Quaternion _homeRotation;
        private Color[] _originalEmissions;
        private bool _isHighlighted;
        private bool _isReversedPolarity;

        public bool IsReversedPolarity => _isReversedPolarity;

        public void SetReversedPolarity(bool reversed)
        {
            _isReversedPolarity = reversed;
            RefreshPrompt();
        }

        public void TogglePolarity()
        {
            SetReversedPolarity(!_isReversedPolarity);
        }

        public LabDeviceKind DeviceKind => deviceKind;
        public string PromptText => promptText;
        public void RefreshPrompt()
        {
            if (deviceKind == LabDeviceKind.ReportSheet)
            {
                promptText = "Phiếu kết quả   ·   Nhấp chuột hoặc nhấn E để mở";
                return;
            }
            string title = DeviceInspector.DeviceName(deviceKind);
            if (TryGetComponent(out BatteryItem source))
                title += " " + source.Voltage.ToString("0.0", System.Globalization.CultureInfo.GetCultureInfo("vi-VN")) + " V";
            string polHint = (deviceKind == LabDeviceKind.Ammeter || deviceKind == LabDeviceKind.Voltmeter)
                ? (_isReversedPolarity ? " · Cực: NGƯỢC [R]" : " · Cực: Đúng [R]")
                : string.Empty;
            promptText = title + polHint + (deviceKind switch
            {
                LabDeviceKind.Battery => "   ·   Nhấp để chỉnh   ·   E để lắp   ·   Giữ để kéo",
                LabDeviceKind.Switch => "   ·   Nhấp để xem   ·   E để đóng hoặc mở",
                LabDeviceKind.Rheostat => "   ·   Giữ chuột trái và kéo ngang   ·   E để nhập số",
                LabDeviceKind.Blackboard => "   ·   Giữ chuột trái để viết phấn   ·   E để xem hướng dẫn",
                _ when canHoldWithMouse => "   ·   Nhấp để xem   ·   Giữ để kéo",
                _ => "   ·   Nhấp để xem"
            });
        }
        public bool CanHoldWithMouse => canHoldWithMouse;
        public Vector3 HomePosition => _homePosition;
        public Quaternion HomeRotation => _homeRotation;

        public void Configure(LabDeviceKind kind, string prompt, bool holdable, params Renderer[] renderers)
        {
            deviceKind = kind;
            promptText = prompt;
            canHoldWithMouse = holdable;
            highlightRenderers = renderers;
        }

        private void Awake() => SetHomePose(transform.position, transform.rotation);

        internal void SetHomePose(Vector3 position, Quaternion rotation)
        {
            _homePosition = position;
            _homeRotation = rotation;
        }

        private void Start() => RefreshPrompt();

        private void CacheEmissions()
        {
            if (highlightRenderers == null || highlightRenderers.Length == 0)
            {
                highlightRenderers = GetComponentsInChildren<Renderer>();
            }

            _originalEmissions = new Color[highlightRenderers.Length];
            for (int i = 0; i < highlightRenderers.Length; i++)
            {
                if (highlightRenderers[i] != null && highlightRenderers[i].material != null &&
                    highlightRenderers[i].material.HasProperty("_EmissionColor"))
                {
                    _originalEmissions[i] = highlightRenderers[i].material.GetColor("_EmissionColor");
                }
            }
        }

        public void SetHighlighted(bool highlighted)
        {
            if (_isHighlighted == highlighted)
            {
                return;
            }

            _isHighlighted = highlighted;

            // Bóng đèn tự điều khiển emission theo độ sáng mạch điện
            if (deviceKind == LabDeviceKind.Lamp)
            {
                return;
            }

            if (_originalEmissions == null) CacheEmissions();
            for (int i = 0; i < highlightRenderers.Length; i++)
            {
                Renderer r = highlightRenderers[i];
                if (r == null || r.material == null)
                {
                    continue;
                }

                Material mat = r.material;
                if (highlighted)
                {
                    mat.SetColor("_EmissionColor", new Color(0.22f, 0.36f, 0.50f));
                    mat.EnableKeyword("_EMISSION");
                }
                else
                {
                    Color orig = i < _originalEmissions.Length ? _originalEmissions[i] : Color.black;
                    mat.SetColor("_EmissionColor", orig);
                    if (orig.maxColorComponent <= 0.001f)
                    {
                        mat.DisableKeyword("_EMISSION");
                    }
                }
            }
        }

        public void ReturnHome()
        {
            transform.SetPositionAndRotation(_homePosition, _homeRotation);
        }
    }
}
