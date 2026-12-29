using System;
using UnityEngine;

namespace Bai25.VR
{
    public enum ClassroomPropKind
    {
        CeilingLightSwitch,
        CeilingFanControl,
        BlackboardDrawSurface,
        BlackboardEraser,
        WindowBlinds,
        TeacherDeskLamp,
        TextbookKHTN8,
        SpareBatteryBox,
        GlobeModel,
        TrashPaperGame,
        ClassBell
    }

    public sealed class VRPropInteractable : MonoBehaviour
    {
        [SerializeField] private ClassroomPropKind propKind;
        [SerializeField] private string displayName;
        [SerializeField] private string actionHint;
        [SerializeField] private bool allowDuringClass;

        private Renderer[] _renderers;
        private Color[] _origEmissions;
        private bool _highlighted;

        public ClassroomPropKind PropKind => propKind;
        public string DisplayName => displayName;
        public string ActionHint => actionHint;
        public bool AllowDuringClass => allowDuringClass;

        public void Configure(ClassroomPropKind kind, string title, string hint, bool allowInClass = false)
        {
            propKind = kind;
            displayName = title;
            actionHint = hint;
            allowDuringClass = allowInClass;
        }

        private void Awake()
        {
            CacheRenderers();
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
            if (propKind == ClassroomPropKind.BlackboardDrawSurface) return;
            if (_renderers == null || _renderers.Length == 0) CacheRenderers();

            for (int i = 0; i < _renderers.Length; i++)
            {
                Renderer r = _renderers[i];
                if (r == null || r.name.Contains("Bulb") || r.material == null || !r.material.HasProperty("_EmissionColor"))
                    continue;
                if (on)
                {
                    r.material.SetColor("_EmissionColor", new Color(0.24f, 0.56f, 0.44f) * 0.55f);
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
    }
}
