using UnityEngine;

namespace Bai25.VR
{
    public enum GrabWeightClass
    {
        Light,   // Books, eraser, cups, flasks (0.4 - 0.8 kg)
        Medium,  // Chairs, trash bin, globe (3.0 - 5.0 kg)
        Heavy    // Student desks (12 - 16 kg)
    }

    [RequireComponent(typeof(Rigidbody))]
    public sealed class VRPhysicsGrabbable : MonoBehaviour
    {
        [SerializeField] private string displayName = "Đồ vật";
        [SerializeField] private GrabWeightClass weightClass = GrabWeightClass.Medium;
        [SerializeField] private bool keepUprightWhenHeld = true;

        private Rigidbody _rb;
        private Collider[] _colliders;
        private CharacterController _playerCc;
        private Renderer[] _renderers;
        private Color[] _origEmissions;
        private bool _highlighted;
        private bool _isHeld;
        private Vector3 _holdTargetPos;
        private Quaternion _holdTargetRot;
        private Vector3 _homePos;
        private Quaternion _homeRot;
        private float _lastThudTime;

        private static AudioClip _sharedThudClip;
        private AudioSource _thudSource;

        public string DisplayName => displayName;
        public GrabWeightClass WeightClass => weightClass;
        public bool IsHeld => _isHeld;
        private float _holdDistance;

        public void Configure(string title, GrabWeightClass weight, float massKg, bool upright = true)
        {
            displayName = title;
            weightClass = weight;
            keepUprightWhenHeld = upright;

            Rigidbody rb = GetComponent<Rigidbody>();
            if (rb == null) rb = gameObject.AddComponent<Rigidbody>();
            rb.mass = massKg;
            rb.linearDamping = weight == GrabWeightClass.Heavy ? 3.5f : (weight == GrabWeightClass.Medium ? 1.4f : 0.6f);
            rb.angularDamping = weight == GrabWeightClass.Heavy ? 4.5f : 2.2f;
            rb.interpolation = RigidbodyInterpolation.Interpolate;
            rb.collisionDetectionMode = CollisionDetectionMode.Continuous;
            if (weight == GrabWeightClass.Heavy)
            {
                // Desks can slide/rotate heavily without flipping upside down wildly
                rb.constraints = RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationZ;
            }
        }

        private void Awake()
        {
            _rb = GetComponent<Rigidbody>();
            _colliders = GetComponentsInChildren<Collider>(true);
            _homePos = transform.position;
            _homeRot = transform.rotation;
            CacheRenderers();

            _thudSource = gameObject.AddComponent<AudioSource>();
            _thudSource.playOnAwake = false;
            _thudSource.spatialBlend = 1f;
            _thudSource.minDistance = 0.8f;
            _thudSource.maxDistance = 8f;
            if (_sharedThudClip == null) _sharedThudClip = MakeThudClip();
        }

        public void BeginGrab(Ray ray, float hitDistance, Quaternion rotation)
        {
            _holdDistance = weightClass == GrabWeightClass.Heavy
                ? Mathf.Clamp(hitDistance, 1.15f, 2f)
                : Mathf.Clamp(hitDistance, .65f, 1.55f);
            if (TryGetComponent<VRInteractiveBook>(out var book)) book.FinishReading();
            BeginGrab(ray.GetPoint(_holdDistance), rotation);
        }

        public void FollowRay(Ray ray, Quaternion rotation, bool release)
        {
            Vector3 target = ray.GetPoint(_holdDistance);
            if (release)
            {
                EndGrab(Time.deltaTime > .0001f ? (target - _holdTargetPos) / Time.deltaTime : Vector3.zero);
                return;
            }
            UpdateGrabTarget(target, rotation);
        }

        private void BeginGrab(Vector3 targetPos, Quaternion targetRot)
        {
            if (_rb == null) return;
            if (_playerCc == null) _playerCc = FindAnyObjectByType<CharacterController>();
            SetIgnorePlayerCollision(true);
            _isHeld = true;
            _holdTargetPos = targetPos;
            _holdTargetRot = targetRot;
            _rb.useGravity = weightClass == GrabWeightClass.Heavy;
            _rb.WakeUp();
            SetHighlighted(false);
        }

        private void UpdateGrabTarget(Vector3 targetPos, Quaternion targetRot)
        {
            _holdTargetPos = targetPos;
            _holdTargetRot = targetRot;
        }

        public void EndGrab(Vector3 releaseVelocity)
        {
            if (_rb == null) return;
            _isHeld = false;
            _rb.useGravity = true;
            SetIgnorePlayerCollision(false);
            float throwScale = weightClass == GrabWeightClass.Light ? 0.9f : (weightClass == GrabWeightClass.Medium ? 0.45f : 0.15f);
            _rb.linearVelocity = Vector3.ClampMagnitude(releaseVelocity * throwScale, 5.5f);
        }

        private void SetIgnorePlayerCollision(bool ignore)
        {
            if (_playerCc == null || _colliders == null) return;
            for (int i = 0; i < _colliders.Length; i++)
            {
                if (_colliders[i] != null) Physics.IgnoreCollision(_colliders[i], _playerCc, ignore);
            }
        }

        private void FixedUpdate()
        {
            if (_rb == null || _rb.isKinematic) return;

            // Safety net in case an item somehow clips out of the 13x10.4m classroom
            if (transform.position.y < -1.0f)
            {
                _rb.linearVelocity = Vector3.zero;
                _rb.angularVelocity = Vector3.zero;
                transform.SetPositionAndRotation(_homePos + Vector3.up * 0.15f, _homeRot);
                return;
            }

            if (!_isHeld) return;

            // Spring-damper physics velocity proportional to weight -> genuine sense of mass!
            float gain = weightClass == GrabWeightClass.Light ? 14f : (weightClass == GrabWeightClass.Medium ? 7.5f : 3.6f);
            float maxSpeed = weightClass == GrabWeightClass.Light ? 7.0f : (weightClass == GrabWeightClass.Medium ? 3.4f : 1.7f);

            Vector3 desiredPos = _holdTargetPos;
            if (weightClass == GrabWeightClass.Heavy)
            {
                // Keep heavy desks sliding near floor height with slight lift effort
                desiredPos.y = Mathf.Clamp(desiredPos.y, 0.02f, 0.22f);
            }
            else
            {
                desiredPos.y = Mathf.Max(desiredPos.y, 0.18f);
            }

            Vector3 delta = desiredPos - _rb.position;
            Vector3 desiredVel = Vector3.ClampMagnitude(delta * gain, maxSpeed);
            _rb.linearVelocity = Vector3.Lerp(_rb.linearVelocity, desiredVel, Time.fixedDeltaTime * (gain * 1.2f));

            Quaternion targetRot = keepUprightWhenHeld
                ? Quaternion.Euler(0f, _holdTargetRot.eulerAngles.y, 0f)
                : _holdTargetRot;

            Quaternion rotDelta = targetRot * Quaternion.Inverse(_rb.rotation);
            rotDelta.ToAngleAxis(out float angle, out Vector3 axis);
            if (angle > 180f) angle -= 360f;
            if (Mathf.Abs(angle) > 0.5f && axis.sqrMagnitude > 0.001f)
            {
                float rotGain = weightClass == GrabWeightClass.Light ? 9f : (weightClass == GrabWeightClass.Medium ? 4.5f : 2.2f);
                Vector3 angVel = axis.normalized * (angle * Mathf.Deg2Rad * rotGain);
                _rb.angularVelocity = Vector3.ClampMagnitude(angVel, 5f);
            }
            else
            {
                _rb.angularVelocity *= 0.8f;
            }
        }

        private void OnCollisionEnter(Collision col)
        {
            if (Bai25.Audio.LabAudioFeedback.IsMuted) return;
            if (Time.unscaledTime - _lastThudTime < 0.14f) return;
            float speed = col.relativeVelocity.magnitude;
            if (speed < 0.7f || _thudSource == null || _sharedThudClip == null) return;

            _lastThudTime = Time.unscaledTime;
            _thudSource.pitch = weightClass == GrabWeightClass.Heavy ? 0.68f : (weightClass == GrabWeightClass.Medium ? 0.88f : 1.18f);
            _thudSource.PlayOneShot(_sharedThudClip, Mathf.Clamp01(speed * 0.22f) * 0.65f);
        }

        private void CacheRenderers()
        {
            _renderers = GetComponentsInChildren<Renderer>(true);
            _origEmissions = new Color[_renderers.Length];
            for (int i = 0; i < _renderers.Length; i++)
            {
                if (_renderers[i] != null && _renderers[i].sharedMaterial != null &&
                    _renderers[i].sharedMaterial.HasProperty("_EmissionColor"))
                {
                    _origEmissions[i] = _renderers[i].sharedMaterial.GetColor("_EmissionColor");
                }
            }
        }

        public void SetHighlighted(bool on)
        {
            if (_highlighted == on) return;
            _highlighted = on;
            if (_renderers == null || _renderers.Length == 0) CacheRenderers();

            for (int i = 0; i < _renderers.Length; i++)
            {
                Renderer r = _renderers[i];
                if (r == null || r.sharedMaterial == null || !r.sharedMaterial.HasProperty("_EmissionColor")) continue;
                if (on)
                {
                    r.material.SetColor("_EmissionColor", new Color(0.28f, 0.56f, 0.44f) * 0.42f);
                    r.material.EnableKeyword("_EMISSION");
                }
                else
                {
                    Color orig = i < _origEmissions.Length ? _origEmissions[i] : Color.black;
                    r.material.SetColor("_EmissionColor", orig);
                    if (orig.maxColorComponent <= 0.001f) r.material.DisableKeyword("_EMISSION");
                }
            }
        }

        private static AudioClip MakeThudClip()
        {
            const int sr = 22050;
            int n = sr / 6;
            var data = new float[n];
            var rng = new System.Random(17);
            float lp = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)sr;
                float env = Mathf.Exp(-t * 28f);
                float tone = Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(135f, 52f, t * 6f) * t);
                float noise = (float)(rng.NextDouble() * 2.0 - 1.0);
                lp = lp * 0.85f + noise * 0.15f;
                data[i] = (tone * 0.7f + lp * 0.5f) * env * 0.55f;
            }
            AudioClip clip = AudioClip.Create("Sfx_PhysicsThud", n, 1, sr, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
