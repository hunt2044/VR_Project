using System.Text;
using TMPro;
using Unity.Profiling;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace Bai25.UI
{
    /// <summary>
    /// Bộ đo FPS, frame time (ms), Draw Call / SetPass (F3 bật/tắt) và chuyển Quality Web High / Web Low (F4).
    /// Không cấp phát GC trong Update().
    /// </summary>
    public sealed class FpsCounterHUD : MonoBehaviour
    {
        [SerializeField] private GameObject panelRoot;
        [SerializeField] private TMP_Text statsText;
        [SerializeField] private float refreshInterval = 0.25f;

        private readonly StringBuilder _sb = new StringBuilder(128);
        private ProfilerRecorder _drawCallsRecorder;
        private ProfilerRecorder _setPassRecorder;

        private int _frameCount;
        private float _accumulatedTime;
        private bool _isVisible;

        public void Configure(GameObject root, TMP_Text text)
        {
            panelRoot = root;
            statsText = text;
        }

        private void OnEnable()
        {
            if (panelRoot != null) panelRoot.SetActive(_isVisible);
            _drawCallsRecorder = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Draw Calls Count");
            _setPassRecorder = ProfilerRecorder.StartNew(ProfilerCategory.Render, "SetPass Calls Count");
        }

        private void OnDisable()
        {
            _drawCallsRecorder.Dispose();
            _setPassRecorder.Dispose();
        }

        private void Update()
        {
            HandleHotkeys();

            if (!_isVisible || statsText == null)
            {
                return;
            }

            _frameCount++;
            _accumulatedTime += Time.unscaledDeltaTime;

            if (_accumulatedTime >= refreshInterval)
            {
                float fps = _frameCount / _accumulatedTime;
                float ms = (_accumulatedTime / _frameCount) * 1000f;

                _sb.Clear();
                _sb.Append("FPS: ").Append(Mathf.RoundToInt(fps))
                   .Append(" (").Append(ms.ToString("F1")).Append(" ms)\n");

                int qIdx = QualitySettings.GetQualityLevel();
                string[] qNames = QualitySettings.names;
                string qName = (qNames != null && qIdx >= 0 && qIdx < qNames.Length) ? qNames[qIdx] : "Default";
                _sb.Append("Quality [F4]: ").Append(qName);

                if (_drawCallsRecorder.Valid)
                {
                    _sb.Append("\nDraw: ").Append(_drawCallsRecorder.LastValue);
                }
                if (_setPassRecorder.Valid)
                {
                    _sb.Append(" | SetPass: ").Append(_setPassRecorder.LastValue);
                }

                statsText.text = _sb.ToString();
                _frameCount = 0;
                _accumulatedTime = 0f;
            }
        }

        private void HandleHotkeys()
        {
            bool toggleFps = false;
            bool toggleQuality = false;

#if ENABLE_INPUT_SYSTEM
            if (Keyboard.current != null)
            {
                toggleFps = Keyboard.current.f3Key.wasPressedThisFrame;
                toggleQuality = Keyboard.current.f4Key.wasPressedThisFrame;
            }
#else
            toggleFps = Input.GetKeyDown(KeyCode.F3);
            toggleQuality = Input.GetKeyDown(KeyCode.F4);
#endif

            if (toggleFps)
            {
                _isVisible = !_isVisible;
                if (panelRoot != null)
                {
                    panelRoot.SetActive(_isVisible);
                }
            }

            if (toggleQuality)
            {
                CycleQualityLevel();
            }
        }

        private static void CycleQualityLevel()
        {
            int count = QualitySettings.names.Length;
            if (count <= 1)
            {
                return;
            }

            int next = (QualitySettings.GetQualityLevel() + 1) % count;
            QualitySettings.SetQualityLevel(next, true);
        }
    }
}
