using System;

namespace Bai25.Lab
{
    /// <summary>
    /// Logic tính toán số đo mạch điện Bài 25 (class C# thuần, không MonoBehaviour).
    /// Bóng đèn 12 Ω, thang ampe 0,5 A, thang vôn 6 V, làm tròn nửa lên bằng decimal.
    /// </summary>
    public static class CircuitMath
    {
        public const decimal LampResistanceOhms = 12.0m;
        public const decimal AmmeterMaxScaleAmps = 0.50m;
        public const decimal VoltmeterMaxScaleVolts = 6.0m;

        public const decimal MaxRheostatOhms = 48m;

        public readonly struct Reading
        {
            public readonly decimal Current;
            public readonly decimal LampVolts;
            public readonly decimal RheostatVolts;
            public readonly float Brightness;

            internal Reading(decimal volts, decimal lampOhms, decimal resistance, decimal ratedLampVolts)
            {
                decimal total = lampOhms + resistance;
                Current = CalculateRawCurrent(volts, lampOhms, resistance);
                // Multiply before dividing to avoid rounding the current at a voltage midpoint.
                LampVolts = volts * lampOhms / total;
                RheostatVolts = volts - LampVolts;
                decimal ratedCurrent = ratedLampVolts / lampOhms;
                Brightness = CalculateLampBrightness(Current, true, ratedCurrent);
            }
        }

        public static Reading Solve(decimal sourceVolts, decimal rheostatOhms, bool closed)
        {
            if (sourceVolts < 0m || sourceVolts > VoltmeterMaxScaleVolts)
                throw new ArgumentOutOfRangeException(nameof(sourceVolts));

            return Solve(sourceVolts, LampResistanceOhms, rheostatOhms, closed);
        }

        public static Reading Solve(
            decimal sourceVolts,
            decimal lampResistanceOhms,
            decimal rheostatOhms,
            bool closed,
            decimal ratedLampVolts = 6.0m)
        {
            if (rheostatOhms < 0m || rheostatOhms > MaxRheostatOhms)
                throw new ArgumentOutOfRangeException(nameof(rheostatOhms));
            if (sourceVolts < 0m)
                throw new ArgumentOutOfRangeException(nameof(sourceVolts));
            if (lampResistanceOhms <= 0m)
                throw new ArgumentOutOfRangeException(nameof(lampResistanceOhms));

            return closed ? new Reading(sourceVolts, lampResistanceOhms, rheostatOhms, ratedLampVolts) : default;
        }

        public static decimal CalculateRawCurrent(decimal sourceVolts, decimal rheostatOhms = 0m)
        {
            return CalculateRawCurrent(sourceVolts, LampResistanceOhms, rheostatOhms);
        }

        public static decimal CalculateRawCurrent(decimal sourceVolts, decimal lampResistanceOhms, decimal rheostatOhms)
        {
            if (rheostatOhms < 0m) throw new ArgumentOutOfRangeException(nameof(rheostatOhms));
            if (lampResistanceOhms <= 0m) throw new ArgumentOutOfRangeException(nameof(lampResistanceOhms));
            return Math.Max(0m, sourceVolts) / (lampResistanceOhms + rheostatOhms);
        }

        public static decimal RoundSetting(decimal value, decimal maximum)
        {
            return Math.Round(Math.Min(maximum, Math.Max(0m, value)), 1, MidpointRounding.AwayFromZero);
        }

        public static decimal RoundCurrent(decimal rawCurrentAmps)
        {
            return Math.Round(rawCurrentAmps, 2, MidpointRounding.AwayFromZero);
        }

        /// <summary>
        /// Làm tròn nửa lên đến 0,1 V.
        /// </summary>
        public static decimal RoundVoltage(decimal rawVoltageVolts)
        {
            return Math.Round(rawVoltageVolts, 1, MidpointRounding.AwayFromZero);
        }

        /// <summary>
        /// Độ sáng đèn (0..1) tính từ dòng CHƯA làm tròn.
        /// </summary>
        public static float CalculateLampBrightness(decimal rawCurrentAmps, bool isCircuitClosed)
        {
            return CalculateLampBrightness(rawCurrentAmps, isCircuitClosed, AmmeterMaxScaleAmps);
        }

        public static float CalculateLampBrightness(decimal rawCurrentAmps, bool isCircuitClosed, decimal ratedCurrentAmps)
        {
            if (!isCircuitClosed || rawCurrentAmps <= 0m || ratedCurrentAmps <= 0m)
            {
                return 0f;
            }

            decimal normalized = rawCurrentAmps / ratedCurrentAmps;
            if (normalized >= 1.0m)
            {
                return 1f;
            }

            return (float)normalized;
        }
    }
}
