using UnityEngine;

namespace Bai25.Lab
{
    public static class CircuitWire
    {
        public const float RheostatWidth = 0.29f;
        internal const float PostOffset = 0.129f;

        public static Vector3 SplitAroundRheostat(LineRenderer source)
        {
            // The visual pass may already have inserted a sag point. Only the
            // first and last points are the battery and switch terminals.
            Vector3 battery = source.GetPosition(0);
            Vector3 switchTerminal = source.GetPosition(source.positionCount - 1);
            Vector3 center = (battery + switchTerminal) * 0.5f;
            var toSwitch = Object.Instantiate(source, source.transform.parent, false);
            toSwitch.name = "RheostatToSwitch";
            SetSpan(source, battery, center + Vector3.right * PostOffset);
            SetSpan(toSwitch, center - Vector3.right * PostOffset, switchTerminal);
            return center;
        }

        internal static void SetSpan(LineRenderer line, Vector3 start, Vector3 end)
        {
            line.positionCount = 3;
            line.SetPosition(0, start);
            line.SetPosition(1, (start + end) * 0.5f + Vector3.down * 0.012f);
            line.SetPosition(2, end);
        }
    }
}
