using Bai25.Interaction;
using Bai25.Lab;
using Bai25.UI;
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
        private InteractableObject _held;
        private Collider[] _heldColliders;
        private Bounds _heldBounds;
        private float _heldDistance = 0.85f;
        private readonly RaycastHit[] _holdHits = new RaycastHit[24];
        private readonly Vector3[] _uiCorners = new Vector3[4];

        private QuestWorldHudAdapter _hudAdapter;
        private VRClassroomProps _classroomProps;
        private VRWristNotebook _wristNotebook;

        public void Configure(QuestVRRig vrRig, LabBenchController bench, Transform tableSurface)
        {
            rig = vrRig;
            labBench = bench;
            tableSurfaceTransform = tableSurface;
        }

        private void Start()
        {
            if (rig == null) rig = GetComponent<QuestVRRig>();
            if (labBench == null) labBench = FindFirstObjectByType<LabBenchController>();
            _hudAdapter = FindFirstObjectByType<QuestWorldHudAdapter>();

            _classroomProps = FindFirstObjectByType<VRClassroomProps>();
            if (_classroomProps == null)
            {
                _classroomProps = gameObject.AddComponent<VRClassroomProps>();
            }

            _wristNotebook = FindFirstObjectByType<VRWristNotebook>();
            if (_wristNotebook == null)
            {
                _wristNotebook = gameObject.AddComponent<VRWristNotebook>();
                _wristNotebook.Initialize(rig, _classroomProps, _hudAdapter, labBench);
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

            if (rig.MenuDown && _hudAdapter != null)
            {
                _hudAdapter.ToggleOrRecenter(rig.RigCamera != null ? rig.RigCamera.transform : transform);
            }

            Vector3 origin = rig.RightHandTransform.TransformPoint(new Vector3(0f, 0.004f, 0.095f));
            Ray ray = new Ray(origin, rig.RightHandTransform.forward);

            if (_held != null)
            {
                rig.RightHandModel?.SetPose(VRHandPose.Grab);
                UpdateHeldObject(ray);
                return;
            }

            if (TryRaycastAllWorldUi(ray, out Vector3 uiHit, out Button uiBtn))
            {
                ClearAll3DHover();
                rig.RightHandModel?.SetPose(VRHandPose.Point);
                ShowLaser(origin, uiHit, new Color(1.0f, 0.86f, 0.24f));
                _wristNotebook?.ShowContextualTooltip(Vector3.zero, string.Empty);

                if (rig.TriggerDown && uiBtn != null && uiBtn.interactable)
                {
                    uiBtn.onClick.Invoke();
                }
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
            _laser.startWidth = 0.004f;
            _laser.endWidth = 0.002f;
            _laser.useWorldSpace = true;
            Shader unlit = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Sprites/Default");
            _laserMat = new Material(unlit) { color = new Color(0.28f, 0.92f, 0.72f) };
            _laser.material = _laserMat;
            _laser.enabled = false;

            var dotGo = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            dotGo.name = "VRLaserDot";
            dotGo.transform.SetParent(transform, false);
            dotGo.transform.localScale = Vector3.one * 0.018f;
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
            Button[] buttons = canvas.GetComponentsInChildren<Button>(false);
            for (int i = buttons.Length - 1; i >= 0; i--)
            {
                Button btn = buttons[i];
                if (btn == null || !btn.gameObject.activeInHierarchy) continue;
                RectTransform rt = btn.GetComponent<RectTransform>();
                if (rt == null) continue;
                rt.GetWorldCorners(_uiCorners);
                Vector3 local = rt.InverseTransformPoint(pt);
                if (rt.rect.Contains(new Vector2(local.x, local.y)))
                {
                    dist = d;
                    hitPt = pt;
                    hitBtn = btn;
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
                HideLaser();
                rig.RightHandModel?.SetPose(rig.GripHeld ? VRHandPose.Grab : VRHandPose.Relaxed);
                _wristNotebook?.ShowContextualTooltip(Vector3.zero, string.Empty);
                return;
            }

            // 1. Check 10 interactive classroom side props
            VRPropInteractable prop = hit.collider.GetComponentInParent<VRPropInteractable>();
            if (prop != null)
            {
                SetHoveredProp(prop);
                rig.RightHandModel?.SetPose(VRHandPose.Point);
                ShowLaser(ray.origin, hit.point, new Color(0.28f, 0.92f, 0.72f));
                _wristNotebook?.ShowContextualTooltip(hit.point, $"{prop.DisplayName}\n{prop.ActionHint}");

                bool continuousDraw = prop.PropKind == ClassroomPropKind.BlackboardDrawSurface && rig.TriggerHeld;
                if (continuousDraw || rig.TriggerDown || rig.PrimaryADown)
                {
                    _classroomProps?.InteractWithProp(prop, hit);
                }
                return;
            }

            // 2. Check lab bench equipment
            InteractableObject labObj = hit.collider.GetComponentInParent<InteractableObject>();
            if (labObj != null)
            {
                SetHoveredLab(labObj);
                rig.RightHandModel?.SetPose(VRHandPose.Point);
                ShowLaser(ray.origin, hit.point, new Color(0.24f, 0.95f, 0.54f));

                if (_classroomProps != null && !_classroomProps.IsBenchUnlocked)
                {
                    _wristNotebook?.ShowContextualTooltip(hit.point, "Bàn thí nghiệm đang phủ bạt\nBấm chuông vàng trên tường để vào tiết!");
                    if (rig.TriggerDown || rig.PrimaryADown || rig.GripDown)
                    {
                        _wristNotebook?.ShowToast("Đang trong giờ ra chơi — hãy bấm Chuông vàng trên tường (hoặc nút Vào tiết trên cổ tay) để bắt đầu!");
                    }
                    return;
                }

                _wristNotebook?.ShowContextualTooltip(hit.point, labObj.PromptText);
                HandleLabActions(labObj, ray);
                return;
            }

            // Hitting floor/wall/furniture — hide laser cleanly
            ClearAll3DHover();
            HideLaser();
            rig.RightHandModel?.SetPose(rig.GripHeld ? VRHandPose.Grab : VRHandPose.Relaxed);
            _wristNotebook?.ShowContextualTooltip(Vector3.zero, string.Empty);
        }

        private void HandleLabActions(InteractableObject target, Ray ray)
        {
            if (rig.SecondaryBDown && (target.DeviceKind == LabDeviceKind.Ammeter || target.DeviceKind == LabDeviceKind.Voltmeter))
            {
                if (labBench != null && labBench.IsSwitchClosed && labBench.IsInstalled(target))
                {
                    _wristNotebook?.ShowToast("Công tắc K đang đóng. Mở K [A/E] trước khi xoay cực.");
                }
                else
                {
                    target.TogglePolarity();
                    labBench?.RefreshCircuit();
                    _wristNotebook?.ShowToast(target.IsReversedPolarity ? "Cực NGƯỢC (− / +)." : "Cực ĐÚNG (+ / −).");
                }
                return;
            }

            if (rig.PrimaryADown || (rig.TriggerDown && !target.CanHoldWithMouse))
            {
                if (target.DeviceKind == LabDeviceKind.Switch)
                {
                    labBench?.ToggleSwitch();
                }
                else if (target.DeviceKind == LabDeviceKind.Battery)
                {
                    if (labBench != null && !labBench.TrySelectBattery(target, out string fb))
                        _wristNotebook?.ShowToast(fb);
                }
                else if (target.DeviceKind == LabDeviceKind.Blackboard)
                {
                    _hudAdapter?.ToggleOrRecenter(rig.RigCamera != null ? rig.RigCamera.transform : transform);
                }
                return;
            }

            if (rig.GripDown && target.CanHoldWithMouse)
            {
                BeginHold(target, ray);
            }
        }

        private void BeginHold(InteractableObject target, Ray ray)
        {
            if (labBench != null && !labBench.TryTakeEquipment(target))
            {
                _wristNotebook?.ShowToast("Mở công tắc K [A/E] trước khi nhấc dụng cụ.");
                return;
            }

            ClearAll3DHover();
            _held = target;
            _heldColliders = target.GetComponentsInChildren<Collider>();
            _heldBounds = _heldColliders[0].bounds;
            foreach (Renderer r in target.GetComponentsInChildren<Renderer>()) _heldBounds.Encapsulate(r.bounds);
            _heldBounds.center -= target.transform.position;
            for (int i = 0; i < _heldColliders.Length; i++) _heldColliders[i].enabled = false;

            _heldDistance = Mathf.Clamp(Vector3.Distance(ray.origin, target.transform.position), 0.55f, 1.35f);
            _wristNotebook?.ShowToast("Đưa tới khe lắp và nhả Grip [G] để đặt · Bấm [B/R] xoay cực.");
        }

        private void UpdateHeldObject(Ray ray)
        {
            float limit = _heldDistance;
            int count = Physics.BoxCastNonAlloc(ray.origin, _heldBounds.extents + Vector3.one * 0.015f,
                ray.direction, _holdHits, Quaternion.identity, _heldDistance,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                if (!_holdHits[i].collider.transform.IsChildOf(transform))
                    limit = Mathf.Min(limit, _holdHits[i].distance);
            }

            Vector3 targetPos = ray.GetPoint(limit);
            _held.transform.position = targetPos - _heldBounds.center;
            ShowLaser(ray.origin, targetPos, new Color(0.28f, 0.95f, 0.56f));

            if (rig.SecondaryBDown && (_held.DeviceKind == LabDeviceKind.Ammeter || _held.DeviceKind == LabDeviceKind.Voltmeter))
            {
                _held.TogglePolarity();
                _wristNotebook?.ShowToast(_held.IsReversedPolarity ? "Cực NGƯỢC (− / +)" : "Cực ĐÚNG (+ / −)");
            }

            if (rig.GripUp || !rig.GripHeld)
            {
                ReleaseHeldObject(ray);
            }
        }

        private void ReleaseHeldObject(Ray ray)
        {
            InteractableObject obj = _held;
            _held = null;

            bool onTable = Physics.Raycast(ray, out RaycastHit hit, rayLength) &&
                           tableSurfaceTransform != null && hit.collider.transform == tableSurfaceTransform;

            if (_heldColliders != null)
            {
                for (int i = 0; i < _heldColliders.Length; i++)
                {
                    if (_heldColliders[i] != null) _heldColliders[i].enabled = true;
                }
                _heldColliders = null;
            }

            if (labBench != null)
            {
                if (labBench.TryPlaceEquipment(obj, ray, rayLength, snapRadius, out string fb)) return;
                if (fb != null)
                {
                    obj.ReturnHome();
                    _wristNotebook?.ShowToast(fb);
                    return;
                }
            }

            if (onTable)
                obj.transform.SetPositionAndRotation(new Vector3(hit.point.x, obj.HomePosition.y, hit.point.z), obj.HomeRotation);
            else
                obj.ReturnHome();
        }

        private void SetHoveredProp(VRPropInteractable prop)
        {
            if (_hoveredLab != null) { _hoveredLab.SetHighlighted(false); _hoveredLab = null; }
            if (_hoveredProp == prop) return;
            if (_hoveredProp != null) _hoveredProp.SetHighlighted(false);
            _hoveredProp = prop;
            _hoveredProp?.SetHighlighted(true);
        }

        private void SetHoveredLab(InteractableObject labObj)
        {
            if (_hoveredProp != null) { _hoveredProp.SetHighlighted(false); _hoveredProp = null; }
            if (_hoveredLab == labObj) return;
            if (_hoveredLab != null) _hoveredLab.SetHighlighted(false);
            _hoveredLab = labObj;
            if (_hoveredLab != null)
            {
                _hoveredLab.SetHighlighted(true);
                if (_classroomProps == null || _classroomProps.IsBenchUnlocked)
                {
                    labBench?.Lesson?.MarkEquipmentInspected(_hoveredLab.DeviceKind);
                }
            }
        }

        private void ClearAll3DHover()
        {
            if (_hoveredLab != null) { _hoveredLab.SetHighlighted(false); _hoveredLab = null; }
            if (_hoveredProp != null) { _hoveredProp.SetHighlighted(false); _hoveredProp = null; }
        }
    }
}
