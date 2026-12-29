using System.Collections.Generic;
using UnityEngine;

namespace Bai25.VR
{
    public sealed class VRDiegeticOnboarding : MonoBehaviour
    {
        private enum MiniEventKind
        {
            CheckLights,
            TurnOnFan,
            ReadTextbook,
            ArrangeChairOrObject
        }

        private QuestVRRig _rig;
        private VRClassroomProps _props;
        private VRWristNotebook _ui;

        private readonly List<MiniEventKind> _queue = new List<MiniEventKind>();
        private MiniEventKind? _activeEvent;
        private float _nextEventTime;
        private bool _allDone;

        public void Initialize(QuestVRRig rig, VRClassroomProps props, VRWristNotebook ui)
        {
            _rig = rig;
            _props = props;
            _ui = ui;

            _queue.Clear();
            _queue.Add(MiniEventKind.CheckLights);
            _queue.Add(MiniEventKind.TurnOnFan);
            _queue.Add(MiniEventKind.ReadTextbook);
            _queue.Add(MiniEventKind.ArrangeChairOrObject);

            // Shuffle order so each playthrough produces natural randomized mini-situations
            for (int i = _queue.Count - 1; i > 0; i--)
            {
                int j = Random.Range(0, i + 1);
                (_queue[i], _queue[j]) = (_queue[j], _queue[i]);
            }

            _nextEventTime = Time.unscaledTime + 5.0f;
        }

        public string GetDeviceHint(string action)
        {
            bool quest = _rig != null && _rig.IsRealHeadsetActive;
            return action switch
            {
                "interact" => quest ? "Cò Trigger tay phải" : "Click chuột trái",
                "grab" => quest ? "Giữ nút Grip tay phải" : "Giữ phím G (hoặc chuột giữa)",
                "move" => quest ? "Cần gạt trái" : "W A S D",
                "turn" => quest ? "Xoay đầu / Cần gạt phải" : "Giữ chuột phải + kéo",
                "menu" => quest ? "Nút Menu tay trái" : "Phím Tab / M",
                _ => quest ? "Trigger" : "Click trái"
            };
        }

        public void NotifyPropUsed(ClassroomPropKind kind)
        {
            if (!_activeEvent.HasValue) return;
            bool matched = (_activeEvent.Value == MiniEventKind.CheckLights && kind == ClassroomPropKind.CeilingLightSwitch) ||
                           (_activeEvent.Value == MiniEventKind.TurnOnFan && kind == ClassroomPropKind.CeilingFanControl) ||
                           (_activeEvent.Value == MiniEventKind.ReadTextbook && kind == ClassroomPropKind.TextbookKHTN8);
            if (matched) CompleteActiveEvent();
        }

        public void NotifyPhysicsGrabUsed()
        {
            if (_activeEvent.HasValue && _activeEvent.Value == MiniEventKind.ArrangeChairOrObject)
            {
                CompleteActiveEvent();
            }
        }

        private void Update()
        {
            if (_allDone || _props == null || _ui == null) return;
            if (_props.Phase != ClassroomPhase.FreeExplore) return;
            if (_activeEvent.HasValue || Time.unscaledTime < _nextEventTime) return;

            if (_queue.Count == 0)
            {
                _allDone = true;
                return;
            }

            _activeEvent = _queue[0];
            _queue.RemoveAt(0);
            TriggerSituationPrompt(_activeEvent.Value);
        }

        private void TriggerSituationPrompt(MiniEventKind kind)
        {
            string interact = GetDeviceHint("interact");
            string grab = GetDeviceHint("grab");
            string move = GetDeviceHint("move");

            string prompt = kind switch
            {
                MiniEventKind.CheckLights =>
                    $"Tình huống: Đèn phòng đang cần kiểm tra! Dùng [{move}] tới công tắc tường trái rồi bấm [{interact}] để bật/tắt đèn.",
                MiniEventKind.TurnOnFan =>
                    $"Tình huống: Phòng hơi ấm — thử tới hộp số quạt trần (tường trái) và bấm [{interact}] để bật quạt nhé!",
                MiniEventKind.ReadTextbook =>
                    $"Gợi ý: Quyển SGK KHTN 8 nằm trên bàn giáo viên — bấm [{interact}] vào sách để cầm lên mở trang đọc thử!",
                MiniEventKind.ArrangeChairOrObject =>
                    $"Thử nghiệm vật lí: Tiến tới một chiếc ghế hoặc đồ vật bất kì, [{grab}] để nhấc/kéo (cảm nhận trọng lượng) và thả rơi xuống sàn!",
                _ => string.Empty
            };

            if (!string.IsNullOrEmpty(prompt))
            {
                _ui.ShowToast(prompt, duration: 6.0f);
            }
        }

        private void CompleteActiveEvent()
        {
            _activeEvent = null;
            _nextEventTime = Time.unscaledTime + 11.0f;
            if (_queue.Count == 0)
            {
                _allDone = true;
                _ui?.ShowToast("Tuyệt vời! Bạn đã làm quen hết các thao tác — khi sẵn sàng hãy mở tấm phủ bàn thí nghiệm để vào tiết!", 4.5f);
            }
        }
    }
}
