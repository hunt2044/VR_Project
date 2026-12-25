using System;

namespace Bai25.Lab
{
    public static class LessonScoring
    {
        public static LessonScoreBreakdown CalculateScore(
            int recordedCount,
            int faultFixedCount,
            int quizCorrectCount,
            int hintPenaltyPoints,
            int hintCount,
            float elapsedSeconds)
        {
            float elapsed = Math.Max(0f, elapsedSeconds);
            return new LessonScoreBreakdown
            {
                TableScore = Math.Min(10, recordedCount) * 4,
                FaultScore = Math.Min(4, faultFixedCount) * 6,
                QuizScore = Math.Min(3, quizCorrectCount) * 6,
                NoHintBonus = Math.Max(0, 10 - hintPenaltyPoints),
                SpeedBonus = elapsed <= 480f ? 8 : 0,
                ElapsedSeconds = elapsed,
                HintCount = hintCount
            };
        }

        public static SolutionEntry BuildSolutionForCell(LessonParams p, ReportCellId cellId, decimal value)
        {
            decimal r = p.LampResistanceOhms;
            switch (cellId)
            {
                case ReportCellId.I_B0_Pos1:
                case ReportCellId.I_B1_Pos1:
                case ReportCellId.I_B2_Pos1:
                {
                    int b = cellId == ReportCellId.I_B0_Pos1 ? 0 : (cellId == ReportCellId.I_B1_Pos1 ? 1 : 2);
                    decimal u = p.BatteryVolts[b];
                    return new SolutionEntry(
                        $"Bảng 25.1 – Vị trí (1), Pin {LessonFormat.Volts(u)} V",
                        $"cường độ dòng điện qua đèn khi dùng pin {LessonFormat.Volts(u)} V, ampe kế ở vị trí (1).",
                        $"I = U / R = {LessonFormat.Volts(u)} / {LessonFormat.Ohms(r)} ≈ {LessonFormat.Amps(value)} A.",
                        "Số chỉ ampe kế khớp với tính toán; pin càng lớn thì dòng điện càng mạnh.");
                }
                case ReportCellId.I_B0_Pos2:
                case ReportCellId.I_B1_Pos2:
                case ReportCellId.I_B2_Pos2:
                {
                    int b = cellId == ReportCellId.I_B0_Pos2 ? 0 : (cellId == ReportCellId.I_B1_Pos2 ? 1 : 2);
                    decimal u = p.BatteryVolts[b];
                    return new SolutionEntry(
                        $"Bảng 25.1 – Vị trí (2), Pin {LessonFormat.Volts(u)} V",
                        $"cùng pin {LessonFormat.Volts(u)} V ở vị trí (2) sau đèn.",
                        $"I tại (2) = I tại (1) = {LessonFormat.Volts(u)} / {LessonFormat.Ohms(r)} ≈ {LessonFormat.Amps(value)} A.",
                        "Trong mạch nối tiếp, cường độ dòng điện như nhau tại mọi điểm.");
                }
                case ReportCellId.U_A_Source:
                case ReportCellId.U_B_Source:
                {
                    int b = cellId == ReportCellId.U_A_Source ? p.VoltageBatteryIndexA : p.VoltageBatteryIndexB;
                    decimal u = p.BatteryVolts[b];
                    return new SolutionEntry(
                        $"Bảng 25.2 – U nguồn, Pin {LessonFormat.Volts(u)} V",
                        $"hiệu điện thế hai cực nguồn pin {LessonFormat.Volts(u)} V.",
                        $"Vôn kế mắc song song hai cực pin chỉ {LessonFormat.Volts(value)} V.",
                        "Số chỉ bằng hiệu điện thế định mức ghi trên pin (kể cả khi K mở).");
                }
                case ReportCellId.U_A_Lamp:
                case ReportCellId.U_B_Lamp:
                {
                    int b = cellId == ReportCellId.U_A_Lamp ? p.VoltageBatteryIndexA : p.VoltageBatteryIndexB;
                    decimal u = p.BatteryVolts[b];
                    return new SolutionEntry(
                        $"Bảng 25.2 – U đèn, Pin {LessonFormat.Volts(u)} V",
                        $"hiệu điện thế hai đầu bóng đèn khi đóng K với pin {LessonFormat.Volts(u)} V.",
                        $"U đèn = {LessonFormat.Volts(value)} V (bằng U nguồn = {LessonFormat.Volts(u)} V).",
                        "Trong mạch chỉ có một bóng đèn tiêu thụ điện, U hai đầu đèn bằng U nguồn.");
                }
                default:
                    return new SolutionEntry("Số đo", "đại lượng mạch điện", $"Giá trị = {value}", "Hoàn tất phép đo.");
            }
        }
    }
}
