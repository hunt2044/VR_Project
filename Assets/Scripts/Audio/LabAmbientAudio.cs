using System;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace Bai25.Audio
{
    public sealed class LabAmbientAudio : MonoBehaviour
    {
        private const string BgmPrefKey = "Bai25_BgmEnabled";
        private const float WalkStrideMeters = 0.86f;
        private const float BgmBaseVolume = 0.075f;

        public static bool IsBgmEnabled { get; private set; } = true;
        public static event Action BgmChanged;

        private CharacterController _cc;
        private AudioSource _footstepSource;
        private AudioSource _bgmSource;
        private AudioClip _stepClipA;
        private AudioClip _stepClipB;
        private AudioClip _bgmClip;

        private Vector3 _lastPos;
        private float _stepAccum;
        private bool _leftFoot;
        private bool _hasLastPos;

        public void Initialize(CharacterController playerController)
        {
            _cc = playerController;
            IsBgmEnabled = PlayerPrefs.GetInt(BgmPrefKey, 1) == 1;

            _footstepSource = gameObject.AddComponent<AudioSource>();
            _footstepSource.playOnAwake = false;
            _footstepSource.spatialBlend = 0f;
            _stepClipA = CreateSoftFootstepClip("Sfx_StepA", 118f, 11);
            _stepClipB = CreateSoftFootstepClip("Sfx_StepB", 104f, 29);

            _bgmSource = gameObject.AddComponent<AudioSource>();
            _bgmSource.playOnAwake = false;
            _bgmSource.spatialBlend = 0f;
            _bgmSource.loop = true;
            _bgmClip = CreateCalmAmbientBgmClip();
            _bgmSource.clip = _bgmClip;
            _bgmSource.volume = ShouldPlayBgm() ? BgmBaseVolume : 0f;
            _bgmSource.Play();

            if (_cc != null)
            {
                _lastPos = _cc.transform.position;
                _hasLastPos = true;
            }
        }

        public static void ToggleBgm()
        {
            IsBgmEnabled = !IsBgmEnabled;
            PlayerPrefs.SetInt(BgmPrefKey, IsBgmEnabled ? 1 : 0);
            BgmChanged?.Invoke();
        }

        private void OnDestroy()
        {
            if (_stepClipA != null) Destroy(_stepClipA);
            if (_stepClipB != null) Destroy(_stepClipB);
            if (_bgmClip != null) Destroy(_bgmClip);
        }

        private void Update()
        {
            if (WasBgmTogglePressed()) ToggleBgm();

            if (_bgmSource != null)
            {
                float targetVol = ShouldPlayBgm() ? BgmBaseVolume : 0f;
                _bgmSource.volume = Mathf.MoveTowards(_bgmSource.volume, targetVol, Time.unscaledDeltaTime * 0.18f);
            }

            UpdateFootsteps();
        }

        private void UpdateFootsteps()
        {
            if (_cc == null)
            {
                _cc = FindAnyObjectByType<CharacterController>();
                if (_cc == null) return;
                _lastPos = _cc.transform.position;
                _hasLastPos = true;
                return;
            }

            Vector3 pos = _cc.transform.position;
            if (!_hasLastPos)
            {
                _lastPos = pos;
                _hasLastPos = true;
                return;
            }

            Vector3 delta = pos - _lastPos;
            _lastPos = pos;
            delta.y = 0f;
            float dist = delta.magnitude;

            // Ignore teleports / huge frame spikes and mid-air movement
            if (dist < 0.0008f || dist > 0.6f || !_cc.isGrounded)
            {
                if (dist < 0.0008f) _stepAccum = Mathf.Min(_stepAccum, WalkStrideMeters * 0.5f);
                return;
            }

            _stepAccum += dist;
            if (_stepAccum < WalkStrideMeters) return;

            _stepAccum -= WalkStrideMeters;
            if (LabAudioFeedback.IsMuted || _footstepSource == null) return;

            float speed = Time.deltaTime > 0.0001f ? dist / Time.deltaTime : 2f;
            float vol = Mathf.Clamp(Mathf.Lerp(0.075f, 0.125f, Mathf.InverseLerp(1.6f, 4.5f, speed)), 0.065f, 0.13f);
            _leftFoot = !_leftFoot;
            _footstepSource.pitch = UnityEngine.Random.Range(0.94f, 1.06f);
            _footstepSource.PlayOneShot(_leftFoot ? _stepClipA : _stepClipB, vol);
        }

        private static bool ShouldPlayBgm() => IsBgmEnabled && !LabAudioFeedback.IsMuted;

        private static bool WasBgmTogglePressed()
        {
#if ENABLE_INPUT_SYSTEM
            return Keyboard.current != null && Keyboard.current.bKey.wasPressedThisFrame;
#else
            return Input.GetKeyDown(KeyCode.B);
#endif
        }

        private static AudioClip CreateSoftFootstepClip(string name, float baseHz, int seed)
        {
            const int sr = 22050;
            int count = Mathf.RoundToInt(sr * 0.075f);
            var samples = new float[count];
            var rng = new System.Random(seed);
            float lp = 0f;

            for (int i = 0; i < count; i++)
            {
                float t = i / (float)sr;
                float env = Mathf.Sin(Mathf.Min(1f, t / 0.008f) * Mathf.PI * 0.5f) * Mathf.Exp(-t * 48f);
                float heel = Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(baseHz, baseHz * 0.52f, t / 0.075f) * t);
                float noise = (float)(rng.NextDouble() * 2.0 - 1.0);
                lp = lp * 0.86f + noise * 0.14f;
                samples[i] = (heel * 0.58f + lp * 0.42f) * env * 0.55f;
            }

            AudioClip clip = AudioClip.Create(name, count, 1, sr, false);
            clip.SetData(samples, 0);
            return clip;
        }

        private static AudioClip CreateCalmAmbientBgmClip()
        {
            // 16-second seamless calm classroom piano/pad loop: Cmaj7 -> Am7 -> Fmaj7 -> G6
            const int sr = 22050;
            const float chordSec = 4.0f;
            float[][] chords =
            {
                new[] { 130.81f, 261.63f, 329.63f, 392.00f, 493.88f }, // Cmaj7
                new[] { 110.00f, 220.00f, 261.63f, 329.63f, 392.00f }, // Am7
                new[] { 174.61f, 261.63f, 329.63f, 349.23f, 440.00f }, // Fmaj7
                new[] { 196.00f, 246.94f, 293.66f, 329.63f, 392.00f }  // G6
            };

            int chordSamples = Mathf.RoundToInt(sr * chordSec);
            int total = chordSamples * chords.Length;
            var data = new float[total];

            for (int c = 0; c < chords.Length; c++)
            {
                float[] notes = chords[c];
                for (int i = 0; i < chordSamples; i++)
                {
                    float localT = i / (float)sr;
                    float padEnv = Mathf.Sin(Mathf.Clamp01(localT / 0.65f) * Mathf.PI * 0.5f) *
                                   Mathf.Sin(Mathf.Clamp01((chordSec - localT) / 0.65f) * Mathf.PI * 0.5f);
                    float pad = 0f;
                    for (int n = 0; n < notes.Length; n++)
                    {
                        float f = notes[n];
                        pad += Mathf.Sin(2f * Mathf.PI * f * localT) * (n == 0 ? 0.34f : 0.16f);
                        pad += Mathf.Sin(4f * Mathf.PI * f * localT) * 0.035f;
                    }

                    // Gentle soft Rhodes-like arpeggio note every 1.0 s
                    int beat = Mathf.Clamp((int)localT, 0, 3);
                    float bt = localT - beat;
                    float arpFreq = notes[1 + (beat % (notes.Length - 1))];
                    float arpEnv = Mathf.Min(1f, bt * 35f) * Mathf.Exp(-bt * 2.4f);
                    float arp = (Mathf.Sin(2f * Mathf.PI * arpFreq * bt) * 0.75f +
                                 Mathf.Sin(4f * Mathf.PI * arpFreq * bt) * 0.20f) * arpEnv * 0.18f;

                    data[c * chordSamples + i] = (pad * padEnv * 0.42f + arp) * 0.65f;
                }
            }

            AudioClip clip = AudioClip.Create("Bgm_CalmClassroom", total, 1, sr, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
