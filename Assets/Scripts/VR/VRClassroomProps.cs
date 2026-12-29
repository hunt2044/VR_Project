using System;
using System.Collections.Generic;
using Bai25.Lab;
using UnityEngine;

namespace Bai25.VR
{
    public enum ClassroomPhase
    {
        Tutorial,
        FreeExplore,
        ClassFocused,
        AfterClassFree
    }

    public sealed class VRClassroomProps : MonoBehaviour
    {
        private readonly HashSet<ClassroomPropKind> _discovered = new HashSet<ClassroomPropKind>();
        private LabBenchController _bench;
        private AudioSource _sfx;
        private AudioSource _fanHumSource;
        private AudioClip _chimeClip;
        private AudioClip _clickClip;
        private AudioClip _scoreClip;

        // Animated scene references
        private Transform _fanBlades;
        private Transform _fanKnob;
        private Transform _lightSwitchRocker;
        private Transform _globeSphere;
        private Transform _blindsLeft;
        private Transform _blindsRight;
        private readonly List<Transform> _blindSlats = new List<Transform>();
        private Transform _benchCover;
        private Vector3 _benchCoverHome;
        private Transform _spareBatteryLid;
        private Light _deskLampLight;
        private Renderer _deskLampBulb;
        private Light _benchKeySpot;
        private Light _dirLight;
        private Light _windowFill;
        private readonly List<Light> _ceilingLights = new List<Light>();
        private readonly List<Renderer> _ceilingTubes = new List<Renderer>();
        private readonly List<Renderer> _windowSkies = new List<Renderer>();
        private readonly List<(TMPro.TextMeshPro tmp, Color baseColor)> _worldLabels = new List<(TMPro.TextMeshPro, Color)>();
        private readonly List<VRInteractiveBook> _books = new List<VRInteractiveBook>();

        // Ambient baseline for authentic light on/off contrast
        private Color _baseAmbSky;
        private Color _baseAmbEq;
        private Color _baseAmbGnd;

        // Blackboard smooth chalk drawing
        private Renderer _chalkSurface;
        private Texture2D _chalkTex;
        private Color32[] _chalkCleanPixels;
        private bool _hasLastUv;
        private Vector2 _lastDrawUv;

        // Ballistic paper toss
        private GameObject _paperBall;
        private Transform _trashBinTransform;
        private Vector3 _paperStartPos;
        private Vector3 _trashTargetPos;
        private bool _paperFlying;
        private float _paperFlightT;
        private int _trashScore;

        // Physical animation states
        private bool _lightsOn = true;
        private int _fanSpeedLevel; // 0..3
        private float _fanCurrentDegPerSec;
        private float _fanKnobAngle;
        private float _switchRockerAngle = 18f;
        private bool _blindsClosed;
        private float _blindsProgress = 0.14f;
        private int _deskLampLevel = 1; // 0..2
        private float _deskLampCurrentIntensity = 1.4f;
        private bool _spareBoxOpen;
        private float _spareLidAngle;
        private float _globeSpinSpeed;
        private float _coverSlideProgress;
        private bool _coverHiding;

        public ClassroomPhase Phase { get; private set; } = ClassroomPhase.FreeExplore;
        public int DiscoveredCount => _discovered.Count;
        public const int TotalDiscoverableProps = 10;
        public bool IsBenchUnlocked => Phase == ClassroomPhase.ClassFocused || Phase == ClassroomPhase.AfterClassFree;

        public event Action PhaseChanged;
        public event Action DiscoveryUpdated;
        public event Action<string> PropFeedback;

        private void Start()
        {
            _baseAmbSky = RenderSettings.ambientSkyColor;
            _baseAmbEq = RenderSettings.ambientEquatorColor;
            _baseAmbGnd = RenderSettings.ambientGroundColor;

            _bench = FindFirstObjectByType<LabBenchController>();
            if (_bench != null && _bench.Lesson != null)
            {
                _bench.Lesson.StageChanged += OnLessonStageChanged;
            }

            _sfx = gameObject.AddComponent<AudioSource>();
            _sfx.playOnAwake = false;
            _sfx.spatialBlend = 0f;
            _chimeClip = MakeSchoolChimeClip();
            _clickClip = MakeClickClip(580f, 0.045f);
            _scoreClip = MakeClickClip(880f, 0.14f);

            _fanHumSource = gameObject.AddComponent<AudioSource>();
            _fanHumSource.clip = MakeFanHumClip();
            _fanHumSource.loop = true;
            _fanHumSource.volume = 0f;
            _fanHumSource.Play();

            BindSceneProps();
            InitDrawableBlackboard();
            ApplyLightingState();
        }

        private void OnDestroy()
        {
            if (_bench != null && _bench.Lesson != null)
                _bench.Lesson.StageChanged -= OnLessonStageChanged;
            if (_chalkTex != null) Destroy(_chalkTex);
            if (_chimeClip != null) Destroy(_chimeClip);
            if (_clickClip != null) Destroy(_clickClip);
            if (_scoreClip != null) Destroy(_scoreClip);
            if (_fanHumSource != null && _fanHumSource.clip != null) Destroy(_fanHumSource.clip);
        }

        public void CompleteTutorial()
        {
            Phase = ClassroomPhase.FreeExplore;
            PhaseChanged?.Invoke();
            Notify("Em hãy tự do khám phá phòng học! Khi sẵn sàng thực hành, mở tấm phủ bàn thí nghiệm hoặc cầm Phiếu thực hành.");
        }

        public void StartFocusedClass()
        {
            if (Phase == ClassroomPhase.ClassFocused) return;
            Phase = ClassroomPhase.ClassFocused;
            if (_chimeClip != null && _sfx != null) _sfx.PlayOneShot(_chimeClip, 0.65f);

            _coverHiding = true;
            foreach (var b in _books) b?.CloseBook();

            ApplyLightingState();
            if (_bench != null && _bench.Lesson != null && _bench.Lesson.Stage == LessonStage.EnterClass)
            {
                _bench.Lesson.StartClass();
            }

            PhaseChanged?.Invoke();
            Notify("Bắt đầu tiết thực hành Bài 25! Bàn thí nghiệm đã mở, mời em tiến tới kiểm tra dụng cụ.");
        }

        public void EndChalkStroke() => _hasLastUv = false;

        private void OnLessonStageChanged()
        {
            if (_bench != null && _bench.Lesson != null && _bench.Lesson.Stage == LessonStage.Results &&
                Phase == ClassroomPhase.ClassFocused)
            {
                Phase = ClassroomPhase.AfterClassFree;
                ApplyLightingState();
                PhaseChanged?.Invoke();
                Notify("Đã hoàn thành Bài 25! Cả phòng thí nghiệm đã mở tự do trở lại.");
            }
        }

        public bool InteractWithProp(VRPropInteractable prop, RaycastHit hit)
        {
            if (prop == null) return false;

            if (Phase == ClassroomPhase.ClassFocused && !prop.AllowDuringClass &&
                prop.PropKind != ClassroomPropKind.ClassBell &&
                prop.PropKind != ClassroomPropKind.TextbookKHTN8)
            {
                Notify("Đang trong giờ thực hành — hoàn thành xong bài đo sẽ mở khóa lại đồ vật này.");
                return false;
            }

            ClassroomPropKind key = prop.PropKind == ClassroomPropKind.BlackboardEraser
                ? ClassroomPropKind.BlackboardDrawSurface
                : prop.PropKind;
            if (_discovered.Add(key)) DiscoveryUpdated?.Invoke();

            switch (prop.PropKind)
            {
                case ClassroomPropKind.CeilingLightSwitch:
                    _lightsOn = !_lightsOn;
                    ApplyLightingState();
                    PlayClick();
                    Notify(_lightsOn ? "Đã BẬT hệ thống đèn trần phòng thí nghiệm." : "Đã TẮT đèn trần phòng thí nghiệm.");
                    return true;

                case ClassroomPropKind.CeilingFanControl:
                    _fanSpeedLevel = (_fanSpeedLevel + 1) % 4;
                    PlayClick();
                    Notify(_fanSpeedLevel == 0 ? "Quạt trần: Tắt (cánh đang giảm tốc dừng dần)." : $"Quạt trần: Số {_fanSpeedLevel}/3.");
                    return true;

                case ClassroomPropKind.BlackboardDrawSurface:
                    DrawChalkStroke(hit.textureCoord);
                    return true;

                case ClassroomPropKind.BlackboardEraser:
                    ClearChalkboard();
                    PlayClick();
                    Notify("Đã lau sạch bảng đen.");
                    return true;

                case ClassroomPropKind.WindowBlinds:
                    _blindsClosed = !_blindsClosed;
                    ApplyLightingState();
                    PlayClick();
                    Notify(_blindsClosed ? "Đang kéo đóng rèm cửa sổ..." : "Đang kéo mở rèm đón ánh sáng tự nhiên...");
                    return true;

                case ClassroomPropKind.TeacherDeskLamp:
                    _deskLampLevel = (_deskLampLevel + 1) % 3;
                    PlayClick();
                    string[] lv = { "Tắt", "Sáng dịu (50%)", "Sáng rõ (100%)" };
                    Notify($"Đèn bàn giáo viên: {lv[_deskLampLevel]}.");
                    return true;

                case ClassroomPropKind.TextbookKHTN8:
                    VRInteractiveBook book = prop.GetComponentInParent<VRInteractiveBook>();
                    if (book != null)
                    {
                        foreach (var other in _books)
                        {
                            if (other != null && other != book) other.CloseBook();
                        }
                        Transform camT = Camera.main != null ? Camera.main.transform : transform;
                        bool opened = book.ToggleRead(camT);
                        PlayClick();
                        Notify(opened ? $"Đang mở đọc: {book.BookTitle} (bấm lần nữa để gấp sách đặt lại)." : $"Đã gấp {book.BookTitle}.");
                    }
                    return true;

                case ClassroomPropKind.SpareBatteryBox:
                    _spareBoxOpen = !_spareBoxOpen;
                    PlayClick();
                    Notify(_spareBoxOpen ? "Mở hộp pin dự phòng 1,5 V (4 viên)." : "Đóng nắp hộp pin dự phòng.");
                    return true;

                case ClassroomPropKind.GlobeModel:
                    _globeSpinSpeed = Mathf.Min(_globeSpinSpeed + 190f, 340f);
                    PlayClick();
                    Notify("Quả địa cầu đang xoay tự do!");
                    return true;

                case ClassroomPropKind.TrashPaperGame:
                    LaunchPaperBall();
                    return true;

                case ClassroomPropKind.ClassBell:
                    if (Phase == ClassroomPhase.FreeExplore || Phase == ClassroomPhase.Tutorial)
                    {
                        StartFocusedClass();
                    }
                    else
                    {
                        Notify("Tiết thực hành Bài 25 đang diễn ra tại bàn thí nghiệm.");
                    }
                    return true;
            }
            return false;
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            UpdateFanPhysics(dt);
            UpdateSwitchAndBlinds(dt);
            UpdateDeskLampAndBox(dt);
            UpdateGlobeAndCover(dt);
            UpdatePaperBall(dt);
        }

        private void UpdateFanPhysics(float dt)
        {
            float[] targetDegPerSec = { 0f, 150f, 270f, 410f };
            float target = targetDegPerSec[_fanSpeedLevel];
            float accel = target > _fanCurrentDegPerSec ? 115f : 58f; // Realistic spin-up & coast-down inertia
            _fanCurrentDegPerSec = Mathf.MoveTowards(_fanCurrentDegPerSec, target, accel * dt);

            if (_fanBlades != null && _fanCurrentDegPerSec > 0.2f)
            {
                _fanBlades.Rotate(Vector3.up, _fanCurrentDegPerSec * dt, Space.Self);
            }
            if (_fanKnob != null)
            {
                _fanKnobAngle = Mathf.Lerp(_fanKnobAngle, _fanSpeedLevel * 60f, dt * 10f);
                _fanKnob.localRotation = Quaternion.Euler(0f, 0f, -_fanKnobAngle);
            }
            if (_fanHumSource != null)
            {
                float norm = _fanCurrentDegPerSec / 410f;
                _fanHumSource.volume = norm * 0.09f;
                _fanHumSource.pitch = 0.75f + norm * 0.55f;
            }
        }

        private void UpdateSwitchAndBlinds(float dt)
        {
            if (_lightSwitchRocker != null)
            {
                float targetAng = _lightsOn ? 18f : -18f;
                _switchRockerAngle = Mathf.Lerp(_switchRockerAngle, targetAng, dt * 16f);
                _lightSwitchRocker.localRotation = Quaternion.Euler(_switchRockerAngle, 0f, 0f);
            }

            float targetBlind = _blindsClosed ? 1.0f : 0.14f;
            if (Mathf.Abs(_blindsProgress - targetBlind) > 0.002f)
            {
                _blindsProgress = Mathf.MoveTowards(_blindsProgress, targetBlind, dt * 1.15f);
                if (_blindsLeft != null) _blindsLeft.localScale = new Vector3(1f, _blindsProgress, 1f);
                if (_blindsRight != null) _blindsRight.localScale = new Vector3(1f, _blindsProgress, 1f);
                float slatTilt = Mathf.Lerp(8f, 70f, Mathf.InverseLerp(0.14f, 1.0f, _blindsProgress));
                for (int i = 0; i < _blindSlats.Count; i++)
                {
                    if (_blindSlats[i] != null) _blindSlats[i].localRotation = Quaternion.Euler(slatTilt, 0f, 0f);
                }
            }
        }

        private void UpdateDeskLampAndBox(float dt)
        {
            float targetLamp = _deskLampLevel == 0 ? 0f : (_deskLampLevel == 1 ? 1.5f : 3.4f);
            _deskLampCurrentIntensity = Mathf.Lerp(_deskLampCurrentIntensity, targetLamp, dt * 8f);
            if (_deskLampLight != null) _deskLampLight.intensity = _deskLampCurrentIntensity;
            if (_deskLampBulb != null && _deskLampBulb.material != null && _deskLampBulb.material.HasProperty("_EmissionColor"))
            {
                _deskLampBulb.material.SetColor("_EmissionColor", new Color(1f, 0.86f, 0.48f) * (_deskLampCurrentIntensity * 1.1f));
                if (_deskLampCurrentIntensity > 0.03f) _deskLampBulb.material.EnableKeyword("_EMISSION");
                else _deskLampBulb.material.DisableKeyword("_EMISSION");
            }

            if (_spareBatteryLid != null)
            {
                float targetLid = _spareBoxOpen ? -88f : 0f;
                _spareLidAngle = Mathf.Lerp(_spareLidAngle, targetLid, dt * 9f);
                _spareBatteryLid.localRotation = Quaternion.Euler(_spareLidAngle, 0f, 0f);
            }
        }

        private void UpdateGlobeAndCover(float dt)
        {
            if (_globeSphere != null && _globeSpinSpeed > 0.1f)
            {
                _globeSphere.Rotate(Vector3.up, _globeSpinSpeed * dt, Space.Self);
                _globeSpinSpeed *= Mathf.Exp(-0.85f * dt); // Natural bearing friction decay
                if (_globeSpinSpeed < 0.25f) _globeSpinSpeed = 0f;
            }

            if (_coverHiding && _benchCover != null && _benchCover.gameObject.activeSelf)
            {
                _coverSlideProgress += dt * 1.8f;
                float ease = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(_coverSlideProgress));
                _benchCover.position = _benchCoverHome + Vector3.up * (ease * 0.24f) + Vector3.forward * (ease * 0.35f);
                _benchCover.localScale = Vector3.Lerp(Vector3.one, new Vector3(0.95f, 0.05f, 0.15f), ease);
                if (_coverSlideProgress >= 1f) _benchCover.gameObject.SetActive(false);
            }
        }

        private void UpdatePaperBall(float dt)
        {
            if (!_paperFlying || _paperBall == null) return;
            _paperFlightT += dt * 1.35f;
            if (_paperFlightT <= 1f)
            {
                float t = _paperFlightT;
                Vector3 pos = Vector3.Lerp(_paperStartPos, _trashTargetPos, t);
                pos.y += Mathf.Sin(t * Mathf.PI) * 0.72f;
                _paperBall.transform.position = pos;
                _paperBall.transform.Rotate(new Vector3(420f, 180f, 0f) * dt);
            }
            else if (_paperFlightT <= 1.25f)
            {
                // Soft drop into bottom of hollow bin
                float b = (_paperFlightT - 1f) / 0.25f;
                Vector3 bottom = _trashTargetPos - Vector3.up * 0.26f;
                _paperBall.transform.position = Vector3.Lerp(_trashTargetPos, bottom, b * b);
            }
            else
            {
                _paperFlying = false;
                _trashScore++;
                if (_scoreClip != null && _sfx != null) _sfx.PlayOneShot(_scoreClip, 0.65f);
                _paperBall.transform.position = _paperStartPos;
                Notify($"Trúng thùng rác! Tổng số lần ném trúng: {_trashScore}.");
            }
        }

        private void ApplyLightingState()
        {
            bool focused = Phase == ClassroomPhase.ClassFocused;
            float ceilFactor = !_lightsOn ? 0f : (focused ? 0.50f : 1.0f);
            float sunFactor = _blindsClosed ? 0.12f : 1.0f;

            // Real dramatic darkness when ceiling lights are off (especially with blinds closed!)
            float ambScale = Mathf.Clamp(ceilFactor * 0.72f + sunFactor * 0.24f, 0.05f, 1.0f);
            RenderSettings.ambientSkyColor = _baseAmbSky * ambScale;
            RenderSettings.ambientEquatorColor = _baseAmbEq * ambScale;
            RenderSettings.ambientGroundColor = _baseAmbGnd * ambScale;
            RenderSettings.reflectionIntensity = Mathf.Lerp(0.10f, 1.0f, ambScale);

            foreach (Light l in _ceilingLights)
            {
                if (l != null) l.intensity = 1.65f * ceilFactor;
            }
            Color tubeEm = new Color(1.0f, 0.98f, 0.92f) * (ceilFactor * 1.9f);
            foreach (Renderer r in _ceilingTubes)
            {
                if (r == null || r.material == null || !r.material.HasProperty("_EmissionColor")) continue;
                r.material.SetColor("_EmissionColor", tubeEm);
                if (ceilFactor > 0.01f) r.material.EnableKeyword("_EMISSION");
                else r.material.DisableKeyword("_EMISSION");
            }

            if (_dirLight != null) _dirLight.intensity = Mathf.Lerp(0.04f, 0.72f, sunFactor * (_lightsOn ? 1f : 0.45f));
            if (_windowFill != null) _windowFill.intensity = Mathf.Lerp(0.03f, 0.55f, sunFactor);

            Color skyEm = new Color(0.78f, 0.89f, 1.0f) * Mathf.Lerp(0.18f, 1.15f, sunFactor);
            foreach (Renderer w in _windowSkies)
            {
                if (w != null && w.material != null && w.material.HasProperty("_EmissionColor"))
                    w.material.SetColor("_EmissionColor", skyEm);
            }

            if (_benchKeySpot != null)
            {
                _benchKeySpot.intensity = focused ? 4.2f : (_lightsOn ? 2.0f : 0.15f);
            }

            // Dim all unlit 3D wall signs, poster captions & labels with room light so nothing glows neon in the dark!
            float textDim = Mathf.Lerp(0.10f, 1.0f, ambScale);
            for (int i = 0; i < _worldLabels.Count; i++)
            {
                var entry = _worldLabels[i];
                if (entry.tmp == null) continue;
                Color c = entry.baseColor * textDim;
                c.a = entry.baseColor.a;
                entry.tmp.color = c;
            }
        }

        private void BindSceneProps()
        {
            _fanBlades = GameObject.Find("Prop_CeilingFan_Blades")?.transform;
            _fanKnob = GameObject.Find("Prop_FanControl_Knob")?.transform;
            _lightSwitchRocker = GameObject.Find("Prop_LightSwitch_Rocker")?.transform;
            _globeSphere = GameObject.Find("Prop_Globe_Sphere")?.transform;
            _blindsLeft = GameObject.Find("Prop_Blinds_Left")?.transform;
            _blindsRight = GameObject.Find("Prop_Blinds_Right")?.transform;
            CollectBlindSlats(_blindsLeft);
            CollectBlindSlats(_blindsRight);

            _benchCover = GameObject.Find("Prop_LabBenchCover")?.transform;
            if (_benchCover != null) _benchCoverHome = _benchCover.position;
            _spareBatteryLid = GameObject.Find("Prop_BatteryBox_Lid")?.transform;

            _books.Clear();
            _books.AddRange(FindObjectsByType<VRInteractiveBook>(FindObjectsSortMode.None));

            _worldLabels.Clear();
            GameObject roomRoot = GameObject.Find("VR_UpgradedClassroom");
            if (roomRoot != null)
            {
                foreach (var tmp in roomRoot.GetComponentsInChildren<TMPro.TextMeshPro>(true))
                {
                    if (tmp != null) _worldLabels.Add((tmp, tmp.color));
                }
            }

            _deskLampLight = GameObject.Find("Prop_DeskLamp_Light")?.GetComponent<Light>();
            _deskLampBulb = GameObject.Find("Prop_DeskLamp_Bulb")?.GetComponent<Renderer>();
            _benchKeySpot = GameObject.Find("BenchKeySpot")?.GetComponent<Light>();
            _windowFill = GameObject.Find("WindowCoolFill")?.GetComponent<Light>();

            _paperBall = GameObject.Find("Prop_PaperBall");
            GameObject trashGo = GameObject.Find("Prop_TrashBin");
            if (_paperBall != null) _paperStartPos = _paperBall.transform.position;
            if (trashGo != null)
            {
                _trashBinTransform = trashGo.transform;
                _trashTargetPos = trashGo.transform.position + Vector3.up * 0.42f;
            }

            foreach (Light l in FindObjectsByType<Light>(FindObjectsSortMode.None))
            {
                if (l.type == LightType.Directional) _dirLight = l;
                else if (l.name.Contains("VR_CeilingLight")) _ceilingLights.Add(l);
            }
            foreach (Renderer r in FindObjectsByType<Renderer>(FindObjectsSortMode.None))
            {
                if (r.name.Contains("VR_CeilingTube")) _ceilingTubes.Add(r);
                else if (r.name.Contains("_Sky")) _windowSkies.Add(r);
            }
        }

        private void CollectBlindSlats(Transform root)
        {
            if (root == null) return;
            foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
            {
                if (t.name.StartsWith("Slat_")) _blindSlats.Add(t);
            }
        }

        private void InitDrawableBlackboard()
        {
            GameObject go = GameObject.Find("Prop_ChalkDrawSurface");
            if (go == null) return;
            _chalkSurface = go.GetComponent<Renderer>();
            if (_chalkSurface == null) return;

            _chalkTex = new Texture2D(512, 256, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear };
            _chalkCleanPixels = new Color32[512 * 256];
            var baseCol = new Color32(18, 52, 34, 255);
            for (int i = 0; i < _chalkCleanPixels.Length; i++) _chalkCleanPixels[i] = baseCol;
            _chalkTex.SetPixels32(_chalkCleanPixels);
            _chalkTex.Apply();

            Shader lit = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            var mat = new Material(lit) { mainTexture = _chalkTex };
            if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", _chalkTex);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0.14f);
            _chalkSurface.material = mat;
        }

        private void DrawChalkStroke(Vector2 uv)
        {
            if (_chalkTex == null) return;
            int x1 = Mathf.Clamp(Mathf.RoundToInt(uv.x * (_chalkTex.width - 1)), 0, _chalkTex.width - 1);
            int y1 = Mathf.Clamp(Mathf.RoundToInt(uv.y * (_chalkTex.height - 1)), 0, _chalkTex.height - 1);

            if (_hasLastUv && Vector2.Distance(_lastDrawUv, uv) < 0.18f)
            {
                int x0 = Mathf.Clamp(Mathf.RoundToInt(_lastDrawUv.x * (_chalkTex.width - 1)), 0, _chalkTex.width - 1);
                int y0 = Mathf.Clamp(Mathf.RoundToInt(_lastDrawUv.y * (_chalkTex.height - 1)), 0, _chalkTex.height - 1);
                int steps = Mathf.Max(1, Mathf.Max(Mathf.Abs(x1 - x0), Mathf.Abs(y1 - y0)));
                for (int i = 0; i <= steps; i++)
                {
                    float f = i / (float)steps;
                    StampChalkDot(Mathf.RoundToInt(Mathf.Lerp(x0, x1, f)), Mathf.RoundToInt(Mathf.Lerp(y0, y1, f)));
                }
            }
            else
            {
                StampChalkDot(x1, y1);
            }

            _lastDrawUv = uv;
            _hasLastUv = true;
            _chalkTex.Apply();
        }

        private void StampChalkDot(int cx, int cy)
        {
            const int r = 3;
            for (int dy = -r; dy <= r; dy++)
            {
                for (int dx = -r; dx <= r; dx++)
                {
                    if (dx * dx + dy * dy > r * r) continue;
                    int px = cx + dx, py = cy + dy;
                    if (px >= 0 && px < _chalkTex.width && py >= 0 && py < _chalkTex.height)
                        _chalkTex.SetPixel(px, py, new Color(0.95f, 0.96f, 0.92f, 1f));
                }
            }
        }

        private void ClearChalkboard()
        {
            if (_chalkTex == null || _chalkCleanPixels == null) return;
            _chalkTex.SetPixels32(_chalkCleanPixels);
            _chalkTex.Apply();
        }

        private void LaunchPaperBall()
        {
            if (_paperBall == null || _paperFlying) return;
            _paperStartPos = _paperBall.transform.position;
            if (_trashBinTransform != null) _trashTargetPos = _trashBinTransform.position + Vector3.up * 0.42f;
            _paperFlightT = 0f;
            _paperFlying = true;
            PlayClick();
        }

        private void PlayClick()
        {
            if (_clickClip != null && _sfx != null) _sfx.PlayOneShot(_clickClip, 0.55f);
        }

        private void Notify(string msg) => PropFeedback?.Invoke(msg);

        private static AudioClip MakeSchoolChimeClip()
        {
            const int sr = 22050;
            float[] notes = { 523.25f, 659.25f, 783.99f }; // Gentle C5-E5-G5 school intercom chime
            int noteLen = sr / 3;
            var data = new float[noteLen * 3];
            for (int n = 0; n < 3; n++)
            {
                for (int i = 0; i < noteLen; i++)
                {
                    float t = i / (float)sr;
                    float env = Mathf.Exp(-t * 4.5f) * Mathf.Min(1f, t * 40f);
                    data[n * noteLen + i] = (Mathf.Sin(2f * Mathf.PI * notes[n] * t) * 0.7f +
                                             Mathf.Sin(4f * Mathf.PI * notes[n] * t) * 0.2f) * env * 0.38f;
                }
            }
            AudioClip clip = AudioClip.Create("Sfx_SchoolChime", data.Length, 1, sr, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip MakeFanHumClip()
        {
            const int sr = 22050;
            int n = sr * 2;
            var data = new float[n];
            float smooth = 0f;
            var rng = new System.Random(42);
            for (int i = 0; i < n; i++)
            {
                float white = (float)(rng.NextDouble() * 2.0 - 1.0);
                smooth = smooth * 0.94f + white * 0.06f;
                float hum = Mathf.Sin(2f * Mathf.PI * 52f * (i / (float)sr)) * 0.12f;
                data[i] = (smooth * 0.85f + hum) * 0.5f;
            }
            AudioClip clip = AudioClip.Create("Sfx_FanAirflow", n, 1, sr, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip MakeClickClip(float hz, float dur)
        {
            const int sr = 22050;
            int n = Mathf.Max(1, Mathf.RoundToInt(sr * dur));
            var data = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / n;
                data[i] = Mathf.Sin(2f * Mathf.PI * hz * ((float)i / sr)) * (1f - t) * 0.35f;
            }
            AudioClip clip = AudioClip.Create("Sfx_PropClick", n, 1, sr, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
