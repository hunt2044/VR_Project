using System.Collections;
using Bai25.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Bai25.VR
{
    public sealed class QuestWorldHudAdapter : MonoBehaviour
    {
        [SerializeField] private Canvas hudCanvas;
        [SerializeField] private float boardScale = 0.00112f;

        private GameObject _keypadRoot;
        private TMP_InputField _readingInput;
        private VRClassroomProps _classroomProps;

        public Canvas HudCanvas => hudCanvas;

        private IEnumerator Start()
        {
            yield return null;

            if (hudCanvas == null)
            {
                var crosshair = FindFirstObjectByType<CrosshairHUD>();
                if (crosshair != null) hudCanvas = crosshair.GetComponent<Canvas>();
            }
            if (hudCanvas == null) yield break;

            ConvertToWorldSpaceBoard();
            BuildVrNumpad();

            _classroomProps = FindFirstObjectByType<VRClassroomProps>();
            if (_classroomProps != null)
            {
                _classroomProps.PhaseChanged += SyncVisibilityWithPhase;
                SyncVisibilityWithPhase();
            }
        }

        private void OnDestroy()
        {
            if (_classroomProps != null)
            {
                _classroomProps.PhaseChanged -= SyncVisibilityWithPhase;
            }
        }

        private void SyncVisibilityWithPhase()
        {
            if (hudCanvas == null || _classroomProps == null) return;
            bool show = _classroomProps.IsBenchUnlocked;
            hudCanvas.gameObject.SetActive(show);
            if (show)
            {
                PlaceAboveLabBench();
            }
        }

        private void ConvertToWorldSpaceBoard()
        {
            hudCanvas.renderMode = RenderMode.WorldSpace;
            hudCanvas.worldCamera = Camera.main;

            RectTransform rt = hudCanvas.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(1280f, 800f);
            rt.localScale = Vector3.one * boardScale;
            PlaceAboveLabBench();

            Transform dot = hudCanvas.transform.Find("CrosshairDot");
            if (dot != null) dot.gameObject.SetActive(false);

            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        private void PlaceAboveLabBench()
        {
            if (hudCanvas == null) return;
            RectTransform rt = hudCanvas.GetComponent<RectTransform>();
            rt.position = new Vector3(0.05f, 1.62f, 1.18f);
            rt.rotation = Quaternion.Euler(5f, 0f, 0f);
        }

        public void ToggleOrRecenter(Transform head)
        {
            if (hudCanvas == null || head == null) return;
            if (!hudCanvas.gameObject.activeSelf)
            {
                hudCanvas.gameObject.SetActive(true);
            }

            Vector3 fwd = head.forward;
            fwd.y = 0f;
            if (fwd.sqrMagnitude < 0.001f) fwd = Vector3.forward;
            fwd.Normalize();

            hudCanvas.transform.position = head.position + fwd * 1.45f + Vector3.down * 0.05f;
            hudCanvas.transform.rotation = Quaternion.LookRotation(fwd, Vector3.up);
        }

        private void BuildVrNumpad()
        {
            _readingInput = hudCanvas.GetComponentInChildren<TMP_InputField>(true);
            if (_readingInput == null) return;

            TMP_FontAsset font = TMP_Settings.instance != null ? TMP_Settings.defaultFontAsset : null;
            _keypadRoot = new GameObject("VR_Numpad");
            _keypadRoot.transform.SetParent(hudCanvas.transform, false);
            RectTransform rootRt = _keypadRoot.AddComponent<RectTransform>();
            rootRt.anchorMin = new Vector2(0.54f, 0.34f);
            rootRt.anchorMax = new Vector2(0.74f, 0.66f);
            rootRt.offsetMin = Vector2.zero;
            rootRt.offsetMax = Vector2.zero;

            var bg = _keypadRoot.AddComponent<Image>();
            bg.color = new Color(0.09f, 0.21f, 0.17f, 0.94f);

            string[] keys = { "7", "8", "9", "4", "5", "6", "1", "2", "3", "0", ",", "C" };
            for (int i = 0; i < keys.Length; i++)
            {
                int col = i % 3;
                int row = i / 3;
                string key = keys[i];

                var btnGo = new GameObject($"Key_{key}");
                btnGo.transform.SetParent(_keypadRoot.transform, false);
                RectTransform brt = btnGo.AddComponent<RectTransform>();
                float x0 = 0.05f + col * 0.31f;
                float y1 = 0.94f - row * 0.22f;
                brt.anchorMin = new Vector2(x0, y1 - 0.19f);
                brt.anchorMax = new Vector2(x0 + 0.28f, y1);
                brt.offsetMin = Vector2.zero;
                brt.offsetMax = Vector2.zero;

                var img = btnGo.AddComponent<Image>();
                img.color = key == "C" ? new Color(0.68f, 0.24f, 0.22f, 1f) : new Color(0.20f, 0.44f, 0.62f, 1f);
                Button btn = btnGo.AddComponent<Button>();
                btn.onClick.AddListener(() => OnNumpadKey(key));

                var txtGo = new GameObject("Lbl");
                txtGo.transform.SetParent(btnGo.transform, false);
                RectTransform trt = txtGo.AddComponent<RectTransform>();
                trt.anchorMin = Vector2.zero;
                trt.anchorMax = Vector2.one;
                trt.offsetMin = Vector2.zero;
                trt.offsetMax = Vector2.zero;
                var tmp = txtGo.AddComponent<TextMeshProUGUI>();
                tmp.text = key;
                tmp.fontSize = 18;
                tmp.fontStyle = FontStyles.Bold;
                tmp.color = Color.white;
                tmp.alignment = TextAlignmentOptions.Center;
                if (font != null) tmp.font = font;
                tmp.raycastTarget = false;
            }
        }

        private void OnNumpadKey(string key)
        {
            if (_readingInput == null) return;
            if (key == "C")
            {
                _readingInput.text = string.Empty;
                return;
            }
            if (_readingInput.text.Length < 8)
            {
                _readingInput.text += key;
            }
        }
    }
}
