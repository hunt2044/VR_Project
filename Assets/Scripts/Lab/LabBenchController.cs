using UnityEngine;

namespace Bai25.Lab
{
    /// <summary>
    /// Quản lý trạng thái bàn thí nghiệm 3D: pin đang chọn, công tắc (cần gạt xoay mượt),
    /// độ sáng bóng đèn (dùng dòng chưa làm tròn), và cập nhật kim + số trên Ampe kế / Vôn kế.
    /// </summary>
    public sealed class LabBenchController : MonoBehaviour
    {
        [Header("Circuit Components")]
        [SerializeField] private Transform switchLever;
        [SerializeField] private Renderer lampBulbRenderer;
        [SerializeField] private Light lampPointLight;
        [SerializeField] private MeterNeedle3D ammeter;
        [SerializeField] private MeterNeedle3D voltmeter;

        [Header("Board Slots")]
        [SerializeField] private Transform batterySlotPoint;
        [SerializeField] private Transform ammeterSlotPoint;
        [SerializeField] private Transform voltmeterSlotPoint;
        [SerializeField] private Transform lampSlotPoint;

        private BatteryItem _activeBattery;
        private Vector3 _activeBatteryHomePos;
        private Quaternion _activeBatteryHomeRot;
        private bool _isSwitchClosed;
        private Material _lampRuntimeMaterial;

        public bool IsSwitchClosed => _isSwitchClosed;
        public BatteryItem ActiveBattery => _activeBattery;

        public void Configure(
            Transform lever,
            Renderer bulbRenderer,
            Light bulbLight,
            MeterNeedle3D ammeterMeter,
            MeterNeedle3D voltmeterMeter,
            Transform batterySlot,
            Transform ammeterSlot,
            Transform voltmeterSlot,
            Transform lampSlot)
        {
            switchLever = lever;
            lampBulbRenderer = bulbRenderer;
            lampPointLight = bulbLight;
            ammeter = ammeterMeter;
            voltmeter = voltmeterMeter;
            batterySlotPoint = batterySlot;
            ammeterSlotPoint = ammeterSlot;
            voltmeterSlotPoint = voltmeterSlot;
            lampSlotPoint = lampSlot;
        }

        private void Start()
        {
            RefreshCircuit();
        }

        private void Update()
        {
            if (switchLever != null)
            {
                float targetX = _isSwitchClosed ? 28f : -35f;
                Quaternion targetRot = Quaternion.Euler(targetX, 0f, 0f);
                switchLever.localRotation = Quaternion.Slerp(switchLever.localRotation, targetRot, Time.deltaTime * 10f);
            }
        }

        public void ToggleSwitch()
        {
            _isSwitchClosed = !_isSwitchClosed;
            RefreshCircuit();
        }

        public void SelectBattery(BatteryItem battery, Vector3 batteryHomePos, Quaternion batteryHomeRot)
        {
            if (battery == null)
            {
                return;
            }

            if (_activeBattery != null && _activeBattery != battery)
            {
                _activeBattery.transform.SetPositionAndRotation(_activeBatteryHomePos, _activeBatteryHomeRot);
            }

            _activeBattery = battery;
            _activeBatteryHomePos = batteryHomePos;
            _activeBatteryHomeRot = batteryHomeRot;

            if (batterySlotPoint != null)
            {
                _activeBattery.transform.position = batterySlotPoint.position;
                _activeBattery.transform.rotation = batterySlotPoint.rotation;
            }

            RefreshCircuit();
        }

        public void ClearActiveBatteryIfMatches(BatteryItem battery)
        {
            if (_activeBattery == battery)
            {
                _activeBattery = null;
                RefreshCircuit();
            }
        }

        public Transform GetSnapSlot(LabDeviceKind kind)
        {
            switch (kind)
            {
                case LabDeviceKind.Battery: return batterySlotPoint;
                case LabDeviceKind.Ammeter: return ammeterSlotPoint;
                case LabDeviceKind.Voltmeter: return voltmeterSlotPoint;
                case LabDeviceKind.Lamp: return lampSlotPoint;
                default: return null;
            }
        }

        public void RefreshCircuit()
        {
            bool hasBattery = _activeBattery != null;
            decimal sourceVolts = hasBattery ? (decimal)_activeBattery.Voltage : 0m;
            decimal rawCurrent = hasBattery ? CircuitMath.CalculateRawCurrent(sourceVolts) : 0m;

            // Độ sáng đèn dùng giá trị CHƯA làm tròn
            float brightness = CircuitMath.CalculateLampBrightness(rawCurrent, hasBattery && _isSwitchClosed);
            ApplyLampBrightness(brightness);

            if (ammeter != null)
            {
                decimal shownAmps = (hasBattery && _isSwitchClosed)
                    ? CircuitMath.RoundCurrent(rawCurrent)
                    : 0m;
                if (shownAmps > CircuitMath.AmmeterMaxScaleAmps)
                {
                    shownAmps = CircuitMath.AmmeterMaxScaleAmps;
                }
                ammeter.SetValue(shownAmps);
            }

            if (voltmeter != null)
            {
                decimal shownVolts = hasBattery
                    ? CircuitMath.RoundVoltage(sourceVolts)
                    : 0m;
                if (shownVolts > CircuitMath.VoltmeterMaxScaleVolts)
                {
                    shownVolts = CircuitMath.VoltmeterMaxScaleVolts;
                }
                voltmeter.SetValue(shownVolts);
            }
        }

        private void ApplyLampBrightness(float brightness)
        {
            if (lampPointLight != null)
            {
                lampPointLight.intensity = brightness * 3.5f;
                lampPointLight.enabled = brightness > 0.001f;
            }

            if (lampBulbRenderer != null)
            {
                if (_lampRuntimeMaterial == null)
                {
                    _lampRuntimeMaterial = lampBulbRenderer.material;
                }

                if (_lampRuntimeMaterial != null)
                {
                    Color emission = new Color(1.0f, 0.85f, 0.35f) * (brightness * 3.2f);
                    _lampRuntimeMaterial.SetColor("_EmissionColor", emission);
                    if (brightness > 0.001f)
                    {
                        _lampRuntimeMaterial.EnableKeyword("_EMISSION");
                    }
                    else
                    {
                        _lampRuntimeMaterial.DisableKeyword("_EMISSION");
                    }
                }
            }
        }
    }
}
