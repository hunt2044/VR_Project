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

        [Test]
        public void SeriesResistance_SplitsVoltage_UsesUnroundedCurrent()
        {
            var result = CircuitMath.Solve(3m, 12m, true);
            Assert.AreEqual(0.125m, result.Current);
            Assert.AreEqual(0.13m, CircuitMath.RoundCurrent(result.Current));
            Assert.AreEqual(1.5m, result.LampVolts);
            Assert.AreEqual(1.5m, result.RheostatVolts);
            Assert.AreEqual(0.25f, result.Brightness);
        }

        [Test]
        public void OpenSwitchOrIncompleteCircuit_LeavesLampAndMetersAtZero()
        {
            var result = CircuitMath.Solve(6m, 8.4m, false);
            Assert.Zero(result.Current);
            Assert.Zero(result.LampVolts);
            Assert.Zero(result.RheostatVolts);
            Assert.Zero(result.Brightness);
        }

        [Test]
        public void SourceAdjustment_ScalesCurrentVoltageAndLightTogether()
        {
            var low = CircuitMath.Solve(2.4m, 18m, true);
            var high = CircuitMath.Solve(4.8m, 18m, true);
            Assert.AreEqual(0.08m, low.Current);
            Assert.AreEqual(2m * low.Current, high.Current);
            Assert.AreEqual(2m * low.LampVolts, high.LampVolts);
            Assert.AreEqual(2f * low.Brightness, high.Brightness);
        }

        [Test]
        public void WholeAdjustmentRange_ObeysOhmsLawAndMeterLimits()
        {
            for (int v = 0; v <= 60; ++v)
            {
                decimal volts = v / 10m;
                decimal previous = CircuitMath.AmmeterMaxScaleAmps;
                for (int r = 0; r <= 480; ++r)
                {
                    decimal ohms = r / 10m;
                    var result = CircuitMath.Solve(volts, ohms, true);
                    Assert.LessOrEqual(result.Current, previous);
                    Assert.AreEqual(volts / (12m + ohms), result.Current);
                    Assert.AreEqual(volts, result.LampVolts + result.RheostatVolts);
                    Assert.AreEqual(volts * 12m / (12m + ohms), result.LampVolts);
                    previous = result.Current;
                }
            }
        }

        [Test]
        public void VoltageMidpoint_RoundsAwayFromZero()
        {
            var result = CircuitMath.Solve(1.5m, 12m, true);
            Assert.AreEqual(0.8m, CircuitMath.RoundVoltage(result.LampVolts));
        }

        [Test]
        public void Settings_AreClampedAndQuantizedToTenths()
        {
            Assert.AreEqual(0m, CircuitMath.RoundSetting(-1m, 6m));
            Assert.AreEqual(2.4m, CircuitMath.RoundSetting(2.35m, 6m));
            Assert.AreEqual(6m, CircuitMath.RoundSetting(7m, 6m));
            Assert.AreEqual(48m, CircuitMath.RoundSetting(49m, 48m));
            Assert.Throws<System.ArgumentOutOfRangeException>(() => CircuitMath.Solve(3m, -1m, true));
            Assert.Throws<System.ArgumentOutOfRangeException>(() => CircuitMath.Solve(6.1m, 0m, true));
        }
    }
}
