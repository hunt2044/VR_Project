using UnityEngine;

namespace Bai25.VR
{
    public enum VRHandPose
    {
        Relaxed,
        Point,
        Grab
    }

    public sealed class VRHandModel : MonoBehaviour
    {
        private bool _isRight;
        private Transform _thumbRoot;
        private Transform _thumbTip;
        private Transform _indexBase;
        private Transform _indexTip;
        private readonly Transform[] _otherBases = new Transform[3];
        private readonly Transform[] _otherTips = new Transform[3];

        private VRHandPose _pose = VRHandPose.Relaxed;

        public void Build(bool isRight)
        {
            _isRight = isRight;
            float mirror = isRight ? 1f : -1f;

            Shader lit = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            Material skinMat = MakeMat(lit, new Color(0.93f, 0.75f, 0.62f), 0f, 0.32f);
            Material nailMat = MakeMat(lit, new Color(0.97f, 0.87f, 0.82f), 0f, 0.62f);
            Material cuffMat = MakeMat(lit, new Color(0.96f, 0.97f, 0.98f), 0f, 0.20f);
            Material sleeveMat = MakeMat(lit, new Color(0.13f, 0.20f, 0.33f), 0.05f, 0.24f);
            Material buttonMat = MakeMat(lit, new Color(0.84f, 0.68f, 0.28f), 0.85f, 0.75f);

            // Tailored school blazer sleeve + crisp white shirt cuff + wrist
            AddPart("Sleeve", transform, PrimitiveType.Cylinder,
                new Vector3(0f, -0.008f, -0.125f), Quaternion.Euler(90f, 0f, 0f),
                new Vector3(0.066f, 0.062f, 0.054f), sleeveMat);
            AddPart("CuffButton", transform, PrimitiveType.Sphere,
                new Vector3(0.032f * mirror, -0.008f, -0.082f), Quaternion.identity,
                new Vector3(0.008f, 0.008f, 0.008f), buttonMat);
            AddPart("ShirtCuff", transform, PrimitiveType.Cylinder,
                new Vector3(0f, -0.005f, -0.060f), Quaternion.Euler(90f, 0f, 0f),
                new Vector3(0.058f, 0.018f, 0.046f), cuffMat);
            AddPart("Wrist", transform, PrimitiveType.Capsule,
                new Vector3(0f, -0.003f, -0.036f), Quaternion.Euler(90f, 0f, 0f),
                new Vector3(0.050f, 0.022f, 0.036f), skinMat);

            // Sculpted rounded palm (core + side pads + knuckle arch)
            AddPart("PalmCore", transform, PrimitiveType.Sphere,
                new Vector3(0f, -0.002f, 0.008f), Quaternion.identity,
                new Vector3(0.082f, 0.028f, 0.088f), skinMat);
            AddPart("ThenarPad", transform, PrimitiveType.Sphere,
                new Vector3(-0.024f * mirror, -0.007f, -0.005f), Quaternion.identity,
                new Vector3(0.042f, 0.026f, 0.052f), skinMat);
            AddPart("HypothenarPad", transform, PrimitiveType.Sphere,
                new Vector3(0.027f * mirror, -0.005f, 0.006f), Quaternion.identity,
                new Vector3(0.030f, 0.024f, 0.062f), skinMat);
            AddPart("KnuckleBridge", transform, PrimitiveType.Capsule,
                new Vector3(0f, 0.001f, 0.046f), Quaternion.Euler(0f, 0f, 90f),
                new Vector3(0.023f, 0.039f, 0.023f), skinMat);

            // Articulated 2-joint thumb
            _thumbRoot = new GameObject("ThumbRoot").transform;
            _thumbRoot.SetParent(transform, false);
            _thumbRoot.localPosition = new Vector3(-0.038f * mirror, -0.005f, 0.006f);
            _thumbRoot.localRotation = Quaternion.Euler(10f, -34f * mirror, 18f * mirror);
            AddPart("ThumbJoint0", _thumbRoot, PrimitiveType.Sphere, Vector3.zero, Quaternion.identity, Vector3.one * 0.019f, skinMat);
            AddPart("ThumbProx", _thumbRoot, PrimitiveType.Capsule,
                new Vector3(0f, 0f, 0.017f), Quaternion.Euler(90f, 0f, 0f),
                new Vector3(0.017f, 0.018f, 0.017f), skinMat);

            _thumbTip = new GameObject("ThumbTip").transform;
            _thumbTip.SetParent(_thumbRoot, false);
            _thumbTip.localPosition = new Vector3(0f, 0f, 0.033f);
            AddPart("ThumbJoint1", _thumbTip, PrimitiveType.Sphere, Vector3.zero, Quaternion.identity, Vector3.one * 0.016f, skinMat);
            AddPart("ThumbDist", _thumbTip, PrimitiveType.Capsule,
                new Vector3(0f, 0f, 0.014f), Quaternion.Euler(90f, 0f, 0f),
                new Vector3(0.015f, 0.015f, 0.015f), skinMat);
            AddPart("ThumbNail", _thumbTip, PrimitiveType.Sphere,
                new Vector3(0f, 0.006f, 0.021f), Quaternion.identity,
                new Vector3(0.010f, 0.003f, 0.011f), nailMat);

            // Four articulated fingers with knuckle & PIP spheres + subtle fingernails
            float[] xOffsets = { -0.028f, -0.009f, 0.010f, 0.027f };
            float[] zOffsets = { 0.047f, 0.050f, 0.048f, 0.042f };
            float[] lengths = { 0.043f, 0.048f, 0.044f, 0.035f };
            float[] widths = { 0.0150f, 0.0154f, 0.0146f, 0.0128f };
            string[] names = { "Index", "Middle", "Ring", "Pinky" };

            for (int i = 0; i < 4; i++)
            {
                var basePivot = new GameObject($"{names[i]}Base").transform;
                basePivot.SetParent(transform, false);
                basePivot.localPosition = new Vector3(xOffsets[i] * mirror, 0.002f, zOffsets[i]);

                float w = widths[i];
                float proxLen = lengths[i] * 0.56f;
                AddPart($"{names[i]}Mcp", basePivot, PrimitiveType.Sphere, Vector3.zero, Quaternion.identity, Vector3.one * (w * 1.12f), skinMat);
                AddPart($"{names[i]}Prox", basePivot, PrimitiveType.Capsule,
                    new Vector3(0f, 0f, proxLen * 0.52f), Quaternion.Euler(90f, 0f, 0f),
                    new Vector3(w, proxLen * 0.60f, w), skinMat);

                var tipPivot = new GameObject($"{names[i]}Tip").transform;
                tipPivot.SetParent(basePivot, false);
                tipPivot.localPosition = new Vector3(0f, 0f, proxLen * 1.05f);

                float distLen = lengths[i] * 0.48f;
                AddPart($"{names[i]}Pip", tipPivot, PrimitiveType.Sphere, Vector3.zero, Quaternion.identity, Vector3.one * (w * 0.98f), skinMat);
                AddPart($"{names[i]}Dist", tipPivot, PrimitiveType.Capsule,
                    new Vector3(0f, 0f, distLen * 0.50f), Quaternion.Euler(90f, 0f, 0f),
                    new Vector3(w * 0.88f, distLen * 0.62f, w * 0.88f), skinMat);
                AddPart($"{names[i]}Nail", tipPivot, PrimitiveType.Sphere,
                    new Vector3(0f, w * 0.36f, distLen * 0.78f), Quaternion.identity,
                    new Vector3(w * 0.60f, 0.0025f, distLen * 0.38f), nailMat);

                if (i == 0)
                {
                    _indexBase = basePivot;
                    _indexTip = tipPivot;
                }
                else
                {
                    _otherBases[i - 1] = basePivot;
                    _otherTips[i - 1] = tipPivot;
                }
            }
        }

        public void SetPose(VRHandPose pose) => _pose = pose;

        private void Update()
        {
            if (_indexBase == null) return;

            float dt = Time.deltaTime * 14f;
            float mirror = _isRight ? 1f : -1f;

            float indexBaseCurl = _pose == VRHandPose.Point ? 3f : (_pose == VRHandPose.Grab ? 68f : 18f);
            float indexTipCurl = _pose == VRHandPose.Point ? 2f : (_pose == VRHandPose.Grab ? 62f : 16f);
            float otherBaseCurl = _pose == VRHandPose.Relaxed ? 24f : 74f;
            float otherTipCurl = _pose == VRHandPose.Relaxed ? 20f : 66f;

            _indexBase.localRotation = Quaternion.Slerp(_indexBase.localRotation, Quaternion.Euler(indexBaseCurl, 0f, 0f), dt);
            _indexTip.localRotation = Quaternion.Slerp(_indexTip.localRotation, Quaternion.Euler(indexTipCurl, 0f, 0f), dt);

            for (int i = 0; i < 3; i++)
            {
                if (_otherBases[i] != null)
                {
                    _otherBases[i].localRotation = Quaternion.Slerp(
                        _otherBases[i].localRotation, Quaternion.Euler(otherBaseCurl + i * 3f, 0f, 0f), dt);
                }
                if (_otherTips[i] != null)
                {
                    _otherTips[i].localRotation = Quaternion.Slerp(
                        _otherTips[i].localRotation, Quaternion.Euler(otherTipCurl, 0f, 0f), dt);
                }
            }

            if (_thumbRoot != null)
            {
                Quaternion targetThumb = _pose == VRHandPose.Grab
                    ? Quaternion.Euler(34f, -10f * mirror, 46f * mirror)
                    : _pose == VRHandPose.Point
                        ? Quaternion.Euler(20f, -20f * mirror, 30f * mirror)
                        : Quaternion.Euler(10f, -34f * mirror, 18f * mirror);
                _thumbRoot.localRotation = Quaternion.Slerp(_thumbRoot.localRotation, targetThumb, dt);
            }
            if (_thumbTip != null)
            {
                float thumbTipCurl = _pose == VRHandPose.Grab ? 36f : 12f;
                _thumbTip.localRotation = Quaternion.Slerp(_thumbTip.localRotation, Quaternion.Euler(thumbTipCurl, 0f, 0f), dt);
            }
        }

        private static Material MakeMat(Shader shader, Color col, float metallic, float smoothness)
        {
            var m = new Material(shader) { color = col };
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", col);
            if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", metallic);
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smoothness);
            return m;
        }

        private static void AddPart(string name, Transform parent, PrimitiveType type,
            Vector3 localPos, Quaternion localRot, Vector3 localScale, Material mat)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = localRot;
            go.transform.localScale = localScale;
            var col = go.GetComponent<Collider>();
            if (col != null) Destroy(col);
            var r = go.GetComponent<Renderer>();
            if (r != null)
            {
                r.sharedMaterial = mat;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
        }
    }
}
