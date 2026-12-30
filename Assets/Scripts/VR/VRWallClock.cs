using System;
using Bai25.Audio;
using UnityEngine;

namespace Bai25.VR
{
    public sealed class VRWallClock : MonoBehaviour
    {
        private const float HearRadiusMeters = 2.2f;

        [SerializeField] private Transform hourHand;
        [SerializeField] private Transform minuteHand;
        [SerializeField] private Transform secondHand;

        private AudioSource _tickSource;
        private AudioClip _tickClip;
        private AudioClip _tockClip;
        private int _lastSecond = -1;

        public void Configure(Transform hour, Transform minute, Transform second)
        {
            hourHand = hour;
            minuteHand = minute;
            secondHand = second;
        }

        private void Start()
        {
            _tickSource = gameObject.AddComponent<AudioSource>();
            _tickSource.playOnAwake = false;
            _tickSource.spatialBlend = 0.85f;
            _tickSource.rolloffMode = AudioRolloffMode.Linear;
            _tickSource.minDistance = 2.0f;
            _tickSource.maxDistance = 6.0f;
            _tickClip = CreateClockTickClip("Sfx_ClockTick", 2650f);
            _tockClip = CreateClockTickClip("Sfx_ClockTock", 2150f);
            _lastSecond = DateTime.Now.Second;
        }

        private void OnDestroy()
        {
            if (_tickClip != null) Destroy(_tickClip);
            if (_tockClip != null) Destroy(_tockClip);
        }

        private void Update()
        {
            DateTime now = DateTime.Now;
            // Quartz tick with subtle micro-bounce on the second hand
            float secFrac = now.Millisecond / 1000f;
            float tickSmooth = secFrac < 0.08f ? Mathf.SmoothStep(0f, 1f, secFrac / 0.08f) : 1f;
            float displaySec = (now.Second - 1) + tickSmooth;

            float secAngle = displaySec * 6f;
            float minAngle = (now.Minute + now.Second / 60f) * 6f;
            float hourAngle = ((now.Hour % 12) + now.Minute / 60f) * 30f;

            // Clock faces -Z into the classroom, so clockwise from 12 (+Y) toward 3 (+X) is negative Z rotation
            if (hourHand != null) hourHand.localRotation = Quaternion.Euler(0f, 0f, -hourAngle);
            if (minuteHand != null) minuteHand.localRotation = Quaternion.Euler(0f, 0f, -minAngle);
            if (secondHand != null) secondHand.localRotation = Quaternion.Euler(0f, 0f, -secAngle);

            if (now.Second != _lastSecond)
            {
                _lastSecond = now.Second;
                TryPlayCloseTick(now.Second);
            }
        }

        private void TryPlayCloseTick(int second)
        {
            if (LabAudioFeedback.IsMuted || _tickSource == null) return;
            Camera cam = Camera.main;
            if (cam == null) return;

            Vector3 camPos = cam.transform.position;
            Vector3 clockPos = transform.position;
            float horizDist = Vector2.Distance(new Vector2(camPos.x, camPos.z), new Vector2(clockPos.x, clockPos.z));
            if (horizDist > HearRadiusMeters) return;

            float closeness = Mathf.Clamp01(1f - horizDist / HearRadiusMeters);
            float vol = Mathf.Pow(closeness, 1.35f) * 0.34f;
            if (vol < 0.01f) return;

            _tickSource.PlayOneShot(second % 2 == 0 ? _tickClip : _tockClip, vol);
        }

        private static AudioClip CreateClockTickClip(string name, float resonantHz)
        {
            const int sr = 22050;
            int count = Mathf.RoundToInt(sr * 0.022f);
            var data = new float[count];
            for (int i = 0; i < count; i++)
            {
                float t = i / (float)sr;
                float env = Mathf.Exp(-t * 210f);
                float body = Mathf.Sin(2f * Mathf.PI * resonantHz * t) * 0.65f +
                             Mathf.Sin(2f * Mathf.PI * (resonantHz * 0.52f) * t) * 0.35f;
                data[i] = body * env * 0.5f;
            }
            AudioClip clip = AudioClip.Create(name, count, 1, sr, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
