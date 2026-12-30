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
        public static Quaternion SwitchOpenRotation => Quaternion.AngleAxis(38f, Vector3.forward);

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
        [SerializeField] private Transform voltmeterSourceSlotPoint;
        [SerializeField] private Transform lampSlotPoint;

        private readonly Dictionary<Transform, InteractableObject> _installed = new();
        private Transform[] _slots;
        private BatteryItem _activeBattery;
        private bool _isSwitchClosed;
        private Material _lampRuntimeMaterial;

        private AdjustableBoard _board;
        private InteractableObject _lampInteractable;
        private InteractableObject _ammeterInteractable;
        private InteractableObject _voltmeterInteractable;
        private readonly List<BatteryItem> _batteries = new List<BatteryItem>();
        private readonly List<InteractableObject> _jumpers = new List<InteractableObject>();

        public Lesson25Simulation Lesson { get; private set; }
        public event System.Action<LiveCircuitEvaluation> EvaluationUpdated;
        public event System.Action SourceVoltageChanged;

        public decimal GetSourceVoltage(int index) =>
            index < _batteries.Count ? (decimal)_batteries[index].Voltage : Lesson.Params.BatteryVolts[index];

        public decimal RheostatOhms { get; private set; }
        public CircuitMath.Reading Reading { get; private set; }
        public bool IsComplete => _activeBattery != null &&
                                  (lampSlotPoint == null || IsOccupied(lampSlotPoint)) &&
                                  IsOccupied(ammeterSlotPoint) &&
                                  IsOccupied(secondAmmeterSlotPoint);
        public bool IsInstalled(InteractableObject device) => _installed.ContainsValue(device);
        public bool IsSwitchClosed => _isSwitchClosed;
        public BatteryItem ActiveBattery => _activeBattery;

        // Visual-only read-only accessors for LabVisualEffects (Stage 2)
        public Transform LampBulbTransform => lampBulbRenderer != null ? lampBulbRenderer.transform : null;
        public Vector3 LooseLampPosition => transform.TransformPoint(0.82f, 0.90f, -0.29f);
        public Transform BatterySlotTransform => batterySlotPoint;
        public Transform FirstAmmeterSlotTransform => ammeterSlotPoint;
        public Transform SecondAmmeterSlotTransform => secondAmmeterSlotPoint;
        public IEnumerable<Transform> AllSlotTransforms => _slots;

        public bool DoesSlotAccept(LabDeviceKind kind, Transform slot)
        {
            if (slot == null) return false;
            return kind switch
            {
                LabDeviceKind.Battery => slot == batterySlotPoint,
                LabDeviceKind.Lamp => slot == lampSlotPoint,
                LabDeviceKind.Voltmeter => slot == voltmeterSlotPoint || slot == voltmeterSourceSlotPoint,
                LabDeviceKind.Ammeter or LabDeviceKind.JumperWire =>
                    slot == ammeterSlotPoint || slot == secondAmmeterSlotPoint,
                _ => false
            };
        }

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
            Lesson = new Lesson25Simulation();
            Lesson.ProgressReset += ResetBench;
            Lesson.ParamsChanged += ApplyConfiguredParameters;
            EnsureExtraSlots();
            _slots = new[]
            {
                batterySlotPoint,
                ammeterSlotPoint,
                secondAmmeterSlotPoint,
                voltmeterSlotPoint,
                voltmeterSourceSlotPoint,
                lampSlotPoint
            };
        }

        public void EnsureExtraSlots()
        {
            Transform board = batterySlotPoint != null ? batterySlotPoint.parent : null;
            if (board != null && voltmeterSourceSlotPoint == null)
            {
                Transform existing = board.Find("Slot_Voltmeter_Source");
                if (existing != null)
                {
                    voltmeterSourceSlotPoint = existing;
                }
                else
                {
                    // Keep both voltmeter positions on the front row, clear of A(2).
                    Vector3 offset = Vector3.right *
                        (secondAmmeterSlotPoint.localPosition.x - voltmeterSlotPoint.localPosition.x);
                    voltmeterSourceSlotPoint = Instantiate(voltmeterSlotPoint, board);
                    voltmeterSourceSlotPoint.name = "Slot_Voltmeter_Source";
                    voltmeterSourceSlotPoint.localPosition += offset;
                    foreach (string suffix in new[] { "_Plate", "_Positive", "_Negative", "_Label" })
                    {
                        var part = Instantiate(board.Find(voltmeterSlotPoint.name + suffix), board);
                        part.name = voltmeterSourceSlotPoint.name + suffix;
                        part.localPosition += offset;
                        if (suffix == "_Label") part.GetComponent<TMPro.TMP_Text>().text = "V • NGUỒN";
                    }
                }
            }

            if (lampSlotPoint == null && lampBulbRenderer != null)
            {
                Transform lampRoot = lampBulbRenderer.transform.parent;
                if (lampRoot != null && lampRoot.parent != null)
                {
                    var go = new GameObject("Slot_Lamp");
                    go.transform.SetParent(lampRoot.parent, false);
                    go.transform.position = lampRoot.position;
                    go.transform.rotation = lampRoot.rotation;
                    lampSlotPoint = go.transform;
                }
            }
        }

        private void Start()
        {
            _board = new AdjustableBoard(batterySlotPoint, switchLever.parent, lampBulbRenderer.transform.parent);
            CacheSceneDevices();
            ApplyConfiguredParameters();
        }

        private void CacheSceneDevices()
        {
            _batteries.Clear();
            _jumpers.Clear();

            foreach (var b in GetComponentsInChildren<BatteryItem>(true))
            {
                _batteries.Add(b);
            }
            _batteries.Sort((a, b) => a.Voltage.CompareTo(b.Voltage));

            foreach (var inter in GetComponentsInChildren<InteractableObject>(true))
            {
                if (inter.DeviceKind == LabDeviceKind.Ammeter) _ammeterInteractable = inter;
                else if (inter.DeviceKind == LabDeviceKind.Voltmeter) _voltmeterInteractable = inter;
                else if (inter.DeviceKind == LabDeviceKind.JumperWire) _jumpers.Add(inter);
                else if (inter.DeviceKind == LabDeviceKind.Lamp)
                {
                    _lampInteractable = inter;
                    _lampInteractable.Configure(LabDeviceKind.Lamp, "Bóng đèn", true);
                    // The lamp starts installed. A detached lamp must return to the tabletop.
                    _lampInteractable.SetHomePose(LooseLampPosition, transform.rotation);
                    if (lampSlotPoint != null && !_installed.ContainsKey(lampSlotPoint))
                    {
                        _installed[lampSlotPoint] = _lampInteractable;
                    }
                }
            }
        }

        private void ApplyConfiguredParameters() => ApplyLessonParameters(Lesson.Params);

        private void ResetBench() => ApplyFaultPreset(new FaultCircuitPreset { HasLamp = true });

        public void ApplyLessonParameters(LessonParams p)
        {
            if (p == null) return;
            for (int i = 0; i < _batteries.Count && i < 3; i++)
            {
                _batteries[i].Configure((float)p.BatteryVolts[i]);
                _board?.UpdateSource(_batteries[i]);
            }

            if (ammeter != null) ammeter.SetMaxScale((float)p.AmmeterMaxAmps);
            if (voltmeter != null) voltmeter.SetMaxScale((float)p.VoltmeterMaxVolts);
            RefreshCircuit();
        }

        public void ApplyFaultPreset(FaultCircuitPreset preset)
        {
            if (preset == null) return;

            _isSwitchClosed = false;
            _installed.Clear();
            _activeBattery = null;
            RheostatOhms = 0m;
            ApplyConfiguredParameters();

            for (int i = 0; i < _batteries.Count; i++)
            {
                _batteries[i].GetComponent<InteractableObject>()?.ReturnHome();
            }
            for (int i = 0; i < _jumpers.Count; i++)
            {
                _jumpers[i].ReturnHome();
            }

            if (_ammeterInteractable != null)
            {
                _ammeterInteractable.SetReversedPolarity(preset.AmmeterReversed);
                _ammeterInteractable.ReturnHome();
            }
            if (_voltmeterInteractable != null)
            {
                _voltmeterInteractable.SetReversedPolarity(preset.VoltmeterReversed);
                _voltmeterInteractable.ReturnHome();
            }
            if (_lampInteractable != null)
            {
                if (preset.HasLamp && lampSlotPoint != null)
                {
                    Install(_lampInteractable, lampSlotPoint);
                }
                else
                {
                    _lampInteractable.ReturnHome();
                }
            }

            if (preset.HasBattery && preset.BatteryIndex >= 0 && preset.BatteryIndex < _batteries.Count)
            {
                var batInter = _batteries[preset.BatteryIndex].GetComponent<InteractableObject>();
                if (batInter != null && batterySlotPoint != null)
                {
                    Install(batInter, batterySlotPoint);
                }
            }

            if (preset.HasAmmeterPos1 && _ammeterInteractable != null && ammeterSlotPoint != null)
            {
                Install(_ammeterInteractable, ammeterSlotPoint);
                if (_jumpers.Count > 0 && secondAmmeterSlotPoint != null)
                {
                    Install(_jumpers[0], secondAmmeterSlotPoint);
                }
            }
            else if (preset.HasAmmeterPos2 && _ammeterInteractable != null && secondAmmeterSlotPoint != null)
            {
                Install(_ammeterInteractable, secondAmmeterSlotPoint);
                if (_jumpers.Count > 0 && ammeterSlotPoint != null)
                {
                    Install(_jumpers[0], ammeterSlotPoint);
                }
            }

            if (preset.HasVoltmeterLamp && _voltmeterInteractable != null && voltmeterSlotPoint != null)
            {
                Install(_voltmeterInteractable, voltmeterSlotPoint);
            }

            _isSwitchClosed = preset.SwitchClosed;
            if (switchLever != null) switchLever.localRotation = _isSwitchClosed ? Quaternion.identity : SwitchOpenRotation;
            RefreshCircuit();
        }

        private void OnDestroy()
        {
            if (Lesson != null)
            {
                Lesson.ProgressReset -= ResetBench;
                Lesson.ParamsChanged -= ApplyConfiguredParameters;
            }
            _board?.Dispose();
            if (_lampRuntimeMaterial != null) Destroy(_lampRuntimeMaterial);
        }

        public void SetRheostat(decimal ohms)
        {
            RheostatOhms = CircuitMath.RoundSetting(ohms, CircuitMath.MaxRheostatOhms);
            RefreshCircuit();
        }

        public void SetSourceVoltage(BatteryItem source, decimal volts)
        {
            if (source == null || !_batteries.Contains(source)) return;
            source.Configure((float)CircuitMath.RoundSetting(volts, LessonParams.MaxBatteryVolts));
            _board?.UpdateSource(source);
            SourceVoltageChanged?.Invoke();
            RefreshCircuit();
        }

        private void Update()
        {
            if (switchLever != null)
            {
                Quaternion target = _isSwitchClosed ? Quaternion.identity : SwitchOpenRotation;
                switchLever.localRotation = Quaternion.RotateTowards(switchLever.localRotation, target, 240f * Time.deltaTime);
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

            if (!DoesSlotAccept(device.DeviceKind, slot))
            {
                feedback = "Ô này chỉ dành cho loại dụng cụ phù hợp.";
                return false;
            }

            // Chặn lắp ngược cực ở các chặng đo bình thường (Chặng 3 cho phép để sửa lỗi)
            if (IsPolarityBlocked(device))
            {
                string devName = device.DeviceKind == LabDeviceKind.Ammeter ? "ampe kế" : "vôn kế";
                feedback = $"Sai chiều: chốt (+) của {devName} phải hướng về phía cực (+) của pin. Bấm [R] để xoay lại.";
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
                if (slot == null || !new Plane(slot.parent.up, slot.position).Raycast(aim, out float distance) ||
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

        internal bool IsPolarityBlocked(InteractableObject device) =>
            (device.DeviceKind == LabDeviceKind.Ammeter || device.DeviceKind == LabDeviceKind.Voltmeter) &&
            device.IsReversedPolarity && (Lesson == null || Lesson.Stage != LessonStage.Stage3FaultFinding);

        internal bool IsOccupied(Transform slot)
        {
            return slot != null && _installed.ContainsKey(slot);
        }

        private bool IsAmmeterInstalled(Transform slot)
        {
            return slot != null && _installed.TryGetValue(slot, out var device) &&
                device.DeviceKind == LabDeviceKind.Ammeter;
        }

        public BoardSnapshot BuildSnapshot()
        {
            int batIdx = -1;
            decimal batVolts = _activeBattery != null ? (decimal)_activeBattery.Voltage : 0m;
            if (_activeBattery != null)
            {
                for (int i = 0; i < _batteries.Count; i++)
                {
                    if (_batteries[i] == _activeBattery)
                    {
                        batIdx = i;
                        break;
                    }
                }
            }

            bool ammeterAt1 = IsAmmeterInstalled(ammeterSlotPoint);
            bool ammeterAt2 = IsAmmeterInstalled(secondAmmeterSlotPoint);
            bool jumperAt1 = IsJumperInstalled(ammeterSlotPoint);
            bool jumperAt2 = IsJumperInstalled(secondAmmeterSlotPoint);
            bool voltAtLamp = IsOccupied(voltmeterSlotPoint);
            bool voltAtSource = IsOccupied(voltmeterSourceSlotPoint);

            return new BoardSnapshot
            {
                HasBattery = _activeBattery != null,
                BatteryIndex = batIdx,
                BatteryVolts = batVolts,
                HasLamp = lampSlotPoint == null || IsOccupied(lampSlotPoint),
                SwitchClosed = _isSwitchClosed,
                RheostatOhms = RheostatOhms,
                AmmeterAtPos1 = ammeterAt1,
                AmmeterAtPos2 = ammeterAt2,
                AmmeterReversed = _ammeterInteractable != null && _ammeterInteractable.IsReversedPolarity,
                HasJumperAtPos1 = jumperAt1,
                HasJumperAtPos2 = jumperAt2,
                VoltmeterAtSource = voltAtSource,
                VoltmeterAtLamp = voltAtLamp,
                VoltmeterReversed = _voltmeterInteractable != null && _voltmeterInteractable.IsReversedPolarity
            };
        }

        private bool IsJumperInstalled(Transform slot)
        {
            return slot != null && _installed.TryGetValue(slot, out var device) &&
                device.DeviceKind == LabDeviceKind.JumperWire;
        }

        public void RefreshCircuit()
        {
            BoardSnapshot snapshot = BuildSnapshot();
            if (Lesson != null)
            {
                LiveCircuitEvaluation eval = Lesson.EvaluateBoard(snapshot);
                Reading = CircuitMath.Solve(
                    snapshot.HasBattery ? snapshot.BatteryVolts : 0m,
                    Lesson.Params.LampResistanceOhms,
                    RheostatOhms,
                    eval.IsMainSeriesClosed,
                    LessonParams.RatedLampVolts);

                ApplyLampBrightness(eval.LampBrightness);
                _board?.UpdateCircuit(_activeBattery, RheostatOhms, eval.LampBrightness);

                if (ammeter != null)
                {
                    decimal shown = eval.IsAmmeterInstalled && eval.IsMainSeriesClosed ? eval.RawCurrentAmps : 0m;
                    ammeter.SetValue(shown, eval.AmmeterReversed, eval.IsAmmeterOverScale);
                }

                if (voltmeter != null)
                {
                    decimal shownV = eval.IsVoltmeterInstalled ? eval.RawVoltmeterVolts : 0m;
                    voltmeter.SetValue(shownV, eval.VoltmeterReversed, eval.IsVoltmeterOverScale);
                }

                EvaluationUpdated?.Invoke(eval);
                return;
            }

            decimal sourceVolts = _activeBattery != null ? (decimal)_activeBattery.Voltage : 0m;
            Reading = CircuitMath.Solve(sourceVolts, RheostatOhms, IsComplete && _isSwitchClosed);
            ApplyLampBrightness(Reading.Brightness);
            _board?.UpdateCircuit(_activeBattery, RheostatOhms, Reading.Brightness);

            if (ammeter != null)
            {
                bool installed = IsAmmeterInstalled(ammeterSlotPoint) || IsAmmeterInstalled(secondAmmeterSlotPoint);
                ammeter.SetValue(installed ? Reading.Current : 0m);
            }

            if (voltmeter != null)
                voltmeter.SetValue(IsOccupied(voltmeterSlotPoint) ? Reading.LampVolts : 0m);
        }

        private void ApplyLampBrightness(float brightness)
        {
            if (lampPointLight != null)
            {
                lampPointLight.intensity = brightness * 0.44f;
                lampPointLight.range = 0.56f;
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
