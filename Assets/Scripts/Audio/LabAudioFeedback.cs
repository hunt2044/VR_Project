using Bai25.Interaction;
using Bai25.Lab;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace Bai25.Audio
{
    public sealed class LabAudioFeedback : MonoBehaviour
    {
        private AudioSource _source;
        private LabBenchController _bench;
        private LabInteractor _interactor;
        private Lesson25Simulation _sim;

        private AudioClip _clickClip;
        private AudioClip _snapClip;
        private AudioClip _errorClip;
        private AudioClip _stageClip;

        public static bool IsMuted { get; private set; }

        public void Initialize(LabBenchController bench, LabInteractor interactor)
        {
            _bench = bench;
            _interactor = interactor;
            _sim = bench != null ? bench.Lesson : null;

            _source = gameObject.AddComponent<AudioSource>();
            _source.playOnAwake = false;
            _source.spatialBlend = 0f;
            _source.volume = 0.45f;

            _clickClip = CreateTone("Sfx_Click", 0.055f, 520f, 880f, 0.45f);
            _snapClip = CreateChord("Sfx_Snap", 0.16f, new[] { 523.25f, 659.25f }, 0.35f);
            _errorClip = CreateTone("Sfx_Error", 0.18f, 210f, 140f, 0.45f);
            _stageClip = CreateChord("Sfx_Stage", 0.28f, new[] { 523.25f, 659.25f, 783.99f }, 0.32f);

            if (_interactor != null)
            {
                _interactor.DevicePunched += OnDevicePunched;
                _interactor.ErrorFeedbackTriggered += OnErrorFeedback;
                _interactor.HeldDeviceChanged += OnHeldDeviceChanged;
            }
            if (_sim != null)
            {
                _sim.CellRecorded += OnCellRecorded;
                _sim.StageChanged += OnStageChanged;
            }
        }

        private void OnDestroy()
        {
            if (_interactor != null)
            {
                _interactor.DevicePunched -= OnDevicePunched;
                _interactor.ErrorFeedbackTriggered -= OnErrorFeedback;
                _interactor.HeldDeviceChanged -= OnHeldDeviceChanged;
            }
            if (_sim != null)
            {
                _sim.CellRecorded -= OnCellRecorded;
                _sim.StageChanged -= OnStageChanged;
            }

            if (_clickClip != null) Destroy(_clickClip);
            if (_snapClip != null) Destroy(_snapClip);
            if (_errorClip != null) Destroy(_errorClip);
            if (_stageClip != null) Destroy(_stageClip);
        }

        private void Update()
        {
#if ENABLE_INPUT_SYSTEM
            bool mPressed = Keyboard.current != null && Keyboard.current.mKey.wasPressedThisFrame;
#else
            bool mPressed = Input.GetKeyDown(KeyCode.M);
#endif
            if (mPressed) IsMuted = !IsMuted;
        }

        private void OnDevicePunched(InteractableObject _) => Play(_clickClip, 0.9f);
        private void OnErrorFeedback(InteractableObject _) => Play(_errorClip, 0.85f);
        private void OnHeldDeviceChanged(InteractableObject held) => Play(_clickClip, held != null ? 0.55f : 0.40f);
        private void OnCellRecorded(ReportCellId _, decimal __, SolutionEntry ___) => Play(_snapClip, 0.85f);
        private void OnStageChanged() => Play(_stageClip, 0.75f);

        private void Play(AudioClip clip, float volumeScale)
        {
            if (IsMuted || _source == null || clip == null) return;
            _source.PlayOneShot(clip, volumeScale);
        }

        private static AudioClip CreateTone(string name, float duration, float startHz, float endHz, float gain)
        {
            const int sampleRate = 22050;
            int count = Mathf.Max(1, Mathf.RoundToInt(sampleRate * duration));
            var samples = new float[count];
            float phase = 0f;

            for (int i = 0; i < count; i++)
            {
                float t = (float)i / count;
                float freq = Mathf.Lerp(startHz, endHz, t);
                phase += 2f * Mathf.PI * freq / sampleRate;
                float env = Mathf.Sin(Mathf.Min(1f, t * 8f) * Mathf.PI * 0.5f) * (1f - t);
                samples[i] = Mathf.Sin(phase) * env * gain;
            }

            AudioClip clip = AudioClip.Create(name, count, 1, sampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        private static AudioClip CreateChord(string name, float duration, float[] freqs, float gain)
        {
            const int sampleRate = 22050;
            int count = Mathf.Max(1, Mathf.RoundToInt(sampleRate * duration));
            var samples = new float[count];
            float inv = 1f / freqs.Length;

            for (int i = 0; i < count; i++)
            {
                float t = (float)i / count;
                float time = (float)i / sampleRate;
                float env = Mathf.Min(1f, t * 14f) * Mathf.Pow(1f - t, 1.5f);
                float sum = 0f;
                for (int f = 0; f < freqs.Length; f++)
                {
                    sum += Mathf.Sin(2f * Mathf.PI * freqs[f] * time);
                }
                samples[i] = sum * inv * env * gain;
            }

            AudioClip clip = AudioClip.Create(name, count, 1, sampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }
    }
}
