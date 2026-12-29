using System;
using System.Collections.Generic;
using Bai25.Lab;
using TMPro;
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
        private AudioClip _bellClip;
        private AudioClip _clickClip;
        private AudioClip _scoreClip;

        // Animated scene references discovered by name
        private Transform _fanBlades;
        private Transform _globeSphere;
        private Transform _blindsLeft;
        private Transform _blindsRight;
        private Transform _benchCover;
        private Transform _bellBody;
        private Transform _spareBatteryLid;
        private Light _deskLampLight;
        private Renderer _deskLampBulb;
        private Light _benchKeySpot;
        private readonly List<Light> _ceilingLights = new List<Light>();
        private readonly List<Renderer> _ceilingTubes = new List<Renderer>();
        private GameObject _textbookPopup;

        // Blackboard drawable surface
        private Renderer _chalkSurface;
        private Texture2D _chalkTex;
        private Color32[] _chalkCleanPixels;

        // Paper toss physics
        private GameObject _paperBall;
        private Vector3 _paperStartPos;
        private Vector3 _trashTargetPos;
        private bool _paperFlying;
        private float _paperFlightT;
        private int _trashScore;

        // States
        private bool _lightsOn = true;
        private int _fanSpeedLevel; // 0..3
        private bool _blindsClosed;
        private int _deskLampLevel = 1; // 0..2
        private bool _spareBoxOpen;
        private float _globeSpinSpeed = 12f;
        private float _bellShakeTimer;
        private float _recessElapsed;
        private const float AutoBellSeconds = 180f;

        public ClassroomPhase Phase { get; private set; } = ClassroomPhase.Tutorial;
        public int DiscoveredCount => _discovered.Count;
        public const int TotalDiscoverableProps = 10;
        public bool IsBenchUnlocked => Phase == ClassroomPhase.ClassFocused || Phase == ClassroomPhase.AfterClassFree;
        public string LatestStatusMessage { get; private set; } = string.Empty;

        public event Action PhaseChanged;
        public event Action DiscoveryUpdated;
        public event Action<string> PropFeedback;

        private void Start()
        {
            _bench = FindFirstObjectByType<LabBenchController>();
            if (_bench != null && _bench.Lesson != null)
            {
                _bench.Lesson.StageChanged += OnLessonStageChanged;
            }

            _sfx = gameObject.AddComponent<AudioSource>();
            _sfx.playOnAwake = false;
            _sfx.spatialBlend = 0f;
            _bellClip = MakeBellClip();
            _clickClip = MakeClickClip(640f, 0.06f);
            _scoreClip = MakeClickClip(920f, 0.16f);

            BindSceneProps();
            InitDrawableBlackboard();
            SetBenchCoverVisible(true);
        }

        private void OnDestroy()
        {
            if (_bench != null && _bench.Lesson != null)
            {
                _bench.Lesson.StageChanged -= OnLessonStageChanged;
            }
            if (_chalkTex != null) Destroy(_chalkTex);
            if (_bellClip != null) Destroy(_bellClip);
            if (_clickClip != null) Destroy(_clickClip);
            if (_scoreClip != null) Destroy(_scoreClip);
        }

        public void CompleteTutorial()
        {
            if (Phase != ClassroomPhase.Tutorial) return;
            Phase = ClassroomPhase.FreeExplore;
            _recessElapsed = 0f;
            SetBenchCoverVisible(true);
            PhaseChanged?.Invoke();
            Notify("Giờ ra chơi! Em hãy tự do khám phá 10 đồ vật trong phòng, bấm chuông vàng trên tường khi sẵn sàng vào tiết.");
        }

        public void StartFocusedClass()
        {
            if (Phase == ClassroomPhase.ClassFocused) return;
            Phase = ClassroomPhase.ClassFocused;
            _bellShakeTimer = 1.1f;
            if (_bellClip != null && _sfx != null) _sfx.PlayOneShot(_bellClip, 0.75f);

            SetBenchCoverVisible(false);
            if (_textbookPopup != null) _textbookPopup.SetActive(false);

            // Focus lighting onto the lab bench
            ApplyRoomLights(true, focusedMode: true);
            if (_bench != null && _bench.Lesson != null && _bench.Lesson.Stage == LessonStage.EnterClass)
            {
                _bench.Lesson.StartClass();
            }

            PhaseChanged?.Invoke();
            Notify("Reng reng! Vào tiết thực hành Bài 25. Đèn bàn thí nghiệm đã bật sáng — mời em quay về bàn!");
        }

        private void OnLessonStageChanged()
        {
            if (_bench != null && _bench.Lesson != null && _bench.Lesson.Stage == LessonStage.Results &&
                Phase == ClassroomPhase.ClassFocused)
            {
                Phase = ClassroomPhase.AfterClassFree;
                ApplyRoomLights(true, focusedMode: false);
                PhaseChanged?.Invoke();
                Notify("Hoàn thành tiết học! Toàn bộ đồ vật trong phòng đã được mở khóa trở lại.");
            }
        }

        public bool InteractWithProp(VRPropInteractable prop, RaycastHit hit)
        {
            if (prop == null) return false;

            if (Phase == ClassroomPhase.ClassFocused && !prop.AllowDuringClass &&
                prop.PropKind != ClassroomPropKind.ClassBell &&
                prop.PropKind != ClassroomPropKind.TextbookKHTN8)
            {
                Notify("Đang trong giờ thực hành tập trung! Hãy quay lại bàn thí nghiệm (hoàn thành xong sẽ mở lại đồ chơi).");
                return false;
            }

            ClassroomPropKind discoveryKey = prop.PropKind == ClassroomPropKind.BlackboardEraser
                ? ClassroomPropKind.BlackboardDrawSurface
                : prop.PropKind;
            if (_discovered.Add(discoveryKey))
            {
                DiscoveryUpdated?.Invoke();
            }

            switch (prop.PropKind)
            {
                case ClassroomPropKind.CeilingLightSwitch:
                    _lightsOn = !_lightsOn;
                    ApplyRoomLights(_lightsOn, Phase == ClassroomPhase.ClassFocused);
                    PlayClick();
                    Notify(_lightsOn ? "Đã BẬT đèn trần phòng học." : "Đã TẮT đèn trần — quan sát ánh sáng từ cửa sổ và đèn bàn!");
                    return true;

                case ClassroomPropKind.CeilingFanControl:
                    _fanSpeedLevel = (_fanSpeedLevel + 1) % 4;
                    PlayClick();
                    Notify(_fanSpeedLevel == 0 ? "Quạt trần: TẮT." : $"Quạt trần: Tốc độ số {_fanSpeedLevel}/3.");
                    return true;

                case ClassroomPropKind.BlackboardDrawSurface:
                    DrawChalkAt(hit.textureCoord);
                    return true;

                case ClassroomPropKind.BlackboardEraser:
                    ClearChalkboard();
                    PlayClick();
                    Notify("Đã lau sạch bảng đen.");
                    return true;

                case ClassroomPropKind.WindowBlinds:
                    _blindsClosed = !_blindsClosed;
                    ApplyBlinds();
                    PlayClick();
                    Notify(_blindsClosed ? "Đã kéo ĐÓNG rèm cửa sổ." : "Đã kéo MỞ rèm cửa sổ đón ánh sáng.");
                    return true;

                case ClassroomPropKind.TeacherDeskLamp:
                    _deskLampLevel = (_deskLampLevel + 1) % 3;
                    ApplyDeskLamp();
                    PlayClick();
                    string[] lv = { "TẮT", "Sáng nhẹ (50%)", "Sáng mạnh (100%)" };
                    Notify($"Đèn bàn giáo viên: {lv[_deskLampLevel]}.");
                    return true;

                case ClassroomPropKind.TextbookKHTN8:
                    if (_textbookPopup != null)
                    {
                        bool next = !_textbookPopup.activeSelf;
                        _textbookPopup.SetActive(next);
                        PlayClick();
                        Notify(next ? "Đã mở Sách giáo khoa KHTN 8 – Tóm tắt Bài 25." : "Đã gấp sách giáo khoa.");
                    }
                    return true;

                case ClassroomPropKind.SpareBatteryBox:
                    _spareBoxOpen = !_spareBoxOpen;
                    if (_spareBatteryLid != null)
                    {
                        _spareBatteryLid.localRotation = _spareBoxOpen ? Quaternion.Euler(-85f, 0f, 0f) : Quaternion.identity;
                    }
                    PlayClick();
                    Notify(_spareBoxOpen ? "Hộp pin dự phòng 1,5 V (4 viên) — chú ý cực (+) có núm kim loại nhô lên." : "Đã đóng hộp pin dự phòng.");
                    return true;

                case ClassroomPropKind.GlobeModel:
                    _globeSpinSpeed = 240f;
                    PlayClick();
                    Notify("Quả địa cầu đang xoay!");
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
                        _bellShakeTimer = 0.7f;
                        if (_bellClip != null && _sfx != null) _sfx.PlayOneShot(_bellClip, 0.55f);
                        Notify("Chuông đã reo — tiết học đang diễn ra!");
                    }
                    return true;
            }
            return false;
        }

        private void Update()
        {
            if (Phase == ClassroomPhase.FreeExplore)
            {
                _recessElapsed += Time.deltaTime;
                if (_recessElapsed >= AutoBellSeconds)
                {
                    StartFocusedClass();
                }
            }

            if (_fanBlades != null && _fanSpeedLevel > 0)
            {
                _fanBlades.Rotate(Vector3.up, _fanSpeedLevel * 190f * Time.deltaTime, Space.Self);
            }

            if (_globeSphere != null)
            {
                _globeSphere.Rotate(Vector3.up, _globeSpinSpeed * Time.deltaTime, Space.Self);
                _globeSpinSpeed = Mathf.Lerp(_globeSpinSpeed, 10f, Time.deltaTime * 1.1f);
            }

            if (_bellShakeTimer > 0f && _bellBody != null)
            {
                _bellShakeTimer -= Time.deltaTime;
                float ang = _bellShakeTimer > 0f ? Mathf.Sin(Time.time * 42f) * 14f : 0f;
                _bellBody.localRotation = Quaternion.Euler(0f, 0f, ang);
            }

            if (_paperFlying && _paperBall != null)
            {
                _paperFlightT += Time.deltaTime * 1.45f;
                float t = Mathf.Clamp01(_paperFlightT);
                Vector3 pos = Vector3.Lerp(_paperStartPos, _trashTargetPos, t);
                pos.y += Mathf.Sin(t * Mathf.PI) * 0.65f;
                _paperBall.transform.position = pos;
                _paperBall.transform.Rotate(Vector3.right, 360f * Time.deltaTime);

                if (t >= 1f)
                {
                    _paperFlying = false;
                    _trashScore++;
                    if (_scoreClip != null && _sfx != null) _sfx.PlayOneShot(_scoreClip, 0.7f);
                    Notify($"Vào giỏ! Điểm ném giấy: {_trashScore} lần trúng.");
                }
            }
        }

        private void BindSceneProps()
        {
            _fanBlades = GameObject.Find("Prop_CeilingFan_Blades")?.transform;
            _globeSphere = GameObject.Find("Prop_Globe_Sphere")?.transform;
            _blindsLeft = GameObject.Find("Prop_Blinds_Left")?.transform;
            _blindsRight = GameObject.Find("Prop_Blinds_Right")?.transform;
            _benchCover = GameObject.Find("Prop_LabBenchCover")?.transform;
            _bellBody = GameObject.Find("Prop_ClassBell_Dome")?.transform;
            _spareBatteryLid = GameObject.Find("Prop_BatteryBox_Lid")?.transform;
            _textbookPopup = GameObject.Find("Prop_Textbook_OpenPanel");
            if (_textbookPopup != null) _textbookPopup.SetActive(false);

            GameObject lampGo = GameObject.Find("Prop_DeskLamp_Light");
            if (lampGo != null) _deskLampLight = lampGo.GetComponent<Light>();
            GameObject bulbGo = GameObject.Find("Prop_DeskLamp_Bulb");
            if (bulbGo != null) _deskLampBulb = bulbGo.GetComponent<Renderer>();

            GameObject spotGo = GameObject.Find("BenchKeySpot");
            if (spotGo != null) _benchKeySpot = spotGo.GetComponent<Light>();

            _paperBall = GameObject.Find("Prop_PaperBall");
            GameObject trashGo = GameObject.Find("Prop_TrashBin");
            if (_paperBall != null) _paperStartPos = _paperBall.transform.position;
            if (trashGo != null) _trashTargetPos = trashGo.transform.position + Vector3.up * 0.34f;

            foreach (Light l in FindObjectsByType<Light>(FindObjectsSortMode.None))
            {
                if (l.name.Contains("CeilingLight")) _ceilingLights.Add(l);
            }
            foreach (Renderer r in FindObjectsByType<Renderer>(FindObjectsSortMode.None))
            {
                if (r.name.Contains("CeilingTube")) _ceilingTubes.Add(r);
            }
        }

        private void InitDrawableBlackboard()
        {
            GameObject go = GameObject.Find("Prop_ChalkDrawSurface");
            if (go == null) return;
            _chalkSurface = go.GetComponent<Renderer>();
            if (_chalkSurface == null) return;

            _chalkTex = new Texture2D(256, 128, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear };
            _chalkCleanPixels = new Color32[256 * 128];
            var baseCol = new Color32(18, 52, 34, 255);
            for (int i = 0; i < _chalkCleanPixels.Length; i++) _chalkCleanPixels[i] = baseCol;
            _chalkTex.SetPixels32(_chalkCleanPixels);
            _chalkTex.Apply();

            Shader lit = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            var mat = new Material(lit) { mainTexture = _chalkTex };
            if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", _chalkTex);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0.12f);
            _chalkSurface.material = mat;
        }

        private void DrawChalkAt(Vector2 uv)
        {
            if (_chalkTex == null) return;
            int cx = Mathf.Clamp(Mathf.RoundToInt(uv.x * (_chalkTex.width - 1)), 0, _chalkTex.width - 1);
            int cy = Mathf.Clamp(Mathf.RoundToInt(uv.y * (_chalkTex.height - 1)), 0, _chalkTex.height - 1);
            const int r = 3;
            for (int dy = -r; dy <= r; dy++)
            {
                for (int dx = -r; dx <= r; dx++)
                {
                    if (dx * dx + dy * dy > r * r) continue;
                    int px = cx + dx;
                    int py = cy + dy;
                    if (px >= 0 && px < _chalkTex.width && py >= 0 && py < _chalkTex.height)
                    {
                        _chalkTex.SetPixel(px, py, new Color(0.95f, 0.96f, 0.92f, 1f));
                    }
                }
            }
            _chalkTex.Apply();
        }

        private void ClearChalkboard()
        {
            if (_chalkTex == null || _chalkCleanPixels == null) return;
            _chalkTex.SetPixels32(_chalkCleanPixels);
            _chalkTex.Apply();
        }

        private void ApplyRoomLights(bool on, bool focusedMode)
        {
            float mult = !on ? 0f : (focusedMode ? 0.55f : 1.0f);
            foreach (Light l in _ceilingLights)
            {
                if (l != null) l.intensity = 1.25f * mult;
            }
            Color tubeEm = on ? new Color(1.0f, 0.98f, 0.92f) * (focusedMode ? 0.9f : 1.55f) : Color.black;
            foreach (Renderer r in _ceilingTubes)
            {
                if (r != null && r.material != null && r.material.HasProperty("_EmissionColor"))
                {
                    r.material.SetColor("_EmissionColor", tubeEm);
                }
            }
            if (_benchKeySpot != null)
            {
                _benchKeySpot.intensity = focusedMode ? 3.8f : (on ? 2.4f : 0.8f);
            }
            RenderSettings.ambientIntensity = on ? (focusedMode ? 0.78f : 1.0f) : 0.35f;
        }

        private void ApplyBlinds()
        {
            float scaleY = _blindsClosed ? 1.0f : 0.18f;
            if (_blindsLeft != null) _blindsLeft.localScale = new Vector3(1f, scaleY, 1f);
            if (_blindsRight != null) _blindsRight.localScale = new Vector3(1f, scaleY, 1f);
        }

        private void ApplyDeskLamp()
        {
            float intensity = _deskLampLevel == 0 ? 0f : (_deskLampLevel == 1 ? 1.1f : 2.6f);
            if (_deskLampLight != null) _deskLampLight.intensity = intensity;
            if (_deskLampBulb != null && _deskLampBulb.material != null && _deskLampBulb.material.HasProperty("_EmissionColor"))
            {
                _deskLampBulb.material.SetColor("_EmissionColor", new Color(1f, 0.86f, 0.45f) * intensity);
                if (intensity > 0f) _deskLampBulb.material.EnableKeyword("_EMISSION");
                else _deskLampBulb.material.DisableKeyword("_EMISSION");
            }
        }

        private void LaunchPaperBall()
        {
            if (_paperBall == null || _paperFlying) return;
            _paperBall.transform.position = _paperStartPos;
            _paperFlightT = 0f;
            _paperFlying = true;
            PlayClick();
        }

        private void SetBenchCoverVisible(bool visible)
        {
            if (_benchCover != null) _benchCover.gameObject.SetActive(visible);
        }

        private void PlayClick()
        {
            if (_clickClip != null && _sfx != null) _sfx.PlayOneShot(_clickClip, 0.65f);
        }

        private void Notify(string msg)
        {
            LatestStatusMessage = msg;
            PropFeedback?.Invoke(msg);
        }

        private static AudioClip MakeBellClip()
        {
            const int sr = 22050;
            int n = sr;
            var data = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / sr;
                float ring = Mathf.Abs(Mathf.Sin(t * 22f * Mathf.PI));
                float tone = Mathf.Sin(2f * Mathf.PI * 1046f * t) * 0.55f + Mathf.Sin(2f * Mathf.PI * 1568f * t) * 0.35f;
                data[i] = tone * ring * Mathf.Pow(1f - t, 1.3f) * 0.45f;
            }
            AudioClip clip = AudioClip.Create("Sfx_ClassBell", n, 1, sr, false);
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
