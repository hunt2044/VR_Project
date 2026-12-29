using System.Collections.Generic;
using Bai25.Interaction;
using Bai25.Lab;
using UnityEngine;
using UnityEngine.UI;

namespace Bai25.VR
{
    public sealed class QuestHandRayInteractor : MonoBehaviour
    {
        [SerializeField] private QuestVRRig rig;
        [SerializeField] private LabBenchController labBench;
        [SerializeField] private Transform tableSurfaceTransform;
        [SerializeField] private float rayLength = 4.2f;
        [SerializeField] private float snapRadius = 0.16f;

        private LineRenderer _laser;
        private Material _laserMat;
        private Transform _hitDot;
        private Material _dotMat;

        private InteractableObject _hoveredLab;
        private VRPropInteractable _hoveredProp;
        private VRPhysicsGrabbable _hoveredPhys;

        private InteractableObject _heldLab;
        private Collider[] _heldLabColliders;
        private Bounds _heldLabBounds;
        private float _heldDistance = 0.85f;

        private VRPhysicsGrabbable _heldPhys;
        private float _heldPhysDistance = 1.2f;
        private Vector3 _lastPhysTargetPos;

        private readonly RaycastHit[] _holdHits = new RaycastHit[24];
        private readonly List<Button> _buttons = new List<Button>(48);
        private Transform _dragControl;
        private Plane _dragPlane;
        private float _dragStartX;
        private decimal _dragStartOhms;

        private QuestWorldHudAdapter _hudAdapter;
        private VRClassroomProps _classroomProps;
        private VRWristNotebook _wristNotebook;
        private VRDiegeticOnboarding _onboarding;

        public void Configure(QuestVRRig vrRig, LabBenchController bench, Transform tableSurface)
        {
            rig = vrRig;
            labBench = bench;
            tableSurfaceTransform = tableSurface;
        }

        private void Start()
        {
            if (rig == null) rig = GetComponent<QuestVRRig>();
            if (labBench == null) labBench = FindAnyObjectByType<LabBenchController>();
            _hudAdapter = FindAnyObjectByType<QuestWorldHudAdapter>();

            _classroomProps = FindAnyObjectByType<VRClassroomProps>() ?? gameObject.AddComponent<VRClassroomProps>();
            _wristNotebook = FindAnyObjectByType<VRWristNotebook>();
            if (_wristNotebook == null)
            {
                _wristNotebook = gameObject.AddComponent<VRWristNotebook>();
                _wristNotebook.Initialize(rig, _classroomProps, _hudAdapter, labBench);
            }

            _onboarding = FindAnyObjectByType<VRDiegeticOnboarding>();
            if (_onboarding == null)
            {
                _onboarding = gameObject.AddComponent<VRDiegeticOnboarding>();
                _onboarding.Initialize(rig, _classroomProps, _wristNotebook);
            }

            CreateSmartLaser();
        }

        private void OnDestroy()
        {
            if (_laserMat != null) Destroy(_laserMat);
            if (_dotMat != null) Destroy(_dotMat);
        }

        private void Update()
        {
            if (rig == null || rig.RightHandTransform == null) return;

            if (rig.MenuDown && !rig.IsRealHeadsetActive && _hudAdapter != null)
            {
                _hudAdapter.ToggleOrRecenter(rig.RigCamera != null ? rig.RigCamera.transform : transform);
            }

            Vector3 origin = rig.RightHandTransform.TransformPoint(new Vector3(0f, 0.004f, 0.095f));
            Ray ray = new Ray(origin, rig.RightHandTransform.forward);

            if (_dragControl != null)
            {
                UpdateResistance(ray);
                return;
            }

            if (_heldPhys != null)
            {
                rig.RightHandModel?.SetPose(VRHandPose.Grab);
                UpdateHeldPhysicsObject(ray);
                return;
            }

            if (_heldLab != null)
            {
                rig.RightHandModel?.SetPose(VRHandPose.Grab);
                UpdateHeldLabObject(ray);
                return;
            }

            if (TryRaycastAllWorldUi(ray, out Vector3 uiHit, out Button uiBtn))
            {
                ClearAll3DHover();
                _classroomProps?.EndChalkStroke();
                rig.RightHandModel?.SetPose(VRHandPose.Point);
                ShowLaser(origin, uiHit, new Color(1.0f, 0.86f, 0.24f));
                _wristNotebook?.ShowContextualTooltip(Vector3.zero, string.Empty);

                if (rig.TriggerDown && uiBtn != null && uiBtn.interactable)
                {
                    uiBtn.onClick.Invoke();
                }
                return;
            }

            if (_hudAdapter != null && _hudAdapter.ActiveDialog != null)
            {
                ClearAll3DHover();
                HideLaser();
                _wristNotebook?.ShowContextualTooltip(Vector3.zero, string.Empty);
                return;
            }
            Update3DTarget(ray);
        }

        private void CreateSmartLaser()
        {
            var go = new GameObject("VRSmartLaser");
            go.transform.SetParent(transform, false);
            _laser = go.AddComponent<LineRenderer>();
            _laser.positionCount = 2;
            _laser.startWidth = 0.0038f;
            _laser.endWidth = 0.0018f;
            _laser.useWorldSpace = true;
            Shader unlit = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Sprites/Default");
            _laserMat = new Material(unlit) { color = new Color(0.28f, 0.92f, 0.72f) };
            _laser.material = _laserMat;
            _laser.enabled = false;

            var dotGo = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            dotGo.name = "VRLaserDot";
            dotGo.transform.SetParent(transform, false);
            dotGo.transform.localScale = Vector3.one * 0.016f;
            Destroy(dotGo.GetComponent<Collider>());
            _dotMat = new Material(unlit) { color = Color.white };
            var dr = dotGo.GetComponent<Renderer>();
            dr.sharedMaterial = _dotMat;
            dr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            _hitDot = dotGo.transform;
            _hitDot.gameObject.SetActive(false);
        }

        private void ShowLaser(Vector3 start, Vector3 end, Color color)
        {
            if (_laser != null)
            {
                _laser.enabled = true;
                _laser.SetPosition(0, start);
                _laser.SetPosition(1, end);
                _laser.startColor = color;
                _laser.endColor = color;
                if (_laserMat != null) _laserMat.color = color;
            }
            if (_hitDot != null)
            {
                _hitDot.gameObject.SetActive(true);
                _hitDot.position = end;
                if (_dotMat != null) _dotMat.color = color;
            }
        }

        private void HideLaser()
        {
            if (_laser != null) _laser.enabled = false;
            if (_hitDot != null) _hitDot.gameObject.SetActive(false);
        }

        private bool TryRaycastAllWorldUi(Ray ray, out Vector3 bestHit, out Button bestBtn)
        {
            bestHit = Vector3.zero;
            bestBtn = null;
            float bestDist = rayLength;

            if (_wristNotebook != null)
            {
                foreach (Canvas c in _wristNotebook.ExtraUiCanvases)
                {
                    if (TryRaycastSingleCanvas(c, ray, bestDist, out float d, out Vector3 pt, out Button b))
                    {
                        bestDist = d; bestHit = pt; bestBtn = b;
                    }
                }
            }

            if (_hudAdapter != null && _hudAdapter.HudCanvas != null)
            {
                if (TryRaycastSingleCanvas(_hudAdapter.HudCanvas, ray, bestDist, out float d, out Vector3 pt, out Button b))
                {
                    bestDist = d; bestHit = pt; bestBtn = b;
                }
            }

            return bestBtn != null;
        }

        private bool TryRaycastSingleCanvas(Canvas canvas, Ray ray, float maxDist, out float dist, out Vector3 hitPt, out Button hitBtn)
        {
            dist = maxDist;
            hitPt = Vector3.zero;
            hitBtn = null;
            if (canvas == null || !canvas.gameObject.activeInHierarchy || canvas.renderMode != RenderMode.WorldSpace)
                return false;

            Plane p = new Plane(canvas.transform.forward, canvas.transform.position);
            if (!p.Raycast(ray, out float d) || d < 0.04f || d > maxDist) return false;

            Vector3 pt = ray.GetPoint(d);
            Transform root = canvas.transform;
            if (_hudAdapter != null && canvas == _hudAdapter.HudCanvas && _hudAdapter.ActiveDialog != null)
                root = _hudAdapter.ActiveDialog;
            root.GetComponentsInChildren(false, _buttons);
            for (int i = _buttons.Count - 1; i >= 0; i--)
            {
                Button btn = _buttons[i];
                if (btn == null || !btn.gameObject.activeInHierarchy) continue;
                RectTransform rt = btn.GetComponent<RectTransform>();
                if (rt == null) continue;
                Vector3 local = rt.InverseTransformPoint(pt);
                if (rt.rect.Contains(new Vector2(local.x, local.y)))
                {
                    dist = d; hitPt = pt; hitBtn = btn;
                    return true;
                }
            }
            return false;
        }

        private void Update3DTarget(Ray ray)
        {
            if (!Physics.Raycast(ray, out RaycastHit hit, rayLength))
            {
                ClearAll3DHover();
                _classroomProps?.EndChalkStroke();
                HideLaser();
                rig.RightHandModel?.SetPose(rig.GripHeld ? VRHandPose.Grab : VRHandPose.Relaxed);
                _wristNotebook?.ShowContextualTooltip(Vector3.zero, string.Empty);
                return;
            }

            string interactKey = _onboarding != null ? _onboarding.GetDeviceHint("interact") : "Click trái";
            string grabKey = _onboarding != null ? _onboarding.GetDeviceHint("grab") : "Giữ G";

            // 1. Check interactive classroom props (switches, books, fan, blinds, blackboard...)
            VRPropInteractable prop = hit.collider.GetComponentInParent<VRPropInteractable>();
            VRPhysicsGrabbable phys = hit.collider.GetComponentInParent<VRPhysicsGrabbable>();

            if (prop != null)
            {
                SetHoveredProp(prop);
                rig.RightHandModel?.SetPose(VRHandPose.Point);
                ShowLaser(ray.origin, hit.point, new Color(0.28f, 0.92f, 0.72f));

                string extraGrab = phys != null ? $"  ·  [{grabKey}] Nhấc" : string.Empty;
                _wristNotebook?.ShowContextualTooltip(hit.point, $"{prop.DisplayName}\n[{interactKey}] {StripBracket(prop.ActionHint)}{extraGrab}");

                if (phys != null && rig.GripDown)
                {
                    VRInteractiveBook openBook = phys.GetComponent<VRInteractiveBook>();
                    if (openBook != null && openBook.IsOpen) openBook.CloseBook();
                    BeginGrabPhysics(phys, ray, hit.distance);
                    return;
                }

                bool continuousDraw = prop.PropKind == ClassroomPropKind.BlackboardDrawSurface && rig.TriggerHeld;
                if (!continuousDraw) _classroomProps?.EndChalkStroke();
                if (continuousDraw || rig.TriggerDown || rig.PrimaryADown)
                {
                    if (_classroomProps != null && _classroomProps.InteractWithProp(prop, hit))
                    {
                        _onboarding?.NotifyPropUsed(prop.PropKind);
                    }
                }
                return;
            }
            _classroomProps?.EndChalkStroke();

            // 2. Check lab bench equipment
            InteractableObject labObj = hit.collider.GetComponentInParent<InteractableObject>();
            if (labObj != null)
            {
                SetHoveredLab(labObj);
                rig.RightHandModel?.SetPose(VRHandPose.Point);
                ShowLaser(ray.origin, hit.point, new Color(0.24f, 0.95f, 0.54f));

                if (_classroomProps != null && !_classroomProps.IsBenchUnlocked)
                {
                    _wristNotebook?.ShowContextualTooltip(hit.point, $"Bàn thí nghiệm Bài 25\n[{interactKey}] Mở tấm phủ để bắt đầu tiết học");
                    if (rig.TriggerDown || rig.PrimaryADown)
                    {
                        _classroomProps.StartFocusedClass();
                    }
                    return;
                }

                string hint = labObj.DeviceKind switch
                {
                    LabDeviceKind.Rheostat => $"Biến trở · Giữ {interactKey} và kéo ngang",
                    LabDeviceKind.ReportSheet => $"Phiếu kết quả · {interactKey} để mở",
                    LabDeviceKind.Battery => $"Pin · {interactKey} để chọn · {grabKey} để nhấc",
                    LabDeviceKind.Switch => $"Công tắc K · {interactKey} để đóng hoặc mở",
                    _ when labObj.CanHoldWithMouse => grabKey + " để nhấc dụng cụ",
                    _ => labObj.PromptText
                };
                _wristNotebook?.ShowContextualTooltip(hit.point, hint);
                HandleLabActions(labObj, ray, hit.point);
                return;
            }

            // 3. Check physics-grabbable furniture & props (chairs, desks, books, flasks, trash bin...)
            if (phys != null)
            {
                SetHoveredPhys(phys);
                rig.RightHandModel?.SetPose(VRHandPose.Point);
                ShowLaser(ray.origin, hit.point, new Color(0.42f, 0.80f, 1.0f));
                string wLabel = phys.WeightClass == GrabWeightClass.Heavy ? "rất nặng" :
                                (phys.WeightClass == GrabWeightClass.Medium ? "nặng vừa" : "nhẹ");
                _wristNotebook?.ShowContextualTooltip(hit.point, $"{phys.DisplayName} ({wLabel})\n[{grabKey}] Nhấc / Kéo thả");

                if (rig.GripDown)
                {
                    BeginGrabPhysics(phys, ray, hit.distance);
                }
                return;
            }

            ClearAll3DHover();
            HideLaser();
            rig.RightHandModel?.SetPose(rig.GripHeld ? VRHandPose.Grab : VRHandPose.Relaxed);
            _wristNotebook?.ShowContextualTooltip(Vector3.zero, string.Empty);
        }

        private void BeginGrabPhysics(VRPhysicsGrabbable target, Ray ray, float hitDist)
        {
            ClearAll3DHover();
            _heldPhys = target;
            _heldPhysDistance = target.WeightClass == GrabWeightClass.Heavy
                ? Mathf.Clamp(hitDist, 1.15f, 2.0f)
                : Mathf.Clamp(hitDist, 0.65f, 1.55f);
            Vector3 tgt = ray.GetPoint(_heldPhysDistance);
            _lastPhysTargetPos = tgt;
            target.BeginGrab(tgt, transform.rotation);
            _onboarding?.NotifyPhysicsGrabUsed();
        }

        private void UpdateHeldPhysicsObject(Ray ray)
        {
            Vector3 tgt = ray.GetPoint(_heldPhysDistance);
            Vector3 handVel = Time.deltaTime > 0.0001f ? (tgt - _lastPhysTargetPos) / Time.deltaTime : Vector3.zero;
            _lastPhysTargetPos = tgt;

            _heldPhys.UpdateGrabTarget(tgt, transform.rotation);
            ShowLaser(ray.origin, _heldPhys.transform.position, new Color(0.42f, 0.80f, 1.0f));

            if (rig.GripUp || !rig.GripHeld)
            {
                _heldPhys.EndGrab(handVel);
                _heldPhys = null;
                HideLaser();
            }
        }

        private void UpdateResistance(Ray ray)
        {
            if (!rig.TriggerHeld || labBench == null)
            {
                _dragControl = null;
                return;
            }
            if (!_dragPlane.Raycast(ray, out float distance) || distance > rayLength) return;
            Vector3 point = ray.GetPoint(distance);
            float delta = _dragControl.InverseTransformPoint(point).x - _dragStartX;
            decimal next = ResistanceAfterDrag(_dragStartOhms, delta);
            if (next != labBench.RheostatOhms) labBench.SetRheostat(next);
            ShowLaser(ray.origin, point, Color.cyan);
            _wristNotebook?.ShowContextualTooltip(point, $"Biến trở · {LessonFormat.Ohms(next)} Ω");
        }

        public static decimal ResistanceAfterDrag(decimal initial, float localDelta)
            => CircuitMath.RoundSetting(initial + (decimal)localDelta * CircuitMath.MaxRheostatOhms / 0.18m,
                CircuitMath.MaxRheostatOhms);

        private void HandleLabActions(InteractableObject target, Ray ray, Vector3 hitPoint)
        {
            if (rig.SecondaryBDown && (target.DeviceKind == LabDeviceKind.Ammeter || target.DeviceKind == LabDeviceKind.Voltmeter))
            {
                if (labBench != null && labBench.IsSwitchClosed && labBench.IsInstalled(target))
                    _wristNotebook?.ShowToast("Công tắc K đang đóng. Mở K trước khi xoay cực.");
                else
                {
                    target.TogglePolarity();
                    labBench?.RefreshCircuit();
                    _wristNotebook?.ShowToast(target.IsReversedPolarity ? "Cực NGƯỢC (− / +)." : "Cực ĐÚNG (+ / −).");
                }
                return;
            }

            if (target.DeviceKind == LabDeviceKind.Rheostat && rig.TriggerDown && labBench != null)
            {
                _dragControl = target.transform;
                _dragPlane = new Plane(-ray.direction, hitPoint);
                _dragStartX = _dragControl.InverseTransformPoint(hitPoint).x;
                _dragStartOhms = labBench.RheostatOhms;
                return;
            }

            if (rig.PrimaryADown || (rig.TriggerDown && (!target.CanHoldWithMouse || target.DeviceKind == LabDeviceKind.Battery)))
            {
                if (target.DeviceKind == LabDeviceKind.Switch) labBench?.ToggleSwitch();
                else if (target.DeviceKind == LabDeviceKind.Battery)
                {
                    if (labBench != null && !labBench.TrySelectBattery(target, out string fb))
                        _wristNotebook?.ShowToast(fb);
                }
                else if (target.DeviceKind == LabDeviceKind.ReportSheet)
                {
                    _hudAdapter?.OpenReport(rig.RigCamera != null ? rig.RigCamera.transform : transform);
                }
                else if (target.DeviceKind == LabDeviceKind.Blackboard)
                {
                    _hudAdapter?.ToggleOrRecenter(rig.RigCamera != null ? rig.RigCamera.transform : transform);
                }
                return;
            }

            if (rig.GripDown && target.CanHoldWithMouse) BeginHoldLab(target, ray);
        }

        private void BeginHoldLab(InteractableObject target, Ray ray)
        {
            if (labBench != null && !labBench.TryTakeEquipment(target))
            {
                _wristNotebook?.ShowToast("Mở công tắc K trước khi nhấc dụng cụ.");
                return;
            }

            ClearAll3DHover();
            _heldLab = target;
            _heldLabColliders = target.GetComponentsInChildren<Collider>();
            _heldLabBounds = _heldLabColliders[0].bounds;
            foreach (Renderer r in target.GetComponentsInChildren<Renderer>()) _heldLabBounds.Encapsulate(r.bounds);
            _heldLabBounds.center -= target.transform.position;
            for (int i = 0; i < _heldLabColliders.Length; i++) _heldLabColliders[i].enabled = false;

            _heldDistance = Mathf.Clamp(Vector3.Distance(ray.origin, target.transform.position), 0.55f, 1.35f);
            _wristNotebook?.ShowToast("Đưa tới khe lắp và nhả ra để đặt · Bấm [R / B] xoay cực.");
        }

        private void UpdateHeldLabObject(Ray ray)
        {
            float limit = _heldDistance;
            int count = Physics.BoxCastNonAlloc(ray.origin, _heldLabBounds.extents + Vector3.one * 0.015f,
                ray.direction, _holdHits, Quaternion.identity, _heldDistance,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                if (!_holdHits[i].collider.transform.IsChildOf(transform))
                    limit = Mathf.Min(limit, _holdHits[i].distance);
            }

            Vector3 targetPos = ray.GetPoint(limit);
            _heldLab.transform.position = targetPos - _heldLabBounds.center;
            ShowLaser(ray.origin, targetPos, new Color(0.28f, 0.95f, 0.56f));

            if (rig.SecondaryBDown && (_heldLab.DeviceKind == LabDeviceKind.Ammeter || _heldLab.DeviceKind == LabDeviceKind.Voltmeter))
            {
                _heldLab.TogglePolarity();
                _wristNotebook?.ShowToast(_heldLab.IsReversedPolarity ? "Cực NGƯỢC (− / +)" : "Cực ĐÚNG (+ / −)");
            }

            if (rig.GripUp || !rig.GripHeld) ReleaseHeldLabObject(ray);
        }

        private void ReleaseHeldLabObject(Ray ray)
        {
            InteractableObject obj = _heldLab;
            _heldLab = null;

            bool onTable = Physics.Raycast(ray, out RaycastHit hit, rayLength) &&
                           tableSurfaceTransform != null && hit.collider.transform == tableSurfaceTransform;

            if (_heldLabColliders != null)
            {
                for (int i = 0; i < _heldLabColliders.Length; i++)
                {
                    if (_heldLabColliders[i] != null) _heldLabColliders[i].enabled = true;
                }
                _heldLabColliders = null;
            }

            if (labBench != null)
            {
                if (labBench.TryPlaceEquipment(obj, ray, rayLength, snapRadius, out string fb)) return;
                if (fb != null) { obj.ReturnHome(); _wristNotebook?.ShowToast(fb); return; }
            }

            if (onTable)
                obj.transform.SetPositionAndRotation(new Vector3(hit.point.x, obj.HomePosition.y, hit.point.z), obj.HomeRotation);
            else
                obj.ReturnHome();
        }

        private static string StripBracket(string hint)
        {
            if (string.IsNullOrEmpty(hint)) return string.Empty;
            int idx = hint.IndexOf(']');
            return idx >= 0 && idx + 1 < hint.Length ? hint.Substring(idx + 1).Trim() : hint;
        }

        private void SetHoveredProp(VRPropInteractable prop)
        {
            if (_hoveredLab != null) { _hoveredLab.SetHighlighted(false); _hoveredLab = null; }
            if (_hoveredPhys != null) { _hoveredPhys.SetHighlighted(false); _hoveredPhys = null; }
            if (_hoveredProp == prop) return;
            _hoveredProp?.SetHighlighted(false);
            _hoveredProp = prop;
            _hoveredProp?.SetHighlighted(true);
        }

        private void SetHoveredLab(InteractableObject labObj)
        {
            if (_hoveredProp != null) { _hoveredProp.SetHighlighted(false); _hoveredProp = null; }
            if (_hoveredPhys != null) { _hoveredPhys.SetHighlighted(false); _hoveredPhys = null; }
            if (_hoveredLab == labObj) return;
            _hoveredLab?.SetHighlighted(false);
            _hoveredLab = labObj;
            if (_hoveredLab != null)
            {
                _hoveredLab.SetHighlighted(true);
            }
        }

        private void SetHoveredPhys(VRPhysicsGrabbable phys)
        {
            if (_hoveredProp != null) { _hoveredProp.SetHighlighted(false); _hoveredProp = null; }
            if (_hoveredLab != null) { _hoveredLab.SetHighlighted(false); _hoveredLab = null; }
            if (_hoveredPhys == phys) return;
            _hoveredPhys?.SetHighlighted(false);
            _hoveredPhys = phys;
            _hoveredPhys?.SetHighlighted(true);
        }

        private void ClearAll3DHover()
        {
            if (_hoveredLab != null) { _hoveredLab.SetHighlighted(false); _hoveredLab = null; }
            if (_hoveredProp != null) { _hoveredProp.SetHighlighted(false); _hoveredProp = null; }
            if (_hoveredPhys != null) { _hoveredPhys.SetHighlighted(false); _hoveredPhys = null; }
        }
    }
}
