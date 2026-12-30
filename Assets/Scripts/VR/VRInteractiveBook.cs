using UnityEngine;

namespace Bai25.VR
{
    public sealed class VRInteractiveBook : MonoBehaviour
    {
        [SerializeField] private string bookTitle = "SGK KHTN 8 – Bài 25";
        [SerializeField] private Transform leftCoverPivot;
        [SerializeField] private Transform rightCoverPivot;

        private Vector3 _homePos;
        private Quaternion _homeRot;
        private bool _isOpen;
        private float _openProgress;
        private Transform _readerCam;
        private Rigidbody _rb;
        private RigidbodyInterpolation _interpolation;
        private Collider _bookCol;
        private BoxCollider _boxCol;
        private Vector3 _closedColCenter;
        private Vector3 _closedColSize;
        private CharacterController _playerCc;
        private bool _dropInPlaceOnClose;

        public string BookTitle => bookTitle;
        public bool IsOpen => _isOpen;

        public void Configure(string title, Transform leftPivot, Transform rightPivot)
        {
            bookTitle = title;
            leftCoverPivot = leftPivot;
            rightCoverPivot = rightPivot;
        }

        private void Awake()
        {
            _homePos = transform.position;
            _homeRot = transform.rotation;
            _rb = GetComponent<Rigidbody>();
            if (_rb != null) _interpolation = _rb.interpolation;
            _bookCol = GetComponent<Collider>();
            _boxCol = _bookCol as BoxCollider;
            if (_boxCol != null)
            {
                _closedColCenter = _boxCol.center;
                _closedColSize = _boxCol.size;
            }
        }

        public bool ToggleRead(Transform cameraTransform)
        {
            if (_isOpen)
            {
                CloseBook();
                return false;
            }

            _readerCam = cameraTransform;
            if (_playerCc == null) _playerCc = FindAnyObjectByType<CharacterController>();
            _isOpen = true;
            if (_openProgress <= 0f)
            {
                _homePos = transform.position;
                _homeRot = transform.rotation;
            }
            _dropInPlaceOnClose = false;
            SetPlayerCollisionIgnored(true);
            if (_boxCol != null)
            {
                _boxCol.center = new Vector3(0f, 0.015f, 0f);
                _boxCol.size = new Vector3(0.44f, 0.05f, 0.32f);
            }
            if (_rb != null && !_rb.isKinematic)
            {
                _rb.linearVelocity = Vector3.zero;
                _rb.angularVelocity = Vector3.zero;
                // The reading pose follows the camera in LateUpdate, outside the physics step.
                _rb.interpolation = RigidbodyInterpolation.None;
                _rb.isKinematic = true;
            }
            return true;
        }

        public void CloseBook()
        {
            if (!_isOpen) return;
            _isOpen = false;
            if (_openProgress <= 0f) FinishReading();
            _dropInPlaceOnClose = _readerCam != null && Vector3.Distance(_readerCam.position, _homePos) > 2.4f;
        }

        // LateUpdate runs AFTER player movement & camera look -> zero 1-frame jitter while walking!
        private void LateUpdate()
        {
            float target = _isOpen ? 1f : 0f;
            if (!_isOpen && _openProgress <= 0f) return;

            _openProgress = Mathf.MoveTowards(_openProgress, target, Time.deltaTime * 3.0f);
            float ease = Mathf.SmoothStep(0f, 1f, _openProgress);

            if (leftCoverPivot != null)
                leftCoverPivot.localRotation = Quaternion.Euler(0f, 0f, Mathf.Lerp(0f, 162f, ease));
            if (rightCoverPivot != null)
                rightCoverPivot.localRotation = Quaternion.Euler(0f, 0f, Mathf.Lerp(0f, 12f, ease));

            if (_readerCam != null)
            {
                // Comfortable reading distance (0.58 m forward, slightly down) so walking & looking feel effortless
                Vector3 readPos = _readerCam.position + _readerCam.forward * 0.58f - _readerCam.up * 0.11f;
                Quaternion readRot = Quaternion.LookRotation(_readerCam.up, -_readerCam.forward) * Quaternion.Euler(16f, 0f, 0f);

                if (_isOpen || !_dropInPlaceOnClose)
                {
                    transform.position = Vector3.Lerp(_homePos, readPos, ease);
                    transform.rotation = Quaternion.Slerp(_homeRot, readRot, ease);
                }
                else
                {
                    // Closing after carrying away: gently lower in front of player then release to gravity
                    transform.position = Vector3.Lerp(readPos - Vector3.up * 0.10f, readPos, ease);
                    transform.rotation = Quaternion.Slerp(Quaternion.Euler(0f, _readerCam.eulerAngles.y, 0f), readRot, ease);
                }
            }

            if (!_isOpen && _openProgress <= 0f)
            {
                if (!_dropInPlaceOnClose)
                {
                    transform.SetPositionAndRotation(_homePos, _homeRot);
                }
                FinishReading();
            }
        }

        // A grab interrupts the reading animation at its current position.
        internal void FinishReading()
        {
            if (_readerCam == null) return;
            _isOpen = false;
            _openProgress = 0f;
            _readerCam = null;
            if (leftCoverPivot != null) leftCoverPivot.localRotation = Quaternion.identity;
            if (rightCoverPivot != null) rightCoverPivot.localRotation = Quaternion.identity;
            if (_rb != null)
            {
                _rb.isKinematic = false;
                _rb.interpolation = _interpolation;
            }
            if (_boxCol != null)
            {
                _boxCol.center = _closedColCenter;
                _boxCol.size = _closedColSize;
            }
            SetPlayerCollisionIgnored(false);
        }

        private void SetPlayerCollisionIgnored(bool ignore)
        {
            if (_bookCol != null && _playerCc != null)
            {
                Physics.IgnoreCollision(_bookCol, _playerCc, ignore);
            }
        }
    }
}
