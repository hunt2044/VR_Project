using System.Globalization;
using Bai25.Interaction;
using Bai25.Lab;
using Bai25.Player;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif
using static Bai25.UI.InspectorLayout;

namespace Bai25.UI
{
    public sealed class DeviceInspector : MonoBehaviour
    {
        private static readonly CultureInfo Vi = CultureInfo.GetCultureInfo("vi-VN");
        private LabBenchController _bench;
        private CrosshairHUD _hud;
        private FirstPersonController _player;
        private DevicePreview _preview;
        private InteractableObject _target;
        private BatteryItem _source;
        private GameObject _overlay;
        private TMP_Text _title, _description, _state, _formula, _current, _volts, _brightness;
        private TMP_Text _setting, _unit, _hint, _actionText;
        private Button _action;
        private RectTransform _editor;
        private Slider _slider;
        private TMP_InputField _field;
        private readonly Button[] _presets = new Button[3];
        private static readonly decimal[] Volts = { 1.5m, 3m, 6m };
        private static readonly decimal[] Ohms = { 0m, 12m, 48m };
        private int _closedFrame = -1;
        private bool _worldSpace;

        internal Transform ActiveDialog => _target != null ? _overlay.transform : null;

        public bool BlocksInput => _target != null || _closedFrame == Time.frameCount;
        private decimal Maximum => _source != null ? LessonParams.MaxBatteryVolts : CircuitMath.MaxRheostatOhms;
        private decimal Value => _source != null ? (decimal)_source.Voltage : _bench.RheostatOhms;

        public void Initialize(Camera world, LabBenchController bench, CrosshairHUD hud, FirstPersonController player, bool worldSpace = false)
        {
            _bench = bench;
            _hud = hud;
            _player = player;
            _worldSpace = worldSpace;
            _overlay = new GameObject("Device inspector", typeof(RectTransform));
            _overlay.SetActive(false);
            RawImage backdrop = null;
            if (worldSpace)
            {
                _overlay.transform.SetParent(hud.transform, false);
                ChalkboardStyle.SetRect((RectTransform)_overlay.transform, Vector2.zero, Vector2.one);
            }
            else
            {
                var canvas = _overlay.AddComponent<Canvas>();
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                canvas.sortingOrder = 20;
                var scaler = _overlay.AddComponent<CanvasScaler>();
                scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.referenceResolution = new Vector2(1160, 740);
                scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
                _overlay.AddComponent<GraphicRaycaster>();
                backdrop = Fill<RawImage>(_overlay.transform, "Room", Color.white);
            }
            Fill<Image>(_overlay.transform, "Shade", new Color(0.01f, 0.04f, 0.09f, 0.67f));
            var panel = Box(_overlay.transform, "Panel", 0, 0, 980, 616);
            panel.gameObject.AddComponent<Image>().color = Ink;
            _title = Label(panel, "", -92, 255, 712, 58, 36, Color.white, true);
            Action(panel, worldSpace ? "Đóng" : "Đóng  (Esc)", 373, 255, 154, Close);
            var model = Box(panel, "Model", -232, 57, 432, 288).gameObject.AddComponent<RawImage>();
            _preview = new DevicePreview(world, backdrop, model);
            _description = Label(panel, "", -232, -163, 432, 128, 21, Color.white);
            _state = Label(panel, "", -10, -258, 878, 52, 20, Gold, true);
            _action = Action(panel, "Lắp nguồn", -232, -250, 432, UseDevice, true);
            _actionText = _action.GetComponentInChildren<TMP_Text>(true);

            _formula = Label(panel, "", 235, 164, 428, 88, 23, Mint, true);
            _current = Row("Dòng điện", 87);
            _volts = Row("Điện áp đèn", 36);
            _brightness = Row("Độ sáng đèn", -15);
            _editor = Box(panel, "Adjustment", 235, -150, 428, 180);
            _setting = Label(_editor, "", -95, 61, 236, 48, 22, Color.white, true);
            _field = Number(_editor);
            _unit = Label(_editor, "", 194, 61, 36, 48, 24, Mint, true);
            if (worldSpace)
            {
                _field.readOnly = true;
                Action(_editor, "− 1", -162, 0, 96, () => Set(Value - 1m));
                Action(_editor, "− 0,1", -54, 0, 96, () => Set(Value - .1m));
                Action(_editor, "+ 0,1", 54, 0, 96, () => Set(Value + .1m));
                Action(_editor, "+ 1", 162, 0, 96, () => Set(Value + 1m));
            }
            else
            {
                _field.onEndEdit.AddListener(Edit);
                _slider = Range(_editor);
                _slider.onValueChanged.AddListener(ticks => Set((decimal)ticks / 10m));
                Action(_editor, "−", -189, 0, 48, () => Set(Value - 0.1m));
                Action(_editor, "+", 189, 0, 48, () => Set(Value + 0.1m));
            }
            for (int i = 0; i < _presets.Length; ++i)
            {
                int index = i;
                _presets[i] = Action(_editor, "Mức", (i - 1) * 147, -61, 133,
                    () => Set((_source != null ? Volts : Ohms)[index]));
            }
            _hint = Label(panel, "", 235, -145, 426, 162, 22, Muted);

            TMP_Text Row(string name, float y)
            {
                Label(panel, name, 138, y, 235, 50, 22, Muted);
                return Label(panel, "", 345, y, 205, 50, 26, Color.white, true, TextAlignmentOptions.Right);
            }
        }

        public void Open(InteractableObject target)
        {
            if (_target != null) return;
            _target = target;
            _source = target.GetComponent<BatteryItem>();
            if (_player.TryGetComponent(out Bai25.VR.VRClassroomProps room)) room.PauseInteractions();
            _player.Inspecting = true;
            _hud.SetInspecting(true);
            if (!_worldSpace)
            {
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
            }
            _overlay.SetActive(true);
            _preview.Show(target);

            var kind = target.DeviceKind;
            _title.text = DeviceName(kind);
            _description.text = Explanation(kind);
            bool adjustable = _source != null || kind == LabDeviceKind.Rheostat;
            _editor.gameObject.SetActive(adjustable);
            _hint.enabled = !adjustable;
            if (adjustable)
            {
                if (_slider != null)
                {
                    _slider.SetValueWithoutNotify(0);
                    _slider.maxValue = (float)Maximum * 10;
                }
                _unit.text = _source != null ? "V" : "Ω";
                _setting.text = _source != null ? "Điện áp nguồn" : "Điện trở";
                for (int i = 0; i < _presets.Length; ++i)
                {
                    decimal preset = (_source != null ? Volts : Ohms)[i];
                    _presets[i].GetComponentInChildren<TMP_Text>().text = preset.ToString("0.#", Vi) + " " + _unit.text;
                }
            }
            Refresh();
        }

        private void Set(decimal value)
        {
            if (_source != null) _bench.SetSourceVoltage(_source, value);
            else _bench.SetRheostat(value);
            Refresh();
        }

        private void Edit(string text)
        {
            if (_target == null || !_editor.gameObject.activeSelf) return;
            if (decimal.TryParse(text.Trim().Replace(',', '.'), NumberStyles.AllowDecimalPoint,
                CultureInfo.InvariantCulture, out decimal value) && value >= 0 && value <= Maximum)
                Set(value);
            else
            {
                _field.SetTextWithoutNotify(Value.ToString("0.0", Vi));
                _state.text = $"Nhập từ 0 đến {Maximum} {_unit.text}. Đã giữ giá trị cũ.";
            }
        }

        private void UseDevice()
        {
            if (_source == null) _bench.ToggleSwitch();
            else if (!_bench.TrySelectBattery(_target, out string feedback))
            {
                _state.text = feedback;
                return;
            }
            else
            {
                // Installing the source changes both its position and orientation.
                _preview.Frame(_target);
            }
            Refresh();
        }

        private void Refresh()
        {
            var kind = _target.DeviceKind;
            bool loose = _source != null && _bench.ActiveBattery != _source;
            bool action = kind == LabDeviceKind.Switch || (loose && !_bench.IsSwitchClosed);
            _action.gameObject.SetActive(action);
            _actionText.text = loose ? "Lắp nguồn này" : _bench.IsSwitchClosed ? "Mở công tắc K" : "Đóng công tắc K";
            _state.rectTransform.anchoredPosition = new Vector2(action ? 235 : 0, -264);
            _state.rectTransform.sizeDelta = new Vector2(action ? 428 : 896, 64);

            var reading = _bench.Reading;
            _current.text = CircuitMath.RoundCurrent(reading.Current).ToString("0.00", Vi) + " A";
            _volts.text = CircuitMath.RoundVoltage(reading.LampVolts).ToString("0.0", Vi) + " V";
            _brightness.text = (reading.Brightness * 100).ToString("0.#", Vi) + " %";
            string source = _bench.ActiveBattery == null ? "—" : _bench.ActiveBattery.Voltage.ToString("0.0", Vi) + " V";
            string resistance = _bench.RheostatOhms.ToString("0.0", Vi) + " Ω";
            var settings = _bench.Lesson.Params;
            var board = _bench.BuildSnapshot();
            string lamp = LessonFormat.Ohms(settings.LampResistanceOhms);
            _formula.text = $"I = U / ({lamp} Ω + R)\nNguồn {source}    ·    R = {resistance}";
            _state.text = loose ? (_bench.IsSwitchClosed ? "Mở K để thay nguồn. Số đo thuộc mạch đang lắp." : "Nguồn này chưa lắp vào mạch.")
                : _bench.ActiveBattery == null ? "Chưa lắp nguồn. Chọn một pin để lắp vào mạch."
                : !board.HasLamp ? "Chưa lắp bóng đèn. Mở K trước khi lắp."
                : !_bench.IsComplete ? "Cần lắp đủ hai ô A. Mở K trước khi lắp."
                : !_bench.IsSwitchClosed ? "K đang mở. Đóng K để có dòng điện."
                : "K đã đóng   ·   Mạch kín";

            if (_editor.gameObject.activeSelf)
            {
                if (_slider != null) _slider.SetValueWithoutNotify((float)Value * 10);
                _field.SetTextWithoutNotify(Value.ToString("0.0", Vi));
            }
            else
            {
                _hint.text = kind switch
                {
                    LabDeviceKind.Ammeter => _bench.IsInstalled(_target) ? "Hai vị trí A trong cùng mạch nối tiếp có cường độ dòng điện bằng nhau." : "Ampe kế chưa lắp. Đặt vào một ô A và gắn dây nối ở ô còn lại.",
                    LabDeviceKind.Voltmeter when board.VoltmeterAtSource => "Vôn kế đang đo hai cực nguồn, kể cả khi K mở.",
                    LabDeviceKind.Voltmeter when board.VoltmeterAtLamp => "Vôn kế đang đo hai đầu đèn. Khi tăng biến trở, điện áp trên đèn giảm.",
                    LabDeviceKind.Voltmeter => "Đặt vôn kế vào ô V • NGUỒN hoặc V • ĐÈN để đo hiệu điện thế.",
                    LabDeviceKind.Lamp => $"U đèn = I × {lamp} Ω\nĐèn sáng tối đa ở {LessonFormat.Amps(settings.RatedLampCurrent)} A.",
                    LabDeviceKind.Switch => "Mở K trước khi thay nguồn hoặc di chuyển dụng cụ.",
                    _ => "Để đo điện áp đèn mà không dùng ampe kế, hãy lắp một dây nối vào mỗi ô A."
                };
            }
        }

        public static string DeviceName(LabDeviceKind kind) => kind switch
        {
            LabDeviceKind.Blackboard => "Bảng đen",
            LabDeviceKind.Battery => "Nguồn điện",
            LabDeviceKind.Rheostat => "Biến trở",
            LabDeviceKind.Switch => "Công tắc K",
            LabDeviceKind.Lamp => "Bóng đèn",
            LabDeviceKind.Ammeter => "Ampe kế",
            LabDeviceKind.Voltmeter => "Vôn kế",
            _ => "Dây nối"
        };

        private string Explanation(LabDeviceKind kind) => kind switch
        {
            LabDeviceKind.Battery when _worldSpace => $"Chọn mức điện áp hoặc dùng các nút − và + để chỉnh từ 0 đến {LessonFormat.Volts(Maximum)} V. Khi điện trở không đổi, tăng gấp đôi điện áp sẽ tăng gấp đôi dòng điện.",
            LabDeviceKind.Battery => $"Chỉnh nguồn từ 0 đến {LessonFormat.Volts(Maximum)} V bằng thanh trượt hoặc ô nhập số. Khi điện trở không đổi, tăng gấp đôi điện áp sẽ tăng gấp đôi dòng điện.",
            LabDeviceKind.Rheostat => "Biến trở mắc nối tiếp với đèn. Tăng điện trở từ 0 đến 48 Ω sẽ làm dòng điện giảm và đèn tối dần khi mạch kín.",
            LabDeviceKind.Switch => "Công tắc nối hoặc ngắt đường đi của dòng điện. Đóng K để dòng điện chạy qua khi mạch đã lắp đủ.",
            LabDeviceKind.Lamp => $"Đèn biến đổi điện năng thành ánh sáng và nhiệt. Điện trở của đèn là {LessonFormat.Ohms(_bench.Lesson.Params.LampResistanceOhms)} Ω.",
            LabDeviceKind.Ammeter => "Ampe kế đo cường độ dòng điện, đơn vị là ampe (A). Mắc nối tiếp để dòng điện chạy qua đồng hồ.",
            LabDeviceKind.Voltmeter => "Vôn kế đo hiệu điện thế, đơn vị là vôn (V). Mắc song song với nguồn hoặc đèn để đo hiệu điện thế.",
            _ => "Dây nối cho dòng điện đi qua giữa hai đầu của một ô A. Ta coi điện trở của dây bằng 0 Ω."
        };

        private void Update()
        {
            if (_target == null) return;
#if ENABLE_INPUT_SYSTEM
            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame) Close();
#else
            if (Input.GetKeyDown(KeyCode.Escape)) Close();
#endif
        }

        private void Close()
        {
            if (_target == null) return;
            EventSystem.current?.SetSelectedGameObject(null);
            _target = null;
            _closedFrame = Time.frameCount;
            _preview.Hide();
            _overlay.SetActive(false);
            _hud.SetInspecting(false);
            _player.Inspecting = false;
            if (!_worldSpace) _player.CaptureCursor();
        }

        private void OnDisable()
        {
            if (_target != null && _hud != null && _player != null) Close();
        }

        private void OnDestroy()
        {
            _preview?.Dispose();
            if (_overlay != null) Destroy(_overlay);
        }
    }
}
