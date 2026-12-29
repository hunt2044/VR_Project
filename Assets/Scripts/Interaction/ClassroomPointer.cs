using System;
using Bai25.VR;
using UnityEngine;

namespace Bai25.Interaction
{
    // Web uses one mouse button for both a short click and a sustained grab.
    // Keep the original press target so looking away cannot activate another prop.
    internal sealed class ClassroomPointer
    {
        private readonly VRClassroomProps _room;
        private readonly Action _openGuide;
        private VRPropInteractable _prop;
        private VRPhysicsGrabbable _physics, _pressed, _held;
        private RaycastHit _hit;
        private float _pressTime, _distance;
        private bool _writing;

        public bool Busy => _pressed != null || _held != null || _writing;
        public string Prompt { get; private set; }

        public ClassroomPointer(VRClassroomProps room, Action openGuide)
        {
            _room = room;
            _openGuide = openGuide;
        }

        public bool Hover(RaycastHit hit)
        {
            if (_held != null) return true;
            _hit = hit;
            var prop = hit.collider != null ? hit.collider.GetComponentInParent<VRPropInteractable>() : null;
            var physics = hit.collider != null ? hit.collider.GetComponentInParent<VRPhysicsGrabbable>() : null;
            if (_prop == prop && _physics == physics) return prop != null || physics != null;

            ClearHover();
            _prop = prop;
            _physics = physics;
            if (_prop != null)
            {
                _prop.SetHighlighted(true);
                Prompt = _prop.PropKind == ClassroomPropKind.BlackboardDrawSurface
                    ? "Giữ chuột trái để viết phấn   ·   [E] Xem hướng dẫn"
                    : $"{_prop.DisplayName}   ·   Nhấp hoặc nhấn E để dùng" +
                      (_physics != null ? "   ·   Giữ để cầm" : "");
            }
            else if (_physics != null)
            {
                _physics.SetHighlighted(true);
                Prompt = $"{_physics.DisplayName}   ·   Giữ chuột trái để cầm";
            }
            return _prop != null || _physics != null;
        }

        public bool Handle(Ray ray, Quaternion rotation, bool use, bool down, bool held, bool up)
        {
            if (_held != null)
            {
                _held.FollowRay(ray, rotation, up || !held);
                if (up || !held)
                {
                    _held = null;
                    Prompt = null;
                }
                return true;
            }

            if (_prop != null && _prop.PropKind == ClassroomPropKind.BlackboardDrawSurface && _pressed == null)
            {
                if (use)
                {
                    EndStroke();
                    _openGuide();
                    return true;
                }
                if (down) _writing = true;
                if (_writing) _room.InteractWithProp(_prop, _hit);
                if (up || !held) EndStroke();
                return true;
            }

            if (_pressed == null)
            {
                if (_prop == null && _physics == null) return false;
                if (_prop != null && (use || (down && _physics == null)))
                {
                    _room.InteractWithProp(_prop, _hit);
                    return true;
                }
                if (!down || _physics == null) return true;
                _pressed = _physics;
                _pressTime = Time.unscaledTime;
                _distance = _hit.distance;
            }

            if (up || !held)
            {
                bool click = up && _pressed == _physics && _prop != null;
                _pressed = null;
                if (click) _room.InteractWithProp(_prop, _hit);
            }
            else if (Time.unscaledTime - _pressTime >= .25f)
            {
                _held = _pressed;
                _pressed = null;
                ClearHover();
                _held.BeginGrab(ray, _distance, rotation);
                Prompt = $"{_held.DisplayName}   ·   Thả chuột trái để đặt xuống";
            }
            return true;
        }

        private void EndStroke()
        {
            if (_writing) _room.EndChalkStroke();
            _writing = false;
        }

        private void ClearHover()
        {
            EndStroke();
            if (_prop != null) _prop.SetHighlighted(false);
            else if (_physics != null) _physics.SetHighlighted(false);
            _prop = null;
            _physics = null;
            Prompt = null;
        }

        public void Cancel()
        {
            ClearHover();
            if (_held != null) _held.EndGrab(Vector3.zero);
            _held = _pressed = null;
        }
    }
}
