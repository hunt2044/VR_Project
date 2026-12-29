using Bai25.Lab;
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
        private LabBenchController _bench;
        private VRWristNotebook _ui;

        private readonly List<MiniEventKind> _queue = new List<MiniEventKind>();
        private MiniEventKind? _activeEvent;
        private float _nextEventTime;
        private bool _allDone;

        public void Initialize(QuestVRRig rig, LabBenchController bench, VRWristNotebook ui)
        {
            _rig = rig;
            _bench = bench;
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
                "interact" => quest ? "Trigger" : "chuột trái",
                "grab" => quest ? "Giữ Grip" : "Giữ G hoặc chuột giữa",
                "move" => quest ? "Cần gạt trái" : "W A S D",
                "turn" => quest ? "Xoay đầu / Cần gạt phải" : "Giữ chuột phải + kéo",
                "menu" => quest ? "Nút Menu tay trái" : "Phím Tab",
                _ => quest ? "Trigger" : "chuột trái"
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
            // Offer optional exploration hints only after the student has closed the results.
            if (_allDone || _bench == null || _ui == null || _ui.HasDialog) return;
            if (_bench.Lesson.Stage != LessonStage.Results) return;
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
                _ui?.ShowToast("Em đã khám phá đủ các thao tác trong phòng học!", 4.5f);
            }
        }
    }
}
