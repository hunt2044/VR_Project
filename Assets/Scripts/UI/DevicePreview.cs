using System.Collections.Generic;
using Bai25.Interaction;
using Bai25.Lab;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Rendering.Universal;

namespace Bai25.UI
{
    // A second view of the real instrument keeps the needle, readout and moving parts in sync.
    internal sealed class DevicePreview
    {
        private const int DetailLayer = 30; // Unused in the lab. Only renderers move to this layer.
        private readonly Camera _world;
        private readonly Camera _detail;
        private readonly RenderTexture _model;
        private readonly RawImage _background;
        private readonly List<(GameObject part, int layer)> _layers = new();
        private RenderTexture _previous;
        private RenderTexture _blur;

        public DevicePreview(Camera world, RawImage background, RawImage model)
        {
            _world = world;
            _background = background;
            _model = new RenderTexture(768, 512, 24);
            model.texture = _model;
            _detail = new GameObject("Instrument camera").AddComponent<Camera>();
            // Keep the world-space viewpoint independent of canvas scaling and browser resizing.
            _detail.enabled = false;
            _detail.GetUniversalAdditionalCameraData().allowXRRendering = false;
            _detail.targetTexture = _model;
            _detail.orthographic = true;
            _detail.clearFlags = CameraClearFlags.SolidColor;
            _detail.backgroundColor = new Color32(30, 55, 75, 255);
            _detail.cullingMask = 1 << DetailLayer;
            _detail.useOcclusionCulling = false;
            _detail.nearClipPlane = 0.01f;
            _detail.farClipPlane = 2;

            // The XR camera must always render both eyes directly to the headset.
            if (_background == null) return;

            // URP needs a camera resolving to the display to composite overlay canvases.
            // The other two cameras render into the background and model textures.
            var screen = new GameObject("Inspector display").AddComponent<Camera>();
            screen.transform.SetParent(background.transform, false);
            screen.clearFlags = CameraClearFlags.SolidColor;
            screen.backgroundColor = InspectorLayout.Ink;
            screen.cullingMask = 0;
            screen.depth = world.depth + 1;
        }

        public void Show(InteractableObject device)
        {
            if (_background != null)
            {
                // Bilinear upsampling gives a soft backdrop for the desktop overlay.
                _previous = _world.targetTexture;
                _blur = RenderTexture.GetTemporary(Mathf.Max(1, Mathf.RoundToInt(_world.aspect * 76)), 76, 24);
                _blur.filterMode = FilterMode.Bilinear;
                _background.texture = _world.targetTexture = _blur;
            }

            Frame(device);
            _detail.enabled = true;
        }

        public void Frame(InteractableObject device)
        {
            float pitch = device.DeviceKind switch
            {
                LabDeviceKind.Lamp => 15,
                LabDeviceKind.Switch => 24,
                LabDeviceKind.Battery => 30,
                _ => 42
            };
            Quaternion view = Quaternion.Euler(pitch, -14, 0);
            Bounds frame = default;
            bool first = true;
            foreach (var renderer in device.GetComponentsInChildren<Renderer>())
            {
                if (!renderer.enabled) continue;
                var part = renderer.gameObject;
                if (part.layer != DetailLayer)
                {
                    _layers.Add((part, part.layer));
                    part.layer = DetailLayer;
                }
                if (first) frame = renderer.bounds;
                else frame.Encapsulate(renderer.bounds);
                first = false;
            }
            // Reserve the full arc so opening K in the inspector never crops the handle.
            if (device.DeviceKind == LabDeviceKind.Switch)
            {
                view = device.transform.rotation * Quaternion.Euler(22, -9, 0);
                frame.Encapsulate(device.transform.TransformPoint(0, 0.148f, 0));
            }
            _detail.transform.SetPositionAndRotation(frame.center - view * Vector3.forward, view);
            // Fit projected bounds, including the tilted meter faces.
            Vector3 e = frame.extents;
            float radius = 0.05f;
            for (int i = 0; i < 8; i++)
            {
                Vector3 p = Quaternion.Inverse(view) * new Vector3(
                    (i & 1) == 0 ? e.x : -e.x, (i & 2) == 0 ? e.y : -e.y, (i & 4) == 0 ? e.z : -e.z);
                radius = Mathf.Max(radius, Mathf.Max(Mathf.Abs(p.y), Mathf.Abs(p.x) / 1.5f));
            }
            _detail.orthographicSize = radius * 1.09f;
        }

        public void Hide()
        {
            if (_detail != null) _detail.enabled = false;
            foreach (var (part, layer) in _layers)
                if (part != null) part.layer = layer;
            _layers.Clear();
            if (_blur == null) return;
            if (_world != null) _world.targetTexture = _previous;
            if (_background != null) _background.texture = null;
            RenderTexture.ReleaseTemporary(_blur);
            _blur = null;
        }

        public void Dispose()
        {
            Hide();
            if (_detail != null)
            {
                _detail.targetTexture = null;
                Object.Destroy(_detail.gameObject);
            }
            Object.Destroy(_model);
        }
    }
}
