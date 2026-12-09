using Bai25.Lab;
using NUnit.Framework;

namespace Bai25.Tests
{
    public class CircuitMathTests
    {
        [Test]
        public void Battery1V5_Current0125_RoundsHalfUpTo013_AndBrightnessUsesUnrounded()
        {
            decimal raw = CircuitMath.CalculateRawCurrent(1.5m);
            Assert.AreEqual(0.125m, raw);

            decimal rounded = CircuitMath.RoundCurrent(raw);
            Assert.AreEqual(0.13m, rounded);

            float brightness = CircuitMath.CalculateLampBrightness(raw, isCircuitClosed: true);
            Assert.AreEqual(0.25f, brightness, 0.0001f);
        }

        [Test]
        public void Battery6V_CurrentEquals050A_AtMaxScale()
        {
            decimal raw = CircuitMath.CalculateRawCurrent(6.0m);
            decimal rounded = CircuitMath.RoundCurrent(raw);

            Assert.AreEqual(0.50m, rounded);
            Assert.AreEqual(1.0f, CircuitMath.CalculateLampBrightness(raw, isCircuitClosed: true), 0.0001f);
            Assert.AreEqual(0.0f, CircuitMath.CalculateLampBrightness(raw, isCircuitClosed: false), 0.0001f);
        }
    }
}
