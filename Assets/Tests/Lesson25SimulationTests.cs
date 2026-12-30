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
            // Check the parameterized question before the first run samples the quiz pool.
            var question = LessonPresets.BuildQuiz(sim.Params, shuffle: false)[2];
            StringAssert.Contains("0,10", question.Options[question.CorrectIndex]);
            Assert.IsTrue(sim.StartExperiment(0f, out err), err);

            var eval = sim.EvaluateBoard(MakeBoard(batteryIndex: 0, batteryVolts: 1.5m, ammeterPos1: true));
            Assert.IsTrue(eval.CanRecord);
            Assert.AreEqual(0.10m, eval.RoundedAmps);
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
        public void Stage2Validation_RejectsParamsExceedingAmmeterOrVoltmeterScale()
        {
            var p = new LessonParams();
            p.BatteryVolts = new[] { 1.5m, 3.0m, 6.0m };
            p.LampResistanceOhms = 6m; // 6 / 6 = 1.0 A > 0.6 A
            p.AmmeterMaxAmps = 0.6m;
            Assert.IsFalse(p.Validate(out string errA));
            Assert.IsTrue(errA.Contains("3 A"));

            p.ResetDefaults();
            p.BatteryVolts = new[] { 1.5m, 3.0m, 9.0m };
            p.VoltmeterMaxVolts = 7.5m;
            Assert.IsFalse(p.Validate(out string errV));
            Assert.IsTrue(errV.Contains("15 V"));

            // Đổi sang thang 3 A và 15 V thì hợp lệ
            p.LampResistanceOhms = 6m;
            p.AmmeterMaxAmps = 3.0m;
            p.VoltmeterMaxVolts = 15.0m;
            Assert.IsTrue(p.Validate(out string errOk), errOk);
        }

        [Test]
        public void Stage1_DeferredAdvance_HintScoring_AndReplayModes()
        {
            var sim = new Lesson25Simulation();
            Assert.IsTrue(sim.StartExperiment(0f, out _));

            // Deferred advance ở Chặng 1
            sim.EvaluateBoard(MakeBoard(0, 1.5m, ammeterPos1: true));
            Assert.IsTrue(sim.CommitCurrentMeasurement(out _, autoAdvance: false));
            sim.EvaluateBoard(MakeBoard(0, 1.5m, ammeterPos1: false, ammeterPos2: true));
            Assert.IsTrue(sim.CommitCurrentMeasurement(out _, autoAdvance: false));
            Assert.AreEqual(LessonStage.Stage1Guided, sim.Stage);
            Assert.IsTrue(sim.IsStage1PendingAdvance);

            sim.ConfirmAdvanceToStage2();
            Assert.AreEqual(LessonStage.Stage2Independent, sim.Stage);

            // Mức 1 miễn phí; mức 2 và 3 trừ 3 điểm/lần
            sim.RegisterHintUsed(1);
            Assert.AreEqual(10, sim.CalculateScore().NoHintBonus);
            sim.RegisterHintUsed(2);
            Assert.AreEqual(7, sim.CalculateScore().NoHintBonus);
            sim.RegisterHintUsed(3);
            Assert.AreEqual(4, sim.CalculateScore().NoHintBonus);

            // Chơi lại giữ tham số -> vào thẳng Chặng 1; đổi tham số -> Cảnh 2
            sim.Replay(keepParams: true);
            Assert.AreEqual(LessonStage.Stage1Guided, sim.Stage);
            sim.Replay(keepParams: false);
            Assert.AreEqual(LessonStage.ConfigureParams, sim.Stage);
        }

        [Test]
        public void FaultDiagnosis_AcceptsCorrectChoice()
        {
            var sim = new Lesson25Simulation();
            Assert.IsTrue(sim.StartExperiment(0f, out _));
            sim.SkipToNextStage(); // -> Stage 2
            sim.SkipToNextStage(); // -> Stage 3 (Mạch 1: K đang mở)

            Assert.IsTrue(sim.AnswerFaultDiagnosis(1, out bool wrong));
            Assert.IsFalse(wrong);
            Assert.IsFalse(sim.IsCurrentFaultDiagnosed);

            Assert.IsTrue(sim.AnswerFaultDiagnosis(0, out bool right));
            Assert.IsTrue(right);
            Assert.IsTrue(sim.IsCurrentFaultDiagnosed);
        }

        [Test]
        public void NewAndResetLessons_OpenUnlockedParameters()
        {
            var sim = new Lesson25Simulation();
            Assert.AreEqual(LessonStage.ConfigureParams, sim.Stage);
            Assert.IsFalse(sim.AreParamsLocked);
            sim.SkipToNextStage();
            Assert.AreEqual(LessonStage.Stage1Guided, sim.Stage);
            Assert.IsTrue(sim.AreParamsLocked);

            int changes = 0;
            sim.StageChanged += () => changes++;
            sim.ResetAll();
            Assert.AreEqual(1, changes);
            Assert.AreEqual(LessonStage.ConfigureParams, sim.Stage);
            Assert.IsFalse(sim.AreParamsLocked);
        }

        [Test]
        public void FullFlow_Records10Cells_Fixes4Faults_Answers3Quiz_Scores100()
        {
            var sim = new Lesson25Simulation();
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
            Assert.IsFalse(sim.CommitCurrentMeasurement(out _), "The final reading cannot be committed again.");

            // Chặng 3: sửa 4 mạch hỏng
            for (int f = 0; f < 4; f++)
            {
                var okBoard = MakeBoard(1, 3.0m, hasLamp: true, switchClosed: true, ammeterPos1: true, voltmeterLamp: f == 2);
                var okEval = sim.EvaluateBoard(okBoard);
                Assert.IsFalse(sim.ConfirmFaultFixed(okBoard, okEval, out _));
                Assert.IsTrue(sim.AnswerFaultDiagnosis(sim.GetCurrentFaultPreset().CorrectDiagnosisIndex, out bool correct));
                Assert.IsTrue(correct);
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

        [Test]
        public void Measurement_UsesLiveSourceAndSeriesResistanceWithoutChangingPresets()
        {
            var sim = new Lesson25Simulation();
            sim.StartExperiment(0, out _);
            sim.SkipToNextStage();
            var board = MakeBoard(batteryVolts: 3m, voltmeterLamp: true);
            board.RheostatOhms = 12m;
            sim.EvaluateBoard(board);
            Assert.IsFalse(sim.CommitWithStudentReading(1.7m, out _, out string feedback, out _));
            StringAssert.Contains("±0,1 V", feedback);
            Assert.IsTrue(sim.CommitCurrentMeasurement(out var voltage));
            StringAssert.Contains("3,0 × 12 / (12 + 12) ≈ 1,5 V", voltage.Value.Calculation);
            board.VoltmeterAtLamp = false;
            board.RheostatOhms = 12.5m;
            sim.EvaluateBoard(board);
            Assert.IsTrue(sim.CommitCurrentMeasurement(out var current));
            StringAssert.Contains("3,0 / (12 + 12,5)", current.Value.Calculation);
            Assert.AreEqual(1.5m, sim.Params.BatteryVolts[0]);
            Assert.AreEqual(1.5m, sim.RecordedValues[ReportCellId.U_A_Lamp]);
            board.BatteryVolts = 1.5m;
            sim.EvaluateBoard(board);
            Assert.IsTrue(sim.CommitCurrentMeasurement(out _));
            Assert.AreEqual(2, sim.RecordedValues.Count);
            Assert.AreEqual(0.06m, sim.RecordedValues[ReportCellId.I_B0_Pos1]);
            Assert.AreEqual(1.5m, sim.RecordedValues[ReportCellId.U_A_Lamp]);
        }

        [Test]
        public void NegativeReadingRejected_AndReplayInvalidatesLastMeasurement()
        {
            var sim = new Lesson25Simulation();
            sim.StartExperiment(0, out _);
            // A small positive current can legitimately round to 0,00 A.
            var board = MakeBoard(batteryVolts: 0.1m);
            board.RheostatOhms = 48m;
            Assert.IsTrue(sim.EvaluateBoard(board).CanRecord);
            Assert.AreEqual(0m, sim.LatestEvaluation.RecordValue);
            Assert.IsFalse(sim.CommitWithStudentReading(-0.01m, out _, out _, out _));
            Assert.IsTrue(sim.CommitWithStudentReading(0m, out _, out _, out _));
            sim.Replay(true);
            Assert.IsFalse(sim.CommitCurrentMeasurement(out _));
            Assert.IsEmpty(sim.RecordedValues);
            Assert.IsFalse(sim.TryGetSolutionForCell(ReportCellId.I_B0_Pos1, out _));
        }

        [Test]
        public void ZeroSupply_DoesNotEarnMeasurementCredit()
        {
            var sim = new Lesson25Simulation();
            sim.StartExperiment(0, out _);
            Assert.AreEqual(MeasurementEligibilityReason.ZeroSupply, sim.EvaluateBoard(MakeBoard(batteryVolts: 0m)).Reason);
            Assert.IsFalse(sim.CommitWithStudentReading(0m, out _, out _, out _));
            sim.SkipToNextStage();
            Assert.IsFalse(sim.EvaluateBoard(MakeBoard(batteryVolts: 0m, voltmeterSource: true)).CanRecord);
            Assert.IsEmpty(sim.RecordedValues);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void DuplicateVoltage_BlockedAcrossColumnsButSameCellCanBeUpdated(bool voltage)
        {
            var sim = new Lesson25Simulation();
            sim.StartExperiment(0, out _);
            sim.SkipToNextStage();
            var board = MakeBoard(voltmeterSource: voltage);
            sim.EvaluateBoard(board);
            Assert.IsTrue(sim.CommitCurrentMeasurement(out _));
            board.BatteryIndex = 1;
            Assert.IsFalse(sim.EvaluateBoard(board).CanRecord);
            board.BatteryVolts = 3m;
            Assert.IsTrue(sim.EvaluateBoard(board).CanRecord);
            Assert.IsTrue(sim.CommitCurrentMeasurement(out _));
            board.BatteryVolts = 4m;
            Assert.IsTrue(sim.EvaluateBoard(board).CanRecord);
            Assert.IsTrue(sim.CommitCurrentMeasurement(out _));
            Assert.AreEqual(2, sim.RecordedValues.Count);
            Assert.AreEqual(voltage ? 4m : 0.33m,
                sim.RecordedValues[voltage ? ReportCellId.U_B_Source : ReportCellId.I_B1_Pos1]);
        }

        [Test]
        public void LampVoltage_DoesNotLockInAnUnmeasurableSource()
        {
            var sim = new Lesson25Simulation();
            sim.StartExperiment(0, out _);
            sim.SkipToNextStage();
            var board = MakeBoard(batteryVolts: 9m, voltmeterLamp: true);
            board.RheostatOhms = 12m;
            Assert.AreEqual(MeasurementEligibilityReason.OverScale, sim.EvaluateBoard(board).Reason);
            Assert.IsFalse(sim.CommitCurrentMeasurement(out _));
            board.BatteryVolts = 6m;
            Assert.IsTrue(sim.EvaluateBoard(board).CanRecord);
        }

        [Test]
        public void ReopeningHint_IsFreeUntilTheNextFaultOrReplay()
        {
            var sim = new Lesson25Simulation();
            sim.StartExperiment(0, out _);
            sim.SkipToNextStage();
            sim.SkipToNextStage();
            sim.RegisterHintUsed(2);
            sim.RegisterHintUsed(2);
            Assert.AreEqual(3, sim.HintPenaltyPoints);
            Assert.AreEqual(1, sim.HintCount);
            sim.SkipCurrentFault();
            sim.RegisterHintUsed(2);
            Assert.AreEqual(6, sim.HintPenaltyPoints);
            sim.Replay(true);
            Assert.AreEqual(0, sim.HintPenaltyPoints);
            sim.RegisterHintUsed(2);
            Assert.AreEqual(3, sim.HintPenaltyPoints);
        }

        [Test]
        public void SkippingRepairs_DoesNotAwardBonusesOrAllowEarlyQuizAnswers()
        {
            var sim = new Lesson25Simulation();
            sim.StartExperiment(0, out _);
            sim.SkipToNextStage();
            sim.SkipToNextStage();
            Assert.IsFalse(sim.AnswerCurrentQuiz(0, 1, out _, out _));
            for (int i = 0; i < 4; i++) sim.SkipCurrentFault();
            Assert.IsFalse(sim.AnswerCurrentQuiz(-1, 2, out _, out _));
            Assert.AreEqual(0, sim.CurrentQuizIndex);
            for (int i = 0; i < 3; i++)
                Assert.IsTrue(sim.AnswerCurrentQuiz(sim.GetCurrentQuizQuestion().CorrectIndex, 3, out _, out _));
            var score = sim.CalculateScore();
            Assert.AreEqual(18, score.QuizScore);
            Assert.AreEqual(0, score.SpeedBonus);
            Assert.AreEqual(0, score.NoHintBonus);
        }

        [Test]
        public void SourceVoltage_DoesNotRequireLampOrClosedCircuit()
        {
            var sim = new Lesson25Simulation();
            sim.StartExperiment(0, out _);
            sim.SkipToNextStage();
            var board = MakeBoard(hasLamp: false, switchClosed: false, ammeterPos1: false, voltmeterSource: true);
            board.HasJumperAtPos1 = false;
            Assert.AreEqual(ReportCellId.U_A_Source, sim.EvaluateBoard(board).TargetCell);
            Assert.IsTrue(sim.CommitWithStudentReading(1.5m, out _, out _, out _));
            board.VoltmeterAtSource = false;
            board.VoltmeterAtLamp = true;
            Assert.AreEqual(MeasurementEligibilityReason.MissingLamp, sim.EvaluateBoard(board).Reason);
            board.HasLamp = true;
            Assert.AreEqual(MeasurementEligibilityReason.SwitchOpen, sim.EvaluateBoard(board).Reason);
            Assert.IsFalse(sim.CommitCurrentMeasurement(out _));
            Assert.AreEqual(1, sim.RecordedValues.Count);
        }

        [TestCase(true)]
        [TestCase(false)]
        public void VoltagePair_RequiresSameSupplyInEitherOrder(bool sourceFirst)
        {
            var sim = new Lesson25Simulation();
            sim.StartExperiment(0, out _);
            sim.SkipToNextStage();
            var board = MakeBoard(1, 3m, voltmeterSource: sourceFirst, voltmeterLamp: !sourceFirst);
            board.RheostatOhms = 12m;
            sim.EvaluateBoard(board);
            Assert.IsTrue(sim.CommitCurrentMeasurement(out _));
            board.VoltmeterAtSource = !sourceFirst;
            board.VoltmeterAtLamp = sourceFirst;
            board.BatteryVolts = 4m;
            Assert.AreEqual(MeasurementEligibilityReason.DifferentConditions, sim.EvaluateBoard(board).Reason);
            Assert.IsFalse(sim.CommitCurrentMeasurement(out _));
            board.BatteryVolts = 3m;
            Assert.IsTrue(sim.EvaluateBoard(board).CanRecord);
            Assert.IsTrue(sim.CommitCurrentMeasurement(out _));
            Assert.AreEqual(3m, sim.RecordedValues[ReportCellId.U_B_Source]);
            Assert.AreEqual(1.5m, sim.RecordedValues[ReportCellId.U_B_Lamp]);
            sim.Replay(true);
            sim.SkipToNextStage();
            board.BatteryVolts = 4m;
            Assert.IsTrue(sim.EvaluateBoard(board).CanRecord);
        }

        [Test]
        public void FaultRepair_RejectsAnotherReversedOrOverloadedMeter()
        {
            var sim = new Lesson25Simulation();
            sim.StartExperiment(0, out _);
            sim.SkipToNextStage();
            sim.SkipToNextStage();
            sim.SkipCurrentFault();
            sim.SkipCurrentFault();
            sim.AnswerFaultDiagnosis(sim.GetCurrentFaultPreset().CorrectDiagnosisIndex, out _);
            var board = MakeBoard(1, 3m, ammeterReversed: true, voltmeterLamp: true);
            Assert.IsFalse(sim.ConfirmFaultFixed(board, sim.EvaluateBoard(board), out _));
            board.AmmeterReversed = false;
            board.BatteryVolts = 9m;
            Assert.IsFalse(sim.ConfirmFaultFixed(board, sim.EvaluateBoard(board), out _));
            board.RheostatOhms = 12m;
            Assert.IsFalse(sim.EvaluateBoard(board).IsOverLampRating);
            Assert.AreEqual(0, sim.FaultFixedCount);
        }

        [Test]
        public void CommitWithStudentReading_ValidatesToleranceAndRecords()
        {
            var sim = new Lesson25Simulation();
            Assert.IsTrue(sim.StartExperiment(0f, out _));
            sim.EvaluateBoard(MakeBoard(0, 1.5m, ammeterPos1: true));

            Assert.IsFalse(sim.CommitWithStudentReading(0.20m, out bool wrongOk, out string wrongMsg, out _));
            Assert.IsFalse(wrongOk);
            StringAssert.Contains("±0,02 A", wrongMsg);
            Assert.AreEqual(0, sim.RecordedValues.Count);

            Assert.IsTrue(sim.CommitWithStudentReading(0.14m, out bool nearOk, out string okMsg, out _));
            Assert.IsTrue(nearOk);
            StringAssert.Contains("0,13 A", okMsg);
            Assert.AreEqual(0.13m, sim.RecordedValues[ReportCellId.I_B0_Pos1]);
        }

        [TestCase(true)]
        [TestCase(false)]
        public void CurrentPair_MatchesActualConditionsInEitherOrder(bool first)
        {
            var sim = new Lesson25Simulation();
            sim.StartExperiment(0, out _);
            var board = MakeBoard(ammeterPos1: first, ammeterPos2: !first);
            sim.EvaluateBoard(board);
            Assert.IsTrue(sim.CommitCurrentMeasurement(out _));
            board = MakeBoard(ammeterPos1: !first, ammeterPos2: first);
            board.RheostatOhms = 12;
            Assert.AreEqual(MeasurementEligibilityReason.DifferentConditions, sim.EvaluateBoard(board).Reason);
            Assert.IsFalse(sim.CommitCurrentMeasurement(out _));
            board.BatteryVolts = 3; // Same rounded current, different setup.
            Assert.IsFalse(sim.EvaluateBoard(board).CanRecord);
            board.RheostatOhms = 0;
            Assert.IsFalse(sim.EvaluateBoard(board).CanRecord);
            Assert.AreEqual(4, sim.CalculateScore().TableScore);
            Assert.AreEqual(LessonStage.Stage1Guided, sim.Stage);
            board.BatteryVolts = 1.5m;
            Assert.IsTrue(sim.EvaluateBoard(board).CanRecord);
            Assert.IsTrue(sim.CommitCurrentMeasurement(out _));
            Assert.AreEqual(LessonStage.Stage2Independent, sim.Stage);
            board.RheostatOhms = 12;
            Assert.IsFalse(sim.EvaluateBoard(board).CanRecord);
            sim.Replay(true);
            Assert.IsTrue(sim.EvaluateBoard(board).CanRecord);
        }

        [Test]
        public void Repair_RequiresDiagnosisAndUsesActualMeterReadings()
        {
            var sim = new Lesson25Simulation();
            sim.StartExperiment(0, out _);
            sim.SkipToNextStage();
            sim.SkipToNextStage();
            for (int i = 0; i < 4; ++i)
            {
                var board = MakeBoard(1, 3m, voltmeterLamp: i == 2);
                board.RheostatOhms = 12;
                var eval = sim.EvaluateBoard(board);
                int correct = sim.GetCurrentFaultPreset().CorrectDiagnosisIndex;
                sim.AnswerFaultDiagnosis((correct + 1) % 3, out _);
                Assert.IsFalse(sim.ConfirmFaultFixed(board, eval, out _));
                Assert.AreEqual(i, sim.FaultFixedCount);
                sim.AnswerFaultDiagnosis(correct, out _);
                Assert.IsTrue(sim.ConfirmFaultFixed(board, eval, out var solution));
                StringAssert.Contains(i == 2 ? "1,5 V" : "0,13 A", solution.Value.Calculation);
            }
        }
    }
}
