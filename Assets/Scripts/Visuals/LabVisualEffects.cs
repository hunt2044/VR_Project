using System.Collections.Generic;
using Bai25.Interaction;
using Bai25.Lab;
using UnityEngine;

namespace Bai25.Visuals
{
    /// <summary>
    /// Lớp hiệu ứng thị giác Giai đoạn 2 cho bàn thí nghiệm (KHÔNG sửa logic mạch/điểm):
    /// 1. Quầng sáng billboard trên bóng đèn tỉ lệ độ sáng chưa làm tròn.
    /// 2. Pad xanh/đỏ tại các ô lắp khi đang cầm dụng cụ.
    /// 3. Mũi tên 3D nhấp nhô chỉ ô cần lắp ở Chặng 1.
    /// 4. Chớp đỏ nhẹ ~0,3 s khi báo lỗi đấu sai.
    /// 5. Nhấn nảy nhẹ (punch scale) cho công tắc K và khi xoay cực [R].
    /// 6. Dây dẫn dương màu đỏ / âm màu đen có độ võng nhẹ.
    /// 7. Pulse phát sáng nhẹ khi trỏ tới dụng cụ ở Cảnh 1 (kiểm kê).
    /// </summary>
    public sealed class LabVisualEffects : MonoBehaviour
    {
        private LabBenchController _bench;
        private PlayerInteractor _interactor;
        private Camera _mainCamera;

        private SpriteRenderer _lampHalo;
        private Texture2D _haloTexture;
        private Sprite _haloSprite;

        private readonly Dictionary<Transform, Renderer> _slotPads = new Dictionary<Transform, Renderer>();
        private Material _padValidMat;
        private Material _padInvalidMat;

        private Transform _guideArrow;
        private Material _arrowMat;

        private InteractableObject _heldDevice;
        private InteractableObject _flashDevice;
        private float _flashUntil;
        private readonly List<Renderer> _flashRenderers = new List<Renderer>();
        private readonly List<Color> _flashOrigColors = new List<Color>();

        private Transform _punchTarget;
        private Vector3 _punchBaseScale;
        private float _punchTimer;

        private InteractableObject _pulsedObject;
        private readonly List<Renderer> _pulseRenderers = new List<Renderer>();
        private readonly List<Color> _pulseOrigColors = new List<Color>();

        private float _currentBrightness;

        public void Initialize(LabBenchController bench, PlayerInteractor interactor)
        {
            _bench = bench;
            _interactor = interactor;
            _mainCamera = Camera.main;

            CreateLampHalo();
            CreateSlotPads();
            CreateGuideArrow();
            StyleWiresRedBlackAndSag();

            if (_bench != null)
            {
                _bench.EvaluationUpdated += HandleEvaluationUpdated;
            }

            if (_interactor != null)
            {
                _interactor.HeldDeviceChanged += HandleHeldDeviceChanged;
                _interactor.ErrorFeedbackTriggered += HandleErrorFlash;
                _interactor.DevicePunched += HandleDevicePunch;
            }
        }

        private void OnDestroy()
        {
            if (_bench != null) _bench.EvaluationUpdated -= HandleEvaluationUpdated;
            if (_interactor != null)
            {
                _interactor.HeldDeviceChanged -= HandleHeldDeviceChanged;
                _interactor.ErrorFeedbackTriggered -= HandleErrorFlash;
                _interactor.DevicePunched -= HandleDevicePunch;
            }

            if (_haloSprite != null) Destroy(_haloSprite);
            if (_haloTexture != null) Destroy(_haloTexture);
            if (_padValidMat != null) Destroy(_padValidMat);
            if (_padInvalidMat != null) Destroy(_padInvalidMat);
            if (_arrowMat != null) Destroy(_arrowMat);
        }

        private void Update()
        {
            UpdateLampHalo();
            UpdateGuideArrow();
            UpdateErrorFlash();
            UpdatePunchScale();
            UpdateInspectPulse();
        }

        private void HandleEvaluationUpdated(LiveCircuitEvaluation eval)
        {
            _currentBrightness = eval.LampBrightness;
        }

        private void HandleHeldDeviceChanged(InteractableObject held)
        {
            _heldDevice = held;
            RefreshSlotPadHighlights();
        }

        private void HandleErrorFlash(InteractableObject device)
        {
            if (device == null) return;
            RestoreFlashRenderers();

            _flashDevice = device;
            _flashUntil = Time.unscaledTime + 0.30f;
            _flashRenderers.Clear();
            _flashOrigColors.Clear();

            foreach (Renderer r in device.GetComponentsInChildren<Renderer>())
            {
                if (r == null || r.material == null || !r.material.HasProperty("_EmissionColor")) continue;
                _flashRenderers.Add(r);
                _flashOrigColors.Add(r.material.GetColor("_EmissionColor"));
                r.material.SetColor("_EmissionColor", new Color(1.0f, 0.20f, 0.16f) * 1.3f);
                r.material.EnableKeyword("_EMISSION");
            }
        }

        private void HandleDevicePunch(InteractableObject device)
        {
            if (device == null) return;
            if (_punchTarget != null) _punchTarget.localScale = _punchBaseScale;
            _punchTarget = device.transform;
            _punchBaseScale = _punchTarget.localScale;
            _punchTimer = 0.18f;
        }

        private void CreateLampHalo()
        {
            if (_bench == null || _bench.LampBulbTransform == null) return;

            const int size = 64;
            _haloTexture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            float half = (size - 1) * 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = (x - half) / half;
                    float dy = (y - half) / half;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    float a = Mathf.Clamp01(1f - d);
                    a = a * a * 0.85f;
                    _haloTexture.SetPixel(x, y, new Color(1.0f, 0.88f, 0.45f, a));
                }
            }
            _haloTexture.Apply();

            _haloSprite = Sprite.Create(_haloTexture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
            var haloGo = new GameObject("LampGlowHalo");
            haloGo.transform.SetParent(_bench.LampBulbTransform, false);
            haloGo.transform.localPosition = Vector3.zero;
            _lampHalo = haloGo.AddComponent<SpriteRenderer>();
            _lampHalo.sprite = _haloSprite;
            Shader spriteShader = Shader.Find("Sprites/Default");
            if (spriteShader != null) _lampHalo.material = new Material(spriteShader);
            _lampHalo.enabled = false;
        }

        private void CreateSlotPads()
        {
            if (_bench == null) return;
            Shader urpLit = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            _padValidMat = MakeGlowPadMaterial(urpLit, new Color(0.18f, 0.88f, 0.48f, 0.55f));
            _padInvalidMat = MakeGlowPadMaterial(urpLit, new Color(0.92f, 0.28f, 0.26f, 0.42f));

            foreach (Transform slot in _bench.AllSlotTransforms)
            {
                if (slot == null || _slotPads.ContainsKey(slot)) continue;
                var pad = GameObject.CreatePrimitive(PrimitiveType.Cube);
                pad.name = $"SlotGlow_{slot.name}";
                pad.transform.SetParent(slot, false);
                pad.transform.localPosition = new Vector3(0f, 0.008f, 0f);
                pad.transform.localScale = new Vector3(0.16f, 0.004f, 0.12f);
                var col = pad.GetComponent<Collider>();
                if (col != null) Destroy(col);
                var r = pad.GetComponent<Renderer>();
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                r.enabled = false;
                _slotPads[slot] = r;
            }
        }

        private static Material MakeGlowPadMaterial(Shader shader, Color col)
        {
            var mat = new Material(shader) { color = col };
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", col);
            if (mat.HasProperty("_EmissionColor"))
            {
                mat.SetColor("_EmissionColor", new Color(col.r, col.g, col.b) * 0.65f);
                mat.EnableKeyword("_EMISSION");
            }
            return mat;
        }

        private void CreateGuideArrow()
        {
            Shader urpLit = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            _arrowMat = MakeGlowPadMaterial(urpLit, new Color(1.0f, 0.86f, 0.22f, 1f));

            var arrowRoot = new GameObject("Stage1GuideArrow");
            arrowRoot.transform.SetParent(transform, false);

            var shaft = GameObject.CreatePrimitive(PrimitiveType.Cube);
            shaft.transform.SetParent(arrowRoot.transform, false);
            shaft.transform.localPosition = new Vector3(0f, 0.06f, 0f);
            shaft.transform.localScale = new Vector3(0.022f, 0.08f, 0.022f);
            Destroy(shaft.GetComponent<Collider>());
            shaft.GetComponent<Renderer>().sharedMaterial = _arrowMat;
            shaft.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            var tip = GameObject.CreatePrimitive(PrimitiveType.Cube);
            tip.transform.SetParent(arrowRoot.transform, false);
            tip.transform.localPosition = new Vector3(0f, 0.015f, 0f);
            tip.transform.localRotation = Quaternion.Euler(0f, 0f, 45f);
            tip.transform.localScale = new Vector3(0.042f, 0.042f, 0.022f);
            Destroy(tip.GetComponent<Collider>());
            tip.GetComponent<Renderer>().sharedMaterial = _arrowMat;
            tip.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            _guideArrow = arrowRoot.transform;
            _guideArrow.gameObject.SetActive(false);
        }

        private void StyleWiresRedBlackAndSag()
        {
            if (_bench == null) return;
            foreach (LineRenderer lr in _bench.GetComponentsInChildren<LineRenderer>(true))
            {
                if (lr == null || lr.positionCount < 2) continue;
                bool isPositive = lr.name.Contains("Positive") || lr.name.Contains("RheostatToSwitch");
                Color c = isPositive ? new Color(0.84f, 0.16f, 0.15f) : new Color(0.14f, 0.15f, 0.18f);
                lr.startColor = c;
                lr.endColor = c;
                lr.startWidth = 0.011f;
                lr.endWidth = 0.011f;
                if (lr.sharedMaterial != null && lr.sharedMaterial.HasProperty("_BaseColor"))
                {
                    var m = new Material(lr.sharedMaterial);
                    m.SetColor("_BaseColor", c);
                    m.color = c;
                    lr.material = m;
                }

                // Thêm độ võng nhẹ tự nhiên cho dây 2 điểm
                if (lr.positionCount == 2)
                {
                    Vector3 a = lr.GetPosition(0);
                    Vector3 b = lr.GetPosition(1);
                    Vector3 mid = (a + b) * 0.5f + Vector3.down * 0.012f;
                    lr.positionCount = 3;
                    lr.SetPosition(0, a);
                    lr.SetPosition(1, mid);
                    lr.SetPosition(2, b);
                }
            }
        }

        private void RefreshSlotPadHighlights()
        {
            bool show = _heldDevice != null && _bench != null;
            foreach (KeyValuePair<Transform, Renderer> kv in _slotPads)
            {
                if (kv.Value == null) continue;
                kv.Value.enabled = show;
                if (!show) continue;

                bool accepts = _bench.DoesSlotAccept(_heldDevice.DeviceKind, kv.Key);
                kv.Value.sharedMaterial = accepts ? _padValidMat : _padInvalidMat;
            }
        }

        private void UpdateLampHalo()
        {
            if (_lampHalo == null) return;
            bool on = _currentBrightness > 0.001f;
            _lampHalo.enabled = on;
            if (!on) return;

            if (_mainCamera == null) _mainCamera = Camera.main;
            if (_mainCamera != null)
            {
                _lampHalo.transform.rotation = _mainCamera.transform.rotation;
            }

            float s = Mathf.Lerp(0.18f, 0.42f, _currentBrightness);
            _lampHalo.transform.localScale = new Vector3(s, s, 1f);
            _lampHalo.color = new Color(1.0f, 0.90f, 0.48f, Mathf.Clamp01(_currentBrightness * 0.85f));
        }

        private void UpdateGuideArrow()
        {
            if (_guideArrow == null || _bench == null || _bench.Lesson == null) return;

            Transform targetSlot = null;
            if (_bench.Lesson.Stage == LessonStage.Stage1Guided)
            {
                var snap = _bench.BuildSnapshot();
                if (!snap.HasBattery) targetSlot = _bench.BatterySlotTransform;
                else if (!snap.AmmeterAtPos1 && !_bench.Lesson.RecordedValues.ContainsKey(ReportCellId.I_B0_Pos1))
                    targetSlot = _bench.FirstAmmeterSlotTransform;
                else if (!snap.AmmeterAtPos2 && _bench.Lesson.RecordedValues.ContainsKey(ReportCellId.I_B0_Pos1) &&
                         !_bench.Lesson.RecordedValues.ContainsKey(ReportCellId.I_B0_Pos2))
                    targetSlot = _bench.SecondAmmeterSlotTransform;
            }

            bool show = targetSlot != null;
            _guideArrow.gameObject.SetActive(show);
            if (!show) return;

            float bob = Mathf.Sin(Time.unscaledTime * 4.5f) * 0.025f;
            _guideArrow.position = targetSlot.position + targetSlot.up * (0.24f + bob);
            _guideArrow.Rotate(Vector3.up, 65f * Time.unscaledDeltaTime, Space.World);
        }

        private void UpdateErrorFlash()
        {
            if (_flashDevice != null && Time.unscaledTime >= _flashUntil)
            {
                RestoreFlashRenderers();
            }
        }

        private void RestoreFlashRenderers()
        {
            for (int i = 0; i < _flashRenderers.Count; i++)
            {
                var r = _flashRenderers[i];
                if (r == null || r.material == null) continue;
                Color orig = i < _flashOrigColors.Count ? _flashOrigColors[i] : Color.black;
                r.material.SetColor("_EmissionColor", orig);
                if (orig.maxColorComponent <= 0.001f) r.material.DisableKeyword("_EMISSION");
            }
            _flashRenderers.Clear();
            _flashOrigColors.Clear();
            _flashDevice = null;
        }

        private void UpdatePunchScale()
        {
            if (_punchTarget == null) return;
            _punchTimer -= Time.unscaledDeltaTime;
            if (_punchTimer <= 0f)
            {
                _punchTarget.localScale = _punchBaseScale;
                _punchTarget = null;
                return;
            }

            float t = _punchTimer / 0.18f;
            float factor = 1f + Mathf.Sin(t * Mathf.PI) * 0.12f;
            _punchTarget.localScale = _punchBaseScale * factor;
        }

        private void UpdateInspectPulse()
        {
            if (_bench == null || _bench.Lesson == null || _interactor == null) return;

            InteractableObject target = _bench.Lesson.Stage == LessonStage.InspectEquipment
                ? _interactor.HoveredObject
                : null;
            if (target != null && target.DeviceKind == LabDeviceKind.Lamp) target = null;

            if (_pulsedObject != target)
            {
                RestorePulseRenderers();
                _pulsedObject = target;
                if (_pulsedObject != null)
                {
                    foreach (Renderer r in _pulsedObject.GetComponentsInChildren<Renderer>())
                    {
                        if (r == null || r.material == null || !r.material.HasProperty("_EmissionColor")) continue;
                        _pulseRenderers.Add(r);
                        _pulseOrigColors.Add(r.material.GetColor("_EmissionColor"));
                    }
                }
            }

            if (_pulsedObject == null) return;

            float pulse = 0.25f + 0.22f * (Mathf.Sin(Time.unscaledTime * 6f) * 0.5f + 0.5f);
            Color c = new Color(0.28f, 0.58f, 0.85f) * pulse;
            for (int i = 0; i < _pulseRenderers.Count; i++)
            {
                Renderer r = _pulseRenderers[i];
                if (r == null || r.material == null) continue;
                r.material.SetColor("_EmissionColor", c);
                r.material.EnableKeyword("_EMISSION");
            }
        }

        private void RestorePulseRenderers()
        {
            for (int i = 0; i < _pulseRenderers.Count; i++)
            {
                Renderer r = _pulseRenderers[i];
                if (r == null || r.material == null) continue;
                Color orig = i < _pulseOrigColors.Count ? _pulseOrigColors[i] : Color.black;
                r.material.SetColor("_EmissionColor", orig);
                if (orig.maxColorComponent <= 0.001f) r.material.DisableKeyword("_EMISSION");
            }
            _pulseRenderers.Clear();
            _pulseOrigColors.Clear();
            _pulsedObject = null;
        }
    }
}
