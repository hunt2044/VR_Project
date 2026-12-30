using System;
using System.Collections.Generic;

namespace Bai25.Lab
{
    public static class LessonPresets
    {
        public static List<FaultCircuitPreset> BuildFaultPresets(LessonParams p)
        {
            return new List<FaultCircuitPreset>
            {
                BuildFaultSwitchOpen(p.LampResistanceOhms),
                BuildFaultAmmeterReversed(),
                BuildFaultVoltmeterReversed(),
                BuildFaultMissingLamp(p.LampResistanceOhms)
            };
        }

        private static string CurrentCalculation(LiveCircuitEvaluation eval, decimal lampOhms)
        {
            string volts = LessonFormat.Volts(eval.Board.BatteryVolts);
            string resistance = $"({LessonFormat.Ohms(lampOhms)} + {LessonFormat.Ohms(eval.Board.RheostatOhms)})";
            return $"Mạch kín cho dòng I = {volts} / {resistance} ≈ {LessonFormat.Amps(eval.RoundedAmps)} A.";
        }

        public static List<QuizQuestion> BuildQuiz(LessonParams p, bool shuffle)
        {
            List<QuizQuestion> pool = BuildQuizPool(p);
            var rng = shuffle ? new Random() : null;
            if (shuffle)
            {
                Shuffle(pool, rng);
            }

            var selected = new List<QuizQuestion>(3);
            for (int i = 0; i < 3; i++)
            {
                selected.Add(FormatQuestionOptions(pool[i], i + 1, shuffle, rng));
            }
            return selected;
        }

        private static FaultCircuitPreset BuildFaultSwitchOpen(decimal r)
        {
            return new FaultCircuitPreset
            {
                Index = 1,
                Title = "Mạch hỏng 1: Đèn không sáng",
                BatteryIndex = 1,
                SwitchClosed = false,
                HasBattery = true,
                HasLamp = true,
                HasAmmeterPos1 = true,
                SymptomText = "Đèn tắt, ampe kế chỉ 0,00 A dù đã có đủ pin và đèn.",
                HintLevel1 = "Đèn chưa sáng. Dòng điện có đi qua được một mạch hở không?",
                HintLevel2Device = "Công tắc K",
                HintLevel3Action = "Nhắm vào công tắc K và bấm [E] để đóng mạch.",
                DiagnosisOptions = new[] { "Công tắc K đang mở", "Ampe kế ngược cực", "Thiếu bóng đèn" },
                CorrectDiagnosisIndex = 0,
                BuildSolution = eval => new SolutionEntry(
                    "Đã sửa Mạch 1",
                    "kiểm tra trạng thái công tắc K.",
                    CurrentCalculation(eval, r),
                    "Mạch hở thì I = 0; đóng K để mạch kín thì đèn sáng.")
            };
        }

        private static FaultCircuitPreset BuildFaultAmmeterReversed()
        {
            return new FaultCircuitPreset
            {
                Index = 2,
                Title = "Mạch hỏng 2: Kim ampe kế lệch ngược",
                BatteryIndex = 1,
                SwitchClosed = true,
                HasBattery = true,
                HasLamp = true,
                HasAmmeterPos1 = true,
                AmmeterReversed = true,
                SymptomText = "Đèn sáng nhưng kim ampe kế quay ngược về bên trái vạch 0.",
                HintLevel1 = "Kim quay ngược. Dòng điện đi vào chốt nào của ampe kế?",
                HintLevel2Device = "Ampe kế",
                HintLevel3Action = "Mở K [E], nhắm Ampe kế bấm [R] để xoay đúng cực, rồi đóng K lại.",
                DiagnosisOptions = new[] { "Công tắc K đang mở", "Ampe kế ngược cực", "Vôn kế ngược cực" },
                CorrectDiagnosisIndex = 1,
                BuildSolution = eval => new SolutionEntry(
                    "Đã sửa Mạch 2",
                    "đảo lại chiều cực của Ampe kế.",
                    $"Chốt (+) về phía cực (+) pin giúp kim chỉ đúng +{LessonFormat.Amps(eval.RoundedAmps)} A.",
                    "Dòng điện phải đi vào chốt (+) và ra ở chốt (−) của ampe kế.")
            };
        }

        private static FaultCircuitPreset BuildFaultVoltmeterReversed()
        {
            return new FaultCircuitPreset
            {
                Index = 3,
                Title = "Mạch hỏng 3: Vôn kế ngược cực",
                BatteryIndex = 1,
                SwitchClosed = true,
                HasBattery = true,
                HasLamp = true,
                HasAmmeterPos1 = true,
                HasVoltmeterLamp = true,
                VoltmeterReversed = true,
                SymptomText = "Đèn sáng bình thường nhưng kim vôn kế mắc hai đầu đèn quay ngược.",
                HintLevel1 = "Chốt (+) của vôn kế phải nối về phía nào của nguồn điện?",
                HintLevel2Device = "Vôn kế",
                HintLevel3Action = "Mở K [E], nhắm Vôn kế bấm [R] để xoay đúng cực, rồi đóng K.",
                DiagnosisOptions = new[] { "Thiếu pin", "Ampe kế ngược cực", "Vôn kế ngược cực" },
                CorrectDiagnosisIndex = 2,
                BuildSolution = eval => new SolutionEntry(
                    "Đã sửa Mạch 3",
                    "đảo lại chiều cực của Vôn kế.",
                    $"Vôn kế chỉ đúng hiệu điện thế hai đầu đèn U = {LessonFormat.Volts(eval.RoundedVolts)} V.",
                    "Chốt (+) của vôn kế phải nối về phía cực dương của nguồn.")
            };
        }

        private static FaultCircuitPreset BuildFaultMissingLamp(decimal r)
        {
            return new FaultCircuitPreset
            {
                Index = 4,
                Title = "Mạch hỏng 4: Mạch thiếu thiết bị",
                BatteryIndex = 1,
                SwitchClosed = true,
                HasBattery = true,
                HasLamp = false,
                HasAmmeterPos1 = true,
                SymptomText = "Công tắc K đã đóng nhưng ampe kế chỉ 0,00 A, không có gì sáng.",
                HintLevel1 = "Mạch có đủ pin, công tắc và bóng đèn chưa?",
                HintLevel2Device = "Ô lắp bóng đèn",
                HintLevel3Action = "Mở K [E], nhấc bóng đèn trên bàn đặt vào ô Đèn trên bảng mạch rồi đóng K.",
                DiagnosisOptions = new[] { "Ô đèn đang trống", "Vôn kế ngược cực", "Công tắc K đang mở" },
                CorrectDiagnosisIndex = 0,
                BuildSolution = eval => new SolutionEntry(
                    "Đã sửa Mạch 4",
                    "lắp lại bóng đèn vào ô đèn trên bảng mạch.",
                    CurrentCalculation(eval, r),
                    "Thiếu bóng đèn thì mạch hở (I = 0); lắp đủ thiết bị mạch mới hoạt động.")
            };
        }

        private static List<QuizQuestion> BuildQuizPool(LessonParams p)
        {
            decimal u0 = p.BatteryVolts[0];
            decimal u1 = p.BatteryVolts[1];
            decimal u2 = p.BatteryVolts[2];
            decimal r = p.LampResistanceOhms;
            decimal i0 = CircuitMath.RoundCurrent(CircuitMath.CalculateRawCurrent(u0, r, 0m));
            decimal i1 = CircuitMath.RoundCurrent(CircuitMath.CalculateRawCurrent(u1, r, 0m));
            decimal i2 = CircuitMath.RoundCurrent(CircuitMath.CalculateRawCurrent(u2, r, 0m));

            return new List<QuizQuestion>
            {
                new QuizQuestion
                {
                    Id = 1,
                    Prompt = $"Với bóng đèn {LessonFormat.Ohms(r)} Ω, ampe kế mắc nối tiếp ở vị trí (1) và (2) cho số chỉ thế nào?",
                    Options = new[] { "Vị trí (1) lớn hơn.", "Vị trí (2) lớn hơn.", "Bằng nhau.", "Phụ thuộc màu dây." },
                    CorrectIndex = 2,
                    Explanation = "Trong mạch nối tiếp, cường độ dòng điện có giá trị như nhau tại mọi điểm."
                },
                new QuizQuestion
                {
                    Id = 2,
                    Prompt = "Muốn đo hiệu điện thế giữa hai đầu bóng đèn, vôn kế phải mắc thế nào?",
                    Options = new[]
                    {
                        "Nối tiếp với đèn.",
                        "Song song với đèn, chốt (+) về phía cực (+) của nguồn.",
                        "Song song với công tắc.",
                        "Mắc ở đâu cũng được."
                    },
                    CorrectIndex = 1,
                    Explanation = "Vôn kế đo hiệu điện thế giữa hai điểm nên phải mắc song song với vật cần đo."
                },
                new QuizQuestion
                {
                    Id = 3,
                    Prompt = $"Khi tăng pin lần lượt {LessonFormat.Volts(u0)} V → {LessonFormat.Volts(u1)} V → {LessonFormat.Volts(u2)} V với đèn {LessonFormat.Ohms(r)} Ω, cường độ dòng điện thay đổi ra sao?",
                    Options = new[]
                    {
                        "Giảm dần.",
                        "Không đổi.",
                        $"Tăng dần ({LessonFormat.Amps(i0)} → {LessonFormat.Amps(i1)} → {LessonFormat.Amps(i2)} A).",
                        "Chỉ tăng ở lần đầu."
                    },
                    CorrectIndex = 2,
                    Explanation = "Hiệu điện thế càng lớn, dòng điện qua đèn càng mạnh (I = U / R) nên đèn càng sáng."
                },
                new QuizQuestion
                {
                    Id = 4,
                    Prompt = "Khi công tắc K mở, vôn kế mắc trực tiếp hai cực của pin chỉ giá trị nào?",
                    Options = new[]
                    {
                        "0,0 V.",
                        $"Bằng hiệu điện thế của pin ({LessonFormat.Volts(u1)} V với pin {LessonFormat.Volts(u1)} V).",
                        "Gấp đôi hiệu điện thế của pin.",
                        "Không xác định."
                    },
                    CorrectIndex = 1,
                    Explanation = "Hai cực pin luôn có hiệu điện thế dù mạch hở, nên vôn kế mắc hai cực vẫn có số chỉ."
                },
                new QuizQuestion
                {
                    Id = 5,
                    Prompt = $"Với pin {LessonFormat.Volts(u2)} V và đèn {LessonFormat.Ohms(r)} Ω, nếu dòng điện đo được là {LessonFormat.Amps(i2)} A thì nên chọn thang ampe kế nào?",
                    Options = new[]
                    {
                        "Thang nhỏ hơn nhiều so với dòng cần đo.",
                        i2 <= 0.6m ? "Thang 0 – 0,6 A." : "Thang 0 – 3 A.",
                        "Không cần quan tâm thang đo.",
                        "Dùng vôn kế thay cho ampe kế."
                    },
                    CorrectIndex = 1,
                    Explanation = "Luôn chọn thang đo lớn hơn hoặc bằng giá trị cần đo nhưng không quá lớn để đọc rõ."
                },
                new QuizQuestion
                {
                    Id = 6,
                    Prompt = "Điều gì xảy ra nếu mắc ngược cực (+) và (−) của ampe kế trong mạch kín?",
                    Options = new[]
                    {
                        "Đèn tự tắt ngay.",
                        "Kim ampe kế quay ngược chiều và có thể làm hỏng dụng cụ.",
                        "Số chỉ ampe kế tăng gấp đôi.",
                        "Không có hiện tượng gì khác."
                    },
                    CorrectIndex = 1,
                    Explanation = "Dòng điện phải đi vào chốt (+) và ra ở chốt (−) của ampe kế để kim quay đúng chiều."
                }
            };
        }

        private static QuizQuestion FormatQuestionOptions(QuizQuestion src, int number, bool shuffleOptions, Random rng)
        {
            string[] letters = { "A", "B", "C", "D" };
            var indices = new[] { 0, 1, 2, 3 };
            if (shuffleOptions && rng != null)
            {
                Shuffle(indices, rng);
            }

            var newOpts = new string[4];
            int newCorrect = 0;
            for (int i = 0; i < 4; i++)
            {
                newOpts[i] = $"{letters[i]}. {src.Options[indices[i]]}";
                if (indices[i] == src.CorrectIndex) newCorrect = i;
            }

            return new QuizQuestion
            {
                Id = src.Id,
                Prompt = $"Câu {number}: {src.Prompt}",
                Options = newOpts,
                CorrectIndex = newCorrect,
                Explanation = src.Explanation
            };
        }

        private static void Shuffle<T>(IList<T> list, Random rng)
        {
            for (int i = list.Count - 1; i > 0; i--)
            {
                int j = rng.Next(i + 1);
                (list[i], list[j]) = (list[j], list[i]);
            }
        }
    }
}
