using System.Globalization;
using TMPro;
using UnityEngine;

namespace Bai25.Lab
{
    /// <summary>
    /// Điều khiển kim xoay (Transform) và màn hình số TextMeshPro world space trên đồng hồ 3D.
    /// </summary>
    public sealed class MeterNeedle3D : MonoBehaviour
    {
        private static readonly CultureInfo ViCulture = new CultureInfo("vi-VN");

        [SerializeField] private Transform needleTransform;
        [SerializeField] private TMP_Text digitalText;
        [SerializeField] private float maxScale = 0.5f;
        [SerializeField] private string unit = "A";
        [SerializeField] private string format = "0.00";
        [SerializeField] private float zeroAngleDeg = 55f;
        [SerializeField] private float maxAngleDeg = -55f;

        private float _targetAngle;
        private float _currentAngle;
        private float _angleVelocity;
        private bool _isOverScale;
        private Texture2D _runtimeDial;

        public void Configure(Transform needle, TMP_Text readout, float maxVal, string meterUnit, string numFormat)
        {
            needleTransform = needle;
            digitalText = readout;
            maxScale = maxVal;
            unit = meterUnit;
            format = numFormat;
            _currentAngle = zeroAngleDeg;
            _targetAngle = zeroAngleDeg;
            _angleVelocity = 0f;
            SetValue(0m);
        }

        public void SetMaxScale(float maxVal)
        {
            if (_runtimeDial != null && Mathf.Approximately(maxScale, maxVal)) return;
            maxScale = maxVal;
            var dial = needleTransform != null ? needleTransform.parent.Find("Dial") : null;
            if (dial == null || !dial.TryGetComponent<Renderer>(out var renderer)) return;

            if (_runtimeDial != null) Destroy(_runtimeDial);
            _runtimeDial = MeterDialTexture.Create((decimal)maxVal, unit);
            var properties = new MaterialPropertyBlock();
            renderer.GetPropertyBlock(properties);
            properties.SetTexture("_BaseMap", _runtimeDial);
            properties.SetTexture("_MainTex", _runtimeDial);
            renderer.SetPropertyBlock(properties);
        }

        private void OnDestroy()
        {
            if (_runtimeDial != null) Destroy(_runtimeDial);
        }

        public void SetValue(decimal rawValue, bool reversedPolarity = false, bool overScale = false)
        {
            _isOverScale = overScale && !reversedPolarity;

            if (reversedPolarity && rawValue > 0m)
            {
                _targetAngle = zeroAngleDeg + 18f;
                if (digitalText != null)
                {
                    digitalText.text = "NGƯỢC";
                }
                return;
            }

            float val = (float)rawValue;
            float ratio = maxScale > 0f ? Mathf.Clamp01(val / maxScale) : 0f;
            _targetAngle = Mathf.Lerp(zeroAngleDeg, maxAngleDeg, ratio);

            if (digitalText != null)
            {
                if (overScale)
                {
                    digitalText.text = "QUÁ THANG";
                }
                else
                {
                    decimal roundedValue = unit == "A"
                        ? CircuitMath.RoundCurrent(rawValue) : CircuitMath.RoundVoltage(rawValue);
                    digitalText.text = $"{roundedValue.ToString(format, ViCulture)} {unit}";
                }
            }
        }

        private void Update()
        {
            if (needleTransform == null)
            {
                return;
            }

            // Chuyển động lò xo giảm chấn nhẹ (hơi lố rồi ổn định trong ~0,4–0,6 s).
            // Chỉ làm mượt phần hiển thị; giá trị đọc/ghi vẫn lấy từ CircuitMath.
            float dt = Mathf.Min(Time.deltaTime, 0.05f);
            const float stiffness = 140f;
            const float damping = 13.5f;

            float displacement = _targetAngle - _currentAngle;
            _angleVelocity += (displacement * stiffness - _angleVelocity * damping) * dt;
            _currentAngle += _angleVelocity * dt;

            float displayAngle = _currentAngle;
            if (_isOverScale)
            {
                displayAngle = maxAngleDeg + Mathf.Sin(Time.unscaledTime * 48f) * 2.2f;
            }

            needleTransform.localRotation = Quaternion.Euler(0f, 0f, displayAngle);
        }
    }
}
