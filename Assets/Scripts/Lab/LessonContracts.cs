using System;
using System.Collections.Generic;
using System.Globalization;

namespace Bai25.Lab
{
    public enum LessonStage
    {
        ConfigureParams = 2,     // Cảnh 2: Cấu hình tham số
        Stage1Guided = 3,        // Cảnh 3: Chặng 1 - Làm theo hướng dẫn (hàng pin thấp nhất)
        Stage2Independent = 4,   // Cảnh 4: Chặng 2 - Tự làm (đủ Bảng 25.1 & 25.2)
        Stage3FaultFinding = 5,  // Cảnh 5: Chặng 3 - Tìm lỗi (4 mạch hỏng)
        Quiz = 6,                // Cảnh 6: Câu hỏi cuối bài (3 câu)
        Results = 7              // Cảnh 7: Kết quả và lời giải
    }

    public enum SolutionDisplayMode
    {
        AfterEachCell = 0,
        AtEnd = 1
    }

    public enum ReportCellId
    {
        None = 0,
        I_B0_Pos1 = 1,
        I_B1_Pos1 = 2,
        I_B2_Pos1 = 3,
        I_B0_Pos2 = 4,
        I_B1_Pos2 = 5,
        I_B2_Pos2 = 6,
        U_A_Source = 7,
        U_A_Lamp = 8,
        U_B_Source = 9,
        U_B_Lamp = 10
    }

    public enum MeasurementEligibilityReason
    {
        None = 0,
        EmptySlot = 1,
        SwitchOpen = 2,
        MissingAmmeter = 3,
        MissingVoltmeter = 4,
        MissingLamp = 5,
        OverScale = 6,
        WrongBatteryForStage1 = 7,
        VoltageBatteryNotSelected = 8,
        ReversedPolarity = 9,
        DifferentConditions = 10,
        ZeroSupply = 11
    }

    [Serializable]
    public sealed class LessonParams
    {
        public decimal[] BatteryVolts = { 1.5m, 3.0m, 6.0m };
        public decimal LampResistanceOhms = 12m;
        public decimal AmmeterMaxAmps = 0.6m;
        public decimal VoltmeterMaxVolts = 7.5m;
        public int VoltageBatteryIndexA = 0;
        public int VoltageBatteryIndexB = 1;
        public SolutionDisplayMode SolutionMode = SolutionDisplayMode.AfterEachCell;

        public const decimal MinBatteryVolts = 1.5m;
        public const decimal MaxBatteryVolts = 9.0m;
        public const decimal MinLampOhms = 6m;
        public const decimal MaxLampOhms = 24m;
        public const decimal RatedLampVolts = 6.0m;

        public decimal RatedLampCurrent => RatedLampVolts / LampResistanceOhms;

        public void ResetDefaults()
        {
            BatteryVolts = new[] { 1.5m, 3.0m, 6.0m };
            LampResistanceOhms = 12m;
            AmmeterMaxAmps = 0.6m;
            VoltmeterMaxVolts = 7.5m;
            VoltageBatteryIndexA = 0;
            VoltageBatteryIndexB = 1;
            SolutionMode = SolutionDisplayMode.AfterEachCell;
        }

        public LessonParams Clone()
        {
            return new LessonParams
            {
                BatteryVolts = new[] { BatteryVolts[0], BatteryVolts[1], BatteryVolts[2] },
                LampResistanceOhms = LampResistanceOhms,
                AmmeterMaxAmps = AmmeterMaxAmps,
                VoltmeterMaxVolts = VoltmeterMaxVolts,
                VoltageBatteryIndexA = VoltageBatteryIndexA,
                VoltageBatteryIndexB = VoltageBatteryIndexB,
                SolutionMode = SolutionMode
            };
        }

        public bool Validate(out string error)
        {
            if (BatteryVolts == null || BatteryVolts.Length != 3)
            {
                error = "Cần đủ 3 mức pin.";
                return false;
            }

            for (int i = 0; i < 3; i++)
            {
                if (BatteryVolts[i] < MinBatteryVolts || BatteryVolts[i] > MaxBatteryVolts)
                {
                    error = $"Mức pin {i + 1} phải trong khoảng 1,5 – 9,0 V.";
                    return false;
                }
            }

            if (!(BatteryVolts[0] < BatteryVolts[1] && BatteryVolts[1] < BatteryVolts[2]))
            {
                error = "Ba mức pin phải tăng dần (U1 < U2 < U3).";
                return false;
            }

            if (LampResistanceOhms < MinLampOhms || LampResistanceOhms > MaxLampOhms)
            {
                error = "Điện trở bóng đèn R phải trong khoảng 6 – 24 Ω.";
                return false;
            }

            if (AmmeterMaxAmps != 0.6m && AmmeterMaxAmps != 3.0m)
            {
                error = "Thang ampe kế phải là 0,6 A hoặc 3 A.";
                return false;
            }

            if (VoltmeterMaxVolts != 7.5m && VoltmeterMaxVolts != 15.0m)
            {
                error = "Thang vôn kế phải là 7,5 V hoặc 15 V.";
                return false;
            }

            if (VoltageBatteryIndexA < 0 || VoltageBatteryIndexA > 2 ||
                VoltageBatteryIndexB < 0 || VoltageBatteryIndexB > 2 ||
                VoltageBatteryIndexA == VoltageBatteryIndexB)
            {
                error = "Phải chọn 2 mức pin khác nhau cho Bảng 25.2.";
                return false;
            }

            // Chặn kẹt game ở Chặng 2: kiểm tra cả 3 mức pin đều nằm trong thang vôn kế và ampe kế.
            for (int i = 0; i < 3; i++)
            {
                if (BatteryVolts[i] > VoltmeterMaxVolts)
                {
                    error = $"Pin {LessonFormat.Volts(BatteryVolts[i])} V vượt thang vôn kế {LessonFormat.Volts(VoltmeterMaxVolts)} V. Hãy đổi sang thang 15 V.";
                    return false;
                }

                decimal current = BatteryVolts[i] / LampResistanceOhms;
                if (current > AmmeterMaxAmps)
                {
                    error = $"Với pin {LessonFormat.Volts(BatteryVolts[i])} V và R = {LessonFormat.Ohms(LampResistanceOhms)} Ω: I ≈ {LessonFormat.Amps(current)} A vượt thang ampe kế {LessonFormat.Volts(AmmeterMaxAmps)} A. Hãy đổi sang thang 3 A.";
                    return false;
                }
            }

            error = null;
            return true;
        }
    }

    public readonly struct SolutionEntry
    {
        public readonly string Title;
        public readonly string WhatMeasured;
        public readonly string Calculation;
        public readonly string Conclusion;

        public SolutionEntry(string title, string whatMeasured, string calculation, string conclusion)
        {
            Title = title;
            WhatMeasured = whatMeasured;
            Calculation = calculation;
            Conclusion = conclusion;
        }

        public string FormatThreeLines()
        {
            return $"• Em đã đo: {WhatMeasured}\n• Cách tính: {Calculation}\n• Kết luận: {Conclusion}";
        }
    }

    public sealed class FaultCircuitPreset
    {
        public int Index; // 1..4
        public string Title;
        public int BatteryIndex;
        public bool SwitchClosed;
        public bool HasBattery;
        public bool HasLamp;
        public bool HasAmmeterPos1;
        public bool HasAmmeterPos2;
        public bool AmmeterReversed;
        public bool HasVoltmeterLamp;
        public bool VoltmeterReversed;
        public string SymptomText;
        public string HintLevel1;
        public string HintLevel2Device;
        public string HintLevel3Action;
        public string[] DiagnosisOptions;
        public int CorrectDiagnosisIndex;
        public Func<LiveCircuitEvaluation, SolutionEntry> BuildSolution;
    }

    public sealed class QuizQuestion
    {
        public int Id;
        public string Prompt;
        public string[] Options;
        public int CorrectIndex;
        public string Explanation;
    }

    public sealed class LessonScoreBreakdown
    {
        public int TableScore;      // Max 40 (4 * 10 ô)
        public int FaultScore;      // Max 24 (6 * 4 mạch)
        public int QuizScore;       // Max 18 (6 * 3 câu)
        public int NoHintBonus;     // Up to 10 for distinct hints, only if no fault was skipped.
        public int SpeedBonus;      // 8 for finishing within 8 minutes without skipping faults.
        public float ElapsedSeconds;
        public int HintCount;
        public int TotalScore => TableScore + FaultScore + QuizScore + NoHintBonus + SpeedBonus;
        public int Stars => TotalScore >= 85 ? 3 : (TotalScore >= 60 ? 2 : 1);
    }

    public static class LessonFormat
    {
        private static readonly CultureInfo Vi = CultureInfo.GetCultureInfo("vi-VN");

        public static string Amps(decimal val) => val.ToString("0.00", Vi);
        public static string Volts(decimal val) => val.ToString("0.0", Vi);
        public static string Ohms(decimal val) => val.ToString("0.#", Vi);
    }
}
