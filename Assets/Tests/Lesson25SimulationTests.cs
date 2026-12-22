using Bai25.Lab;
using NUnit.Framework;

namespace Bai25.Tests
{
    public class Lesson25SimulationTests
    {
        private static BoardSnapshot MakeBoard(
            int batteryIndex = 0,
            decimal batteryVolts = 1.5m,
            bool hasBattery = true,
            bool hasLamp = true,
            bool switchClosed = true,
            bool ammeterPos1 = true,
            bool ammeterPos2 = false,
            bool ammeterReversed = false,
            bool voltmeterSource = false,
            bool voltmeterLamp = false,
            bool voltmeterReversed = false)
        {
            return new BoardSnapshot
            {
                HasBattery = hasBattery,
                BatteryIndex = batteryIndex,
                BatteryVolts = batteryVolts,
                HasLamp = hasLamp,
                SwitchClosed = switchClosed,
                RheostatOhms = 0m,
                AmmeterAtPos1 = ammeterPos1,
                AmmeterAtPos2 = ammeterPos2,
                AmmeterReversed = ammeterReversed,
                HasJumperAtPos1 = !ammeterPos1,
                HasJumperAtPos2 = !ammeterPos2,
                VoltmeterAtSource = voltmeterSource,
                VoltmeterAtLamp = voltmeterLamp,
                VoltmeterReversed = voltmeterReversed
            };
        }

        [Test]
        public void ParameterChange_R15Ohms_UpdatesCurrentAndQuizValues()
        {
            var sim = new Lesson25Simulation();
            var p = sim.Params.Clone();
            p.LampResistanceOhms = 15m;
            Assert.IsTrue(sim.ApplyParameters(p, out string err), err);
            Assert.IsTrue(sim.StartExperiment(0f, out err), err);

            var eval = sim.EvaluateBoard(MakeBoard(batteryIndex: 0, batteryVolts: 1.5m, ammeterPos1: true));
            Assert.IsTrue(eval.CanRecord);
            Assert.AreEqual(0.10m, eval.RoundedAmps);
            Assert.IsTrue(sim.QuizQuestions[2].Options[2].Contains("0,10"));
        }

        [Test]
        public void ParameterValidation_RejectsNonIncreasingBatteries_AndOutOfRangeR()
        {
            var p = new LessonParams();
            p.BatteryVolts = new[] { 3.0m, 3.0m, 6.0m };
            Assert.IsFalse(p.Validate(out _));

            p.ResetDefaults();
            p.LampResistanceOhms = 30m;
            Assert.IsFalse(p.Validate(out _));
        }

        [Test]
        public void OverScale_BlocksRecordingWithReason()
        {
            var sim = new Lesson25Simulation();
            var p = sim.Params.Clone();
            p.BatteryVolts = new[] { 1.5m, 3.0m, 9.0m };
            p.LampResistanceOhms = 6m; // 9 / 6 = 1.5 A > 0.6 A
            p.AmmeterMaxAmps = 0.6m;
            Assert.IsTrue(sim.ApplyParameters(p, out _));
            Assert.IsTrue(sim.StartExperiment(0f, out _));
            sim.SkipToNextStage(); // -> Stage 2

            var eval = sim.EvaluateBoard(MakeBoard(batteryIndex: 2, batteryVolts: 9.0m, ammeterPos1: true));
            Assert.IsTrue(eval.IsAmmeterOverScale);
            Assert.IsFalse(eval.CanRecord);
            Assert.AreEqual(MeasurementEligibilityReason.OverScale, eval.Reason);
        }

        [Test]
        public void FullFlow_Stages0To7_Records10Cells_Fixes4Faults_Answers3Quiz_Scores100()
        {
            var sim = new Lesson25Simulation();
            Assert.AreEqual(LessonStage.EnterClass, sim.Stage);

            sim.StartClass();
            Assert.AreEqual(LessonStage.InspectEquipment, sim.Stage);

            sim.MarkEquipmentInspected(LabDeviceKind.Battery);
            sim.MarkEquipmentInspected(LabDeviceKind.Switch);
            sim.MarkEquipmentInspected(LabDeviceKind.Ammeter);
            sim.MarkEquipmentInspected(LabDeviceKind.Voltmeter);
            sim.MarkEquipmentInspected(LabDeviceKind.Lamp);
            Assert.AreEqual(LessonStage.ConfigureParams, sim.Stage);

            Assert.IsTrue(sim.StartExperiment(10f, out _));
            Assert.AreEqual(LessonStage.Stage1Guided, sim.Stage);

            // Chặng 1: 2 ô pin 1.5V
            sim.EvaluateBoard(MakeBoard(0, 1.5m, ammeterPos1: true));
            Assert.IsTrue(sim.CommitCurrentMeasurement(out var sol1));
            Assert.IsTrue(sol1.HasValue);

            sim.EvaluateBoard(MakeBoard(0, 1.5m, ammeterPos1: false, ammeterPos2: true));
            Assert.IsTrue(sim.CommitCurrentMeasurement(out _));
            Assert.AreEqual(LessonStage.Stage2Independent, sim.Stage);

            // Chặng 2: 4 ô I còn lại + 4 ô U
            decimal[] volts = { 1.5m, 3.0m, 6.0m };
            for (int b = 1; b <= 2; b++)
            {
                sim.EvaluateBoard(MakeBoard(b, volts[b], ammeterPos1: true));
                Assert.IsTrue(sim.CommitCurrentMeasurement(out _));
                sim.EvaluateBoard(MakeBoard(b, volts[b], ammeterPos1: false, ammeterPos2: true));
                Assert.IsTrue(sim.CommitCurrentMeasurement(out _));
            }

            for (int b = 0; b <= 1; b++)
            {
                sim.EvaluateBoard(MakeBoard(b, volts[b], switchClosed: false, ammeterPos1: false, voltmeterSource: true));
                Assert.IsTrue(sim.CommitCurrentMeasurement(out _));
                sim.EvaluateBoard(MakeBoard(b, volts[b], switchClosed: true, ammeterPos1: true, voltmeterLamp: true));
                Assert.IsTrue(sim.CommitCurrentMeasurement(out _));
            }

            Assert.AreEqual(LessonStage.Stage3FaultFinding, sim.Stage);

            // Chặng 3: sửa 4 mạch hỏng
            for (int f = 0; f < 4; f++)
            {
                var okBoard = MakeBoard(1, 3.0m, hasLamp: true, switchClosed: true, ammeterPos1: true, voltmeterLamp: f == 2);
                var okEval = sim.EvaluateBoard(okBoard);
                Assert.IsTrue(sim.ConfirmFaultFixed(okBoard, okEval, out _));
            }

            Assert.AreEqual(LessonStage.Quiz, sim.Stage);

            // Chặng 6: trả lời đúng 3 câu dưới 8 phút, không dùng gợi ý
            for (int q = 0; q < 3; q++)
            {
                int correct = sim.GetCurrentQuizQuestion().CorrectIndex;
                Assert.IsTrue(sim.AnswerCurrentQuiz(correct, 120f, out bool isCorrect, out _));
                Assert.IsTrue(isCorrect);
            }

            Assert.AreEqual(LessonStage.Results, sim.Stage);
            var score = sim.CalculateScore();
            Assert.AreEqual(100, score.TotalScore);
            Assert.AreEqual(3, score.Stars);
        }
    }
}
