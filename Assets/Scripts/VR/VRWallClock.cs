using System;
using UnityEngine;

namespace Bai25.VR
{
    public sealed class VRWallClock : MonoBehaviour
    {
        [SerializeField] private Transform hourHand;
        [SerializeField] private Transform minuteHand;
        [SerializeField] private Transform secondHand;

        public void Configure(Transform hour, Transform minute, Transform second)
        {
            hourHand = hour;
            minuteHand = minute;
            secondHand = second;
        }

        private void Update()
        {
            DateTime now = DateTime.Now;
            // Quartz tick with subtle micro-bounce on the second hand
            float secFrac = now.Millisecond / 1000f;
            float tickSmooth = secFrac < 0.08f ? Mathf.SmoothStep(0f, 1f, secFrac / 0.08f) : 1f;
            float displaySec = (now.Second - 1) + tickSmooth;

            float secAngle = displaySec * 6f;
            float minAngle = (now.Minute + now.Second / 60f) * 6f;
            float hourAngle = ((now.Hour % 12) + now.Minute / 60f) * 30f;

            // Clock faces -Z into the classroom, so clockwise from 12 (+Y) toward 3 (+X) is negative Z rotation
            if (hourHand != null) hourHand.localRotation = Quaternion.Euler(0f, 0f, -hourAngle);
            if (minuteHand != null) minuteHand.localRotation = Quaternion.Euler(0f, 0f, -minAngle);
            if (secondHand != null) secondHand.localRotation = Quaternion.Euler(0f, 0f, -secAngle);
        }
    }
}
