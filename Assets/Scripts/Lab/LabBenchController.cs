using System.Collections.Generic;
using Bai25.Interaction;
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
        [SerializeField] private Transform secondAmmeterSlotPoint;
        [SerializeField] private Transform voltmeterSlotPoint;

        private readonly Dictionary<Transform, InteractableObject> _installed = new();
        private Transform[] _slots;
        private BatteryItem _activeBattery;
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
            Transform firstAmmeterSlot,
            Transform secondAmmeterSlot,
            Transform voltmeterSlot)
        {
            switchLever = lever;
            lampBulbRenderer = bulbRenderer;
            lampPointLight = bulbLight;
            ammeter = ammeterMeter;
            voltmeter = voltmeterMeter;
            batterySlotPoint = batterySlot;
            ammeterSlotPoint = firstAmmeterSlot;
            secondAmmeterSlotPoint = secondAmmeterSlot;
            voltmeterSlotPoint = voltmeterSlot;
        }

        private void Awake()
        {
            _slots = new[] { batterySlotPoint, ammeterSlotPoint, secondAmmeterSlotPoint, voltmeterSlotPoint };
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

        public bool TrySelectBattery(InteractableObject battery, out string feedback)
        {
            if (_isSwitchClosed)
            {
                feedback = "Mở công tắc K trước khi đổi pin.";
                return false;
            }

            if (batterySlotPoint == null || battery.GetComponent<BatteryItem>() == null)
            {
                feedback = "Không tìm thấy pin hoặc khe pin.";
                return false;
            }

            if (_installed.TryGetValue(batterySlotPoint, out var previous) && previous != battery)
            {
                previous.ReturnHome();
            }

            Install(battery, batterySlotPoint);
            feedback = null;
            return true;
        }

        public bool TryTakeEquipment(InteractableObject device)
        {
            if (_isSwitchClosed)
            {
                return false;
            }

            foreach (Transform slot in _slots)
            {
                if (slot == null || !_installed.TryGetValue(slot, out var installed) || installed != device)
                {
                    continue;
                }

                _installed.Remove(slot);
                if (slot == batterySlotPoint)
                {
                    _activeBattery = null;
                }

                RefreshCircuit();
                break;
            }

            return true;
        }

        public bool TryPlaceEquipment(InteractableObject device, Ray aim, float reach, float radius, out string feedback)
        {
            feedback = null;
            Transform slot = FindSlot(aim, reach, radius);
            if (slot == null)
            {
                return false;
            }

            if (_isSwitchClosed)
            {
                feedback = "Mở công tắc K trước khi lắp dụng cụ.";
                return false;
            }

            bool acceptsDevice = device.DeviceKind switch
            {
                LabDeviceKind.Battery => slot == batterySlotPoint,
                LabDeviceKind.Voltmeter => slot == voltmeterSlotPoint,
                LabDeviceKind.Ammeter or LabDeviceKind.JumperWire =>
                    slot == ammeterSlotPoint || slot == secondAmmeterSlotPoint,
                _ => false
            };
            if (!acceptsDevice)
            {
                feedback = "Dụng cụ không khớp với vị trí này.";
                return false;
            }

            if (_installed.ContainsKey(slot))
            {
                feedback = "Vị trí này đã có dụng cụ.";
                return false;
            }

            if (_installed.ContainsValue(device))
            {
                feedback = "Hãy nhấc dụng cụ ra trước khi đổi vị trí.";
                return false;
            }

            Install(device, slot);
            return true;
        }

        private Transform FindSlot(Ray aim, float reach, float radius)
        {
            Transform nearest = null;
            float nearestDistance = radius * radius;
            foreach (Transform slot in _slots)
            {
                if (slot == null || !new Plane(Vector3.up, slot.position).Raycast(aim, out float distance) ||
                    distance > reach)
                {
                    continue;
                }

                float squaredDistance = (aim.GetPoint(distance) - slot.position).sqrMagnitude;
                if (squaredDistance <= nearestDistance)
                {
                    nearestDistance = squaredDistance;
                    nearest = slot;
                }
            }

            return nearest;
        }

        private void Install(InteractableObject device, Transform slot)
        {
            _installed[slot] = device;
            device.transform.SetPositionAndRotation(slot.position, slot.rotation);
            if (slot == batterySlotPoint)
            {
                _activeBattery = device.GetComponent<BatteryItem>();
            }

            RefreshCircuit();
        }

        private bool IsOccupied(Transform slot)
        {
            return slot != null && _installed.ContainsKey(slot);
        }

        private bool IsAmmeterInstalled(Transform slot)
        {
            return slot != null && _installed.TryGetValue(slot, out var device) &&
                device.DeviceKind == LabDeviceKind.Ammeter;
        }

        private void RefreshCircuit()
        {
            bool circuitClosed = _activeBattery != null && _isSwitchClosed &&
                IsOccupied(ammeterSlotPoint) && IsOccupied(secondAmmeterSlotPoint);
            decimal sourceVolts = _activeBattery != null ? (decimal)_activeBattery.Voltage : 0m;
            decimal rawCurrent = circuitClosed ? CircuitMath.CalculateRawCurrent(sourceVolts) : 0m;
            ApplyLampBrightness(CircuitMath.CalculateLampBrightness(rawCurrent, circuitClosed));

            if (ammeter != null)
            {
                bool ammeterInstalled = IsAmmeterInstalled(ammeterSlotPoint) || IsAmmeterInstalled(secondAmmeterSlotPoint);
                decimal current = ammeterInstalled ? CircuitMath.RoundCurrent(rawCurrent) : 0m;
                ammeter.SetValue(System.Math.Min(current, CircuitMath.AmmeterMaxScaleAmps));
            }

            if (voltmeter != null)
            {
                decimal voltage = circuitClosed && IsOccupied(voltmeterSlotPoint)
                    ? CircuitMath.RoundVoltage(sourceVolts)
                    : 0m;
                voltmeter.SetValue(System.Math.Min(voltage, CircuitMath.VoltmeterMaxScaleVolts));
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
