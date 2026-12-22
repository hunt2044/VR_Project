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

        public void Configure(Transform needle, TMP_Text readout, float maxVal, string meterUnit, string numFormat)
        {
            needleTransform = needle;
            digitalText = readout;
            maxScale = maxVal;
            unit = meterUnit;
            format = numFormat;
            SetValue(0m);
        }

        public void SetMaxScale(float maxVal)
        {
            maxScale = maxVal;
        }

        public void SetValue(decimal rawValue, bool reversedPolarity = false, bool overScale = false)
        {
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

            Quaternion targetRot = Quaternion.Euler(0f, 0f, _targetAngle);
            needleTransform.localRotation = Quaternion.Slerp(needleTransform.localRotation, targetRot, Time.deltaTime * 12f);
        }
    }
}
