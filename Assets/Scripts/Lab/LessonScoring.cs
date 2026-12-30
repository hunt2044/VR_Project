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
            float elapsedSeconds,
            bool skippedFault = false)
        {
            float elapsed = Math.Max(0f, elapsedSeconds);
            return new LessonScoreBreakdown
            {
                TableScore = Math.Min(10, recordedCount) * 4,
                FaultScore = Math.Min(4, faultFixedCount) * 6,
                QuizScore = Math.Min(3, quizCorrectCount) * 6,
                NoHintBonus = skippedFault ? 0 : Math.Max(0, 10 - hintPenaltyPoints),
                SpeedBonus = !skippedFault && elapsed <= 480f ? 8 : 0,
                ElapsedSeconds = elapsed,
                HintCount = hintCount
            };
        }

        public static SolutionEntry BuildSolutionForCell(LessonParams p, LiveCircuitEvaluation eval)
        {
            string u = LessonFormat.Volts(eval.Board.BatteryVolts);
            string lamp = LessonFormat.Ohms(p.LampResistanceOhms);
            string series = LessonFormat.Ohms(eval.Board.RheostatOhms);
            string total = $"({lamp} + {series})";
            decimal value = eval.RecordValue;
            switch (eval.TargetCell)
            {
                case ReportCellId.I_B0_Pos1:
                case ReportCellId.I_B1_Pos1:
                case ReportCellId.I_B2_Pos1:
                case ReportCellId.I_B0_Pos2:
                case ReportCellId.I_B1_Pos2:
                case ReportCellId.I_B2_Pos2:
                {
                    int position = eval.Board.AmmeterAtPos1 ? 1 : 2;
                    return new SolutionEntry(
                        $"Bảng 25.1 – Vị trí ({position}), Pin {u} V",
                        $"dòng điện tại A({position}) với đèn {lamp} Ω và biến trở {series} Ω.",
                        $"I = U / (R đèn + R biến trở) = {u} / {total} ≈ {LessonFormat.Amps(value)} A.",
                        "Trong cùng một mạch nối tiếp, cường độ dòng điện như nhau tại mọi điểm.");
                }
                case ReportCellId.U_A_Source:
                case ReportCellId.U_B_Source:
                {
                    return new SolutionEntry(
                        $"Bảng 25.2 – U nguồn, Pin {u} V",
                        $"hiệu điện thế hai cực nguồn pin {u} V.",
                        $"Vôn kế mắc song song hai cực pin chỉ {LessonFormat.Volts(value)} V.",
                        "Số chỉ bằng hiệu điện thế định mức ghi trên pin (kể cả khi K mở).");
                }
                case ReportCellId.U_A_Lamp:
                case ReportCellId.U_B_Lamp:
                {
                    return new SolutionEntry(
                        $"Bảng 25.2 – U đèn, Pin {u} V",
                        $"hiệu điện thế hai đầu bóng đèn khi đóng K với pin {u} V.",
                        $"U đèn = {u} × {lamp} / {total} ≈ {LessonFormat.Volts(value)} V.",
                        eval.Board.RheostatOhms == 0m
                            ? "Biến trở ở 0 Ω nên hiệu điện thế hai đầu đèn bằng hiệu điện thế nguồn."
                            : "Hiệu điện thế nguồn bằng tổng hiệu điện thế hai đầu đèn và hai đầu biến trở.");
                }
                default:
                    return new SolutionEntry("Số đo", "đại lượng mạch điện", $"Giá trị = {value}", "Hoàn tất phép đo.");
            }
        }
    }
}
