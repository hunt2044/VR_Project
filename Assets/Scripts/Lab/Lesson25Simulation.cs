using System;
using System.Collections.Generic;

namespace Bai25.Lab
{
    public struct BoardSnapshot
    {
        public bool HasBattery;
        public int BatteryIndex;
        public decimal BatteryVolts;
        public bool HasLamp;
        public bool SwitchClosed;
        public decimal RheostatOhms;

        public bool AmmeterAtPos1;
        public bool AmmeterAtPos2;
        public bool AmmeterReversed;
        public bool HasJumperAtPos1;
        public bool HasJumperAtPos2;

        public bool VoltmeterAtSource;
        public bool VoltmeterAtLamp;
        public bool VoltmeterReversed;
    }

    public struct LiveCircuitEvaluation
    {
        public BoardSnapshot Board;
        public bool IsMainSeriesClosed;
        public decimal RawCurrentAmps;
        public decimal RoundedAmps;
        public decimal RawVoltmeterVolts;
        public decimal RoundedVolts;
        public float LampBrightness;
        public bool IsOverLampRating;
        public bool IsAmmeterInstalled;
        public bool IsAmmeterOverScale;
        public bool IsVoltmeterInstalled;
        public bool IsVoltmeterOverScale;
        public bool AmmeterReversed;
        public bool VoltmeterReversed;

        public bool CanRecord;
        public ReportCellId TargetCell;
        public decimal RecordValue;
        public string RecordUnit;
        public MeasurementEligibilityReason Reason;
        public string StatusMessage;
    }

    public sealed class Lesson25Simulation
    {
        private readonly Dictionary<ReportCellId, decimal> _recordedValues = new Dictionary<ReportCellId, decimal>();
        private readonly Dictionary<ReportCellId, BoardSnapshot> _recordedConditions = new();
        private readonly Dictionary<ReportCellId, SolutionEntry> _cellSolutions = new Dictionary<ReportCellId, SolutionEntry>();
        private readonly List<FaultCircuitPreset> _faultPresets = new List<FaultCircuitPreset>();
        private readonly List<QuizQuestion> _quizQuestions = new List<QuizQuestion>();
        private readonly Dictionary<int, int> _quizAnswers = new Dictionary<int, int>();
        private readonly HashSet<(int fault, int level)> _seenHints = new();

        public LessonParams Params { get; private set; } = new LessonParams();
        public LessonStage Stage { get; private set; } = LessonStage.ConfigureParams;
        public bool AreParamsLocked => Stage >= LessonStage.Stage1Guided;
        public LiveCircuitEvaluation LatestEvaluation { get; private set; }

        public int CurrentFaultIndex { get; private set; }
        public int FaultFixedCount { get; private set; }
        public int CurrentQuizIndex { get; private set; }
        public int QuizCorrectCount { get; private set; }
        public bool UsedHint { get; private set; }
        public int HintCount { get; private set; }
        public int HintPenaltyPoints { get; private set; }
        public bool IsStage1PendingAdvance { get; private set; }
        public bool IsCurrentFaultDiagnosed { get; private set; }
        public float ExperimentStartTime { get; private set; }
        public float ExperimentEndTime { get; private set; }

        public IReadOnlyDictionary<ReportCellId, decimal> RecordedValues => _recordedValues;
        public IReadOnlyList<FaultCircuitPreset> FaultPresets => _faultPresets;
        public IReadOnlyList<QuizQuestion> QuizQuestions => _quizQuestions;

        public event Action StageChanged;
        public event Action ProgressReset;
        public event Action ParamsChanged;
        public event Action<ReportCellId, decimal, SolutionEntry> CellRecorded;

        public Lesson25Simulation()
        {
            RebuildPresetsAndQuiz(shuffleQuiz: false);
        }

        public void ResetAll(float currentTimeSeconds = 0f)
        {
            Replay(false, currentTimeSeconds);
        }

        public void Replay(bool keepParams, float currentTimeSeconds = 0f)
        {
            ResetProgress(currentTimeSeconds);
            Stage = keepParams ? LessonStage.Stage1Guided : LessonStage.ConfigureParams;
            RebuildPresetsAndQuiz(shuffleQuiz: true);
            StageChanged?.Invoke();
        }

        public bool ApplyParameters(LessonParams candidate, out string error)
        {
            if (AreParamsLocked)
            {
                error = "Tham số đã khóa sau khi bắt đầu thí nghiệm. Bấm Chơi lại để đổi.";
                return false;
            }
            if (candidate == null)
            {
                error = "Tham số không hợp lệ.";
                return false;
            }
            if (!candidate.Validate(out error)) return false;

            Params = candidate.Clone();
            RebuildPresetsAndQuiz();
            ParamsChanged?.Invoke();
            return true;
        }

        public void RestoreDefaultParameters()
        {
            if (AreParamsLocked) return;
            Params.ResetDefaults();
            RebuildPresetsAndQuiz();
            ParamsChanged?.Invoke();
        }

        public bool StartExperiment(float currentTimeSeconds, out string error)
        {
            if (!Params.Validate(out error)) return false;
            ExperimentStartTime = currentTimeSeconds;
            Stage = LessonStage.Stage1Guided;
            RebuildPresetsAndQuiz(shuffleQuiz: true);
            StageChanged?.Invoke();
            return true;
        }

#if UNITY_EDITOR
        // Test setup only. Players progress through measurements, repairs and quiz answers.
        public void SkipToNextStage(float currentTimeSeconds = 0f)
        {
            switch (Stage)
            {
                case LessonStage.ConfigureParams: ExperimentStartTime = currentTimeSeconds; Stage = LessonStage.Stage1Guided; break;
                case LessonStage.Stage1Guided: Stage = LessonStage.Stage2Independent; break;
                case LessonStage.Stage2Independent: CurrentFaultIndex = 0; Stage = LessonStage.Stage3FaultFinding; break;
                case LessonStage.Stage3FaultFinding: CurrentQuizIndex = 0; Stage = LessonStage.Quiz; break;
                case LessonStage.Quiz: ExperimentEndTime = currentTimeSeconds; Stage = LessonStage.Results; break;
                case LessonStage.Results: ResetAll(currentTimeSeconds); return;
            }

            StageChanged?.Invoke();
        }

#endif

        public LiveCircuitEvaluation EvaluateBoard(BoardSnapshot s)
        {
            bool isSeriesClosed = s.HasBattery && s.HasLamp && s.SwitchClosed &&
                                  (s.AmmeterAtPos1 || s.HasJumperAtPos1) &&
                                  (s.AmmeterAtPos2 || s.HasJumperAtPos2);

            decimal rawCurrent = isSeriesClosed
                ? CircuitMath.CalculateRawCurrent(s.BatteryVolts, Params.LampResistanceOhms, s.RheostatOhms)
                : 0m;
            decimal lampVolts = isSeriesClosed
                ? s.BatteryVolts * Params.LampResistanceOhms / (Params.LampResistanceOhms + s.RheostatOhms)
                : 0m;

            decimal rawVoltmeter = s.VoltmeterAtSource && s.HasBattery ? s.BatteryVolts :
                                   s.VoltmeterAtLamp && isSeriesClosed ? lampVolts : 0m;

            bool ammeterInstalled = s.AmmeterAtPos1 || s.AmmeterAtPos2;
            bool voltmeterInstalled = s.VoltmeterAtSource || s.VoltmeterAtLamp;
            bool ammeterOver = ammeterInstalled && isSeriesClosed && rawCurrent > Params.AmmeterMaxAmps;
            bool voltmeterOver = voltmeterInstalled && rawVoltmeter > Params.VoltmeterMaxVolts;

            var eval = new LiveCircuitEvaluation
            {
                Board = s,
                IsMainSeriesClosed = isSeriesClosed,
                RawCurrentAmps = rawCurrent,
                RoundedAmps = ammeterOver ? Params.AmmeterMaxAmps : (isSeriesClosed ? CircuitMath.RoundCurrent(rawCurrent) : 0m),
                RawVoltmeterVolts = rawVoltmeter,
                RoundedVolts = voltmeterOver ? Params.VoltmeterMaxVolts : CircuitMath.RoundVoltage(rawVoltmeter),
                LampBrightness = CircuitMath.CalculateLampBrightness(rawCurrent, isSeriesClosed, Params.RatedLampCurrent),
                IsOverLampRating = lampVolts > LessonParams.RatedLampVolts,
                IsAmmeterInstalled = ammeterInstalled,
                IsAmmeterOverScale = ammeterOver,
                IsVoltmeterInstalled = voltmeterInstalled,
                IsVoltmeterOverScale = voltmeterOver,
                AmmeterReversed = ammeterInstalled && s.AmmeterReversed,
                VoltmeterReversed = voltmeterInstalled && s.VoltmeterReversed
            };

            DetermineRecordEligibility(s, ref eval);
            LatestEvaluation = eval;
            return eval;
        }

        public bool CommitCurrentMeasurement(out SolutionEntry? solution, float currentTimeSeconds = 0f, bool autoAdvance = true)
        {
            solution = null;
            LiveCircuitEvaluation eval = LatestEvaluation;
            if (!eval.CanRecord || eval.TargetCell == ReportCellId.None) return false;

            _recordedValues[eval.TargetCell] = eval.RecordValue;
            _recordedConditions[eval.TargetCell] = eval.Board;
            SolutionEntry built = LessonScoring.BuildSolutionForCell(Params, eval);
            _cellSolutions[eval.TargetCell] = built;
            solution = built;
            CellRecorded?.Invoke(eval.TargetCell, eval.RecordValue, built);

            TryAdvanceAfterCommit(autoAdvance);
            return true;
        }

        public bool CommitWithStudentReading(
            decimal studentReading,
            out bool isWithinTolerance,
            out string feedback,
            out SolutionEntry? solution,
            float currentTimeSeconds = 0f,
            bool autoAdvance = true)
        {
            solution = null;
            isWithinTolerance = false;
            LiveCircuitEvaluation eval = LatestEvaluation;
            if (!eval.CanRecord || eval.TargetCell == ReportCellId.None)
            {
                feedback = eval.StatusMessage;
                return false;
            }

            bool isCurrent = eval.TargetCell <= ReportCellId.I_B2_Pos2;
            decimal tolerance = isCurrent ? 0.02m : 0.1m;
            if (studentReading < 0m)
            {
                feedback = "Số đo không được âm. Hãy kiểm tra cực của đồng hồ.";
                return false;
            }
            decimal diff = Math.Abs(studentReading - eval.RecordValue);
            if (diff > tolerance)
            {
                string limit = isCurrent ? $"{LessonFormat.Amps(tolerance)} A" : $"{LessonFormat.Volts(tolerance)} V";
                feedback = $"Số em nhập lệch quá ±{limit}. Quan sát lại kim đồng hồ nhé!";
                return false;
            }

            isWithinTolerance = true;
            feedback = isCurrent
                ? $"Đọc đúng! Đã ghi {LessonFormat.Amps(eval.RecordValue)} A."
                : $"Đọc đúng! Đã ghi {LessonFormat.Volts(eval.RecordValue)} V.";
            return CommitCurrentMeasurement(out solution, currentTimeSeconds, autoAdvance);
        }

        public void ConfirmAdvanceToStage2()
        {
            if (Stage != LessonStage.Stage1Guided || !IsStage1PendingAdvance) return;
            IsStage1PendingAdvance = false;
            Stage = LessonStage.Stage2Independent;
            StageChanged?.Invoke();
        }

        public bool TryGetSolutionForCell(ReportCellId cellId, out SolutionEntry entry)
            => _cellSolutions.TryGetValue(cellId, out entry);

        public FaultCircuitPreset GetCurrentFaultPreset()
            => CurrentFaultIndex >= 0 && CurrentFaultIndex < _faultPresets.Count ? _faultPresets[CurrentFaultIndex] : null;

        public bool IsCurrentFaultFixed(BoardSnapshot s, LiveCircuitEvaluation eval)
        {
            FaultCircuitPreset preset = GetCurrentFaultPreset();
            if (Stage != LessonStage.Stage3FaultFinding || !IsCurrentFaultDiagnosed || preset == null ||
                !eval.IsMainSeriesClosed || eval.LampBrightness <= 0.001f ||
                eval.AmmeterReversed || eval.VoltmeterReversed ||
                eval.IsAmmeterOverScale || eval.IsVoltmeterOverScale) return false;
            if (preset.Index == 2 && !eval.IsAmmeterInstalled) return false;
            if (preset.Index == 3 && !s.VoltmeterAtLamp) return false;
            return true;
        }

        public bool ConfirmFaultFixed(BoardSnapshot s, LiveCircuitEvaluation eval, out SolutionEntry? solution)
        {
            solution = null;
            FaultCircuitPreset preset = GetCurrentFaultPreset();
            if (preset == null || !IsCurrentFaultFixed(s, eval)) return false;

            FaultFixedCount++;
            solution = preset.BuildSolution(eval);
            AdvanceFaultOrQuiz();
            return true;
        }

        public void SkipCurrentFault()
        {
            if (Stage == LessonStage.Stage3FaultFinding) AdvanceFaultOrQuiz();
        }

        public bool AnswerFaultDiagnosis(int optionIndex, out bool isCorrect)
        {
            FaultCircuitPreset preset = GetCurrentFaultPreset();
            if (Stage != LessonStage.Stage3FaultFinding || preset == null || preset.DiagnosisOptions == null || optionIndex < 0 || optionIndex >= preset.DiagnosisOptions.Length)
            {
                isCorrect = false;
                return false;
            }

            isCorrect = optionIndex == preset.CorrectDiagnosisIndex;
            IsCurrentFaultDiagnosed = isCorrect;
            return true;
        }

        public QuizQuestion GetCurrentQuizQuestion()
            => CurrentQuizIndex >= 0 && CurrentQuizIndex < _quizQuestions.Count ? _quizQuestions[CurrentQuizIndex] : null;

        public bool AnswerCurrentQuiz(int optionIndex, float currentTimeSeconds, out bool isCorrect, out string explanation)
        {
            QuizQuestion q = GetCurrentQuizQuestion();
            if (Stage != LessonStage.Quiz || q == null || optionIndex < 0 || optionIndex >= q.Options.Length)
            {
                isCorrect = false;
                explanation = string.Empty;
                return false;
            }

            isCorrect = optionIndex == q.CorrectIndex;
            explanation = q.Explanation;
            if (!_quizAnswers.ContainsKey(CurrentQuizIndex))
            {
                _quizAnswers[CurrentQuizIndex] = optionIndex;
                if (isCorrect) QuizCorrectCount++;
            }

            CurrentQuizIndex++;
            if (CurrentQuizIndex >= _quizQuestions.Count)
            {
                ExperimentEndTime = currentTimeSeconds;
                Stage = LessonStage.Results;
                StageChanged?.Invoke();
            }

            return true;
        }

        // Both measurement stages share the same hints. Each fault has its own set.
        public void RegisterHintUsed(int level = 1)
        {
            int fault = Stage == LessonStage.Stage3FaultFinding ? CurrentFaultIndex : -1;
            if (level < 1 || level > 3 || !_seenHints.Add((fault, level))) return;
            UsedHint = true;
            HintCount++;
            if (level >= 2) HintPenaltyPoints = Math.Min(10, HintPenaltyPoints + 3);
        }

        public LessonScoreBreakdown CalculateScore()
            => LessonScoring.CalculateScore(
                _recordedValues.Count,
                FaultFixedCount,
                QuizCorrectCount,
                HintPenaltyPoints,
                HintCount,
                ExperimentEndTime - ExperimentStartTime,
                skippedFault: CurrentFaultIndex > FaultFixedCount);

        private void ResetProgress(float currentTimeSeconds)
        {
            LatestEvaluation = default;
            _recordedValues.Clear();
            _recordedConditions.Clear();
            _cellSolutions.Clear();
            _quizAnswers.Clear();
            _seenHints.Clear();
            CurrentFaultIndex = 0;
            FaultFixedCount = 0;
            CurrentQuizIndex = 0;
            QuizCorrectCount = 0;
            UsedHint = false;
            HintCount = 0;
            HintPenaltyPoints = 0;
            IsStage1PendingAdvance = false;
            IsCurrentFaultDiagnosed = false;
            ExperimentStartTime = currentTimeSeconds;
            ExperimentEndTime = currentTimeSeconds;
            ProgressReset?.Invoke();
        }

        private void DetermineRecordEligibility(BoardSnapshot s, ref LiveCircuitEvaluation eval)
        {
            if (Stage != LessonStage.Stage1Guided && Stage != LessonStage.Stage2Independent)
            {
                eval.CanRecord = false;
                eval.TargetCell = ReportCellId.None;
                eval.Reason = MeasurementEligibilityReason.None;
                eval.StatusMessage = string.Empty;
                return;
            }
            if (!s.HasBattery)
            {
                SetIneligible(ref eval, MeasurementEligibilityReason.EmptySlot, "Chưa có pin trong khe nguồn.");
                return;
            }
            if (s.BatteryVolts <= 0m)
            {
                SetIneligible(ref eval, MeasurementEligibilityReason.ZeroSupply, "Hãy tăng điện áp pin lên trên 0 V trước khi ghi.");
                return;
            }
            bool measuringSource = Stage == LessonStage.Stage2Independent && s.VoltmeterAtSource;
            if (!s.HasLamp && !measuringSource)
            {
                SetIneligible(ref eval, MeasurementEligibilityReason.MissingLamp, "Mạch chưa có bóng đèn.");
                return;
            }

            if (Stage == LessonStage.Stage2Independent && (s.VoltmeterAtSource || s.VoltmeterAtLamp))
            {
                EvaluateVoltmeterEligibility(s, ref eval);
                return;
            }

            EvaluateAmmeterEligibility(s, ref eval);
        }

        private void EvaluateVoltmeterEligibility(BoardSnapshot s, ref LiveCircuitEvaluation eval)
        {
            if (s.VoltmeterReversed)
            {
                SetIneligible(ref eval, MeasurementEligibilityReason.ReversedPolarity,
                    "Vôn kế đang ngược cực! Hãy mở K và bấm [R] xoay lại.");
                return;
            }
            if (s.BatteryIndex != Params.VoltageBatteryIndexA && s.BatteryIndex != Params.VoltageBatteryIndexB)
            {
                SetIneligible(ref eval, MeasurementEligibilityReason.VoltageBatteryNotSelected,
                    "Bảng 25.2 chỉ ghi cho 2 mức pin đã chọn trong Cấu hình.");
                return;
            }
            if (s.VoltmeterAtLamp && (!s.SwitchClosed || !eval.IsMainSeriesClosed))
            {
                SetIneligible(ref eval, MeasurementEligibilityReason.SwitchOpen,
                    "Cần đóng K (và lắp đủ dây nối ở A) thì vôn kế hai đầu đèn mới có số chỉ.");
                return;
            }
            // A lamp reading must also allow its source to be measured on the locked scale.
            if (s.BatteryVolts > Params.VoltmeterMaxVolts)
            {
                SetIneligible(ref eval, MeasurementEligibilityReason.OverScale,
                    $"Hãy giảm điện áp pin xuống tối đa {LessonFormat.Volts(Params.VoltmeterMaxVolts)} V để đo được cả nguồn và đèn.");
                return;
            }

            bool isFirst = s.BatteryIndex == Params.VoltageBatteryIndexA;
            var source = isFirst ? ReportCellId.U_A_Source : ReportCellId.U_B_Source;
            var lamp = isFirst ? ReportCellId.U_A_Lamp : ReportCellId.U_B_Lamp;
            var other = s.VoltmeterAtSource ? lamp : source;
            if (_recordedConditions.TryGetValue(other, out var previous) && s.BatteryVolts != previous.BatteryVolts)
            {
                SetIneligible(ref eval, MeasurementEligibilityReason.DifferentConditions,
                    $"Đặt pin về {LessonFormat.Volts(previous.BatteryVolts)} V để so sánh U nguồn và U đèn.");
                return;
            }
            if (HasDuplicateSupply(s, voltageTable: true, ref eval)) return;
            eval.CanRecord = true;
            eval.TargetCell = s.VoltmeterAtSource ? source : lamp;
            eval.RecordValue = eval.RoundedVolts;
            eval.RecordUnit = "V";
            eval.StatusMessage = s.VoltmeterAtSource
                ? $"Sẵn sàng ghi U nguồn = {LessonFormat.Volts(eval.RecordValue)} V."
                : $"Sẵn sàng ghi U đèn = {LessonFormat.Volts(eval.RecordValue)} V.";
        }

        private void EvaluateAmmeterEligibility(BoardSnapshot s, ref LiveCircuitEvaluation eval)
        {
            if (!s.AmmeterAtPos1 && !s.AmmeterAtPos2)
            {
                SetIneligible(ref eval, MeasurementEligibilityReason.MissingAmmeter,
                    "Chưa ghi được: hãy mắc ampe kế nối tiếp vào A (1) hoặc A (2) và đóng K.");
                return;
            }
            if (s.AmmeterReversed)
            {
                SetIneligible(ref eval, MeasurementEligibilityReason.ReversedPolarity,
                    "Ampe kế đang ngược cực! Hãy mở K và bấm [R] xoay lại.");
                return;
            }
            if (Stage == LessonStage.Stage1Guided && s.BatteryIndex != 0)
            {
                SetIneligible(ref eval, MeasurementEligibilityReason.WrongBatteryForStage1,
                    "Chặng 1 dùng pin thứ nhất trong Bảng 25.1.");
                return;
            }
            if (!s.SwitchClosed || !eval.IsMainSeriesClosed)
            {
                SetIneligible(ref eval, MeasurementEligibilityReason.SwitchOpen,
                    "Chưa ghi được: hãy đóng K và nối dây dẫn vào vị trí A còn lại.");
                return;
            }
            if (eval.IsAmmeterOverScale)
            {
                SetIneligible(ref eval, MeasurementEligibilityReason.OverScale,
                    $"Vượt thang {LessonFormat.Volts(Params.AmmeterMaxAmps)} A. Hãy giảm điện áp pin hoặc tăng biến trở.");
                return;
            }
            if (s.BatteryIndex < 0 || s.BatteryIndex > 2)
            {
                SetIneligible(ref eval, MeasurementEligibilityReason.WrongBatteryForStage1,
                    "Hãy chọn đúng 1 trong 3 mức pin của bài thực hành.");
                return;
            }

            // Compare both ammeter positions at the same supply and resistance,
            // even if two different conditions round to the same displayed reading.
            var other = ResolveCurrentCell(s.BatteryIndex, !s.AmmeterAtPos1);
            if (_recordedConditions.TryGetValue(other, out BoardSnapshot previous) &&
                (previous.BatteryVolts != s.BatteryVolts || previous.RheostatOhms != s.RheostatOhms))
            {
                SetIneligible(ref eval, MeasurementEligibilityReason.DifferentConditions,
                    $"Để so sánh với A({(s.AmmeterAtPos1 ? 2 : 1)}), đặt pin về {LessonFormat.Volts(previous.BatteryVolts)} V " +
                    $"và biến trở về {LessonFormat.Ohms(previous.RheostatOhms)} Ω.");
                return;
            }

            if (HasDuplicateSupply(s, voltageTable: false, ref eval)) return;
            eval.CanRecord = true;
            eval.TargetCell = ResolveCurrentCell(s.BatteryIndex, s.AmmeterAtPos1);
            eval.RecordValue = eval.RoundedAmps;
            eval.RecordUnit = "A";
            eval.StatusMessage = $"Sẵn sàng ghi I = {LessonFormat.Amps(eval.RecordValue)} A.";
        }

        private bool HasDuplicateSupply(BoardSnapshot board, bool voltageTable, ref LiveCircuitEvaluation eval)
        {
            foreach (var entry in _recordedConditions)
            {
                if ((entry.Key >= ReportCellId.U_A_Source) != voltageTable) continue;
                var previous = entry.Value;
                if (previous.BatteryIndex == board.BatteryIndex || previous.BatteryVolts != board.BatteryVolts) continue;
                SetIneligible(ref eval, MeasurementEligibilityReason.DifferentConditions,
                    $"Pin {previous.BatteryIndex + 1} đã dùng mức {LessonFormat.Volts(board.BatteryVolts)} V trong bảng này. Hãy chọn mức điện áp khác.");
                return true;
            }
            return false;
        }

        private void TryAdvanceAfterCommit(bool autoAdvance)
        {
            if (Stage == LessonStage.Stage1Guided &&
                _recordedValues.ContainsKey(ReportCellId.I_B0_Pos1) &&
                _recordedValues.ContainsKey(ReportCellId.I_B0_Pos2))
            {
                if (autoAdvance)
                {
                    Stage = LessonStage.Stage2Independent;
                    StageChanged?.Invoke();
                }
                else
                {
                    IsStage1PendingAdvance = true;
                }
            }
            else if (Stage == LessonStage.Stage2Independent && _recordedValues.Count >= 10)
            {
                LatestEvaluation = default;
                CurrentFaultIndex = 0;
                IsCurrentFaultDiagnosed = false;
                Stage = LessonStage.Stage3FaultFinding;
                StageChanged?.Invoke();
            }
        }

        private void AdvanceFaultOrQuiz()
        {
            CurrentFaultIndex++;
            IsCurrentFaultDiagnosed = false;
            if (CurrentFaultIndex >= _faultPresets.Count)
            {
                CurrentQuizIndex = 0;
                Stage = LessonStage.Quiz;
            }
            StageChanged?.Invoke();
        }

        private void RebuildPresetsAndQuiz(bool shuffleQuiz = false)
        {
            _faultPresets.Clear();
            _faultPresets.AddRange(LessonPresets.BuildFaultPresets(Params));
            _quizQuestions.Clear();
            _quizQuestions.AddRange(LessonPresets.BuildQuiz(Params, shuffleQuiz));
        }

        private static void SetIneligible(ref LiveCircuitEvaluation eval, MeasurementEligibilityReason reason, string message)
        {
            eval.Reason = reason;
            eval.StatusMessage = message;
        }

        private static ReportCellId ResolveCurrentCell(int batteryIndex, bool isPos1)
        {
            if (isPos1)
            {
                return batteryIndex == 0 ? ReportCellId.I_B0_Pos1 :
                       batteryIndex == 1 ? ReportCellId.I_B1_Pos1 : ReportCellId.I_B2_Pos1;
            }
            return batteryIndex == 0 ? ReportCellId.I_B0_Pos2 :
                   batteryIndex == 1 ? ReportCellId.I_B1_Pos2 : ReportCellId.I_B2_Pos2;
        }
    }
}
