using System;
using System.Collections.Generic;

namespace Bai25.Lab
{
    public struct BoardSnapshot
    {
        public bool HasBattery;
        public int BatteryIndex; // 0, 1, 2 hoặc -1 nếu chỉnh tay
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

    /// <summary>
    /// Máy trạng thái 8 cảnh, cấu hình tham số, đánh giá điều kiện ghi Bảng 25.1 & 25.2,
    /// lời giải động, 4 mạch hỏng, 3/4 câu hỏi trắc nghiệm và chấm điểm (C# thuần).
    /// </summary>
    public sealed class Lesson25Simulation
    {
        private readonly HashSet<LabDeviceKind> _inspectedDevices = new HashSet<LabDeviceKind>();
        private readonly Dictionary<ReportCellId, decimal> _recordedValues = new Dictionary<ReportCellId, decimal>();
        private readonly Dictionary<ReportCellId, SolutionEntry> _cellSolutions = new Dictionary<ReportCellId, SolutionEntry>();
        private readonly List<FaultCircuitPreset> _faultPresets = new List<FaultCircuitPreset>();
        private readonly List<QuizQuestion> _quizQuestions = new List<QuizQuestion>();
        private readonly Dictionary<int, int> _quizAnswers = new Dictionary<int, int>();

        public LessonParams Params { get; private set; } = new LessonParams();
        public LessonStage Stage { get; private set; } = LessonStage.EnterClass;
        public bool AreParamsLocked => Stage >= LessonStage.Stage1Guided;
        public LiveCircuitEvaluation LatestEvaluation { get; private set; }

        public int CurrentFaultIndex { get; private set; } // 0..3
        public int FaultFixedCount { get; private set; }
        public int CurrentQuizIndex { get; private set; } // 0..2
        public int QuizCorrectCount { get; private set; }
        public bool UsedHint { get; private set; }
        public int HintCount { get; private set; }
        public int HintPenaltyPoints { get; private set; }
        public bool IsStage1PendingAdvance { get; private set; }
        public bool IsCurrentFaultDiagnosed { get; private set; }
        public float ExperimentStartTime { get; private set; }
        public float ExperimentEndTime { get; private set; }

        public IReadOnlyCollection<LabDeviceKind> InspectedDevices => _inspectedDevices;
        public IReadOnlyDictionary<ReportCellId, decimal> RecordedValues => _recordedValues;
        public IReadOnlyList<FaultCircuitPreset> FaultPresets => _faultPresets;
        public IReadOnlyList<QuizQuestion> QuizQuestions => _quizQuestions;

        public event Action StageChanged;
        public event Action ParamsChanged;
        public event Action EquipmentInspected;
        public event Action<ReportCellId, decimal, SolutionEntry> CellRecorded;

        public Lesson25Simulation()
        {
            RebuildPresetsAndQuiz(shuffleQuiz: false);
        }

        public void ResetAll(float currentTimeSeconds = 0f)
        {
            ResetProgress(currentTimeSeconds);
            Stage = LessonStage.EnterClass;
            RebuildPresetsAndQuiz(shuffleQuiz: true);
            StageChanged?.Invoke();
        }

        /// <summary>
        /// Chơi lại bỏ qua Cảnh 0 và Cảnh 1: giữ tham số (vào thẳng Chặng 1) hoặc đổi tham số (vào Cảnh 2).
        /// </summary>
        public void Replay(bool keepParams, float currentTimeSeconds = 0f)
        {
            ResetProgress(currentTimeSeconds);
            Stage = keepParams ? LessonStage.Stage1Guided : LessonStage.ConfigureParams;
            RebuildPresetsAndQuiz(shuffleQuiz: true);
            StageChanged?.Invoke();
        }

        private void ResetProgress(float currentTimeSeconds)
        {
            _inspectedDevices.Clear();
            _recordedValues.Clear();
            _cellSolutions.Clear();
            _quizAnswers.Clear();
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
        }

        public void StartClass()
        {
            if (Stage == LessonStage.EnterClass)
            {
                Stage = LessonStage.InspectEquipment;
                StageChanged?.Invoke();
            }
        }

        public bool MarkEquipmentInspected(LabDeviceKind kind)
        {
            if (Stage != LessonStage.InspectEquipment)
            {
                return false;
            }

            if (kind != LabDeviceKind.Battery &&
                kind != LabDeviceKind.Switch &&
                kind != LabDeviceKind.Ammeter &&
                kind != LabDeviceKind.Voltmeter &&
                kind != LabDeviceKind.Lamp)
            {
                return false;
            }

            bool added = _inspectedDevices.Add(kind);
            if (added)
            {
                EquipmentInspected?.Invoke();
            }

            if (_inspectedDevices.Count >= 5)
            {
                Stage = LessonStage.ConfigureParams;
                StageChanged?.Invoke();
            }

            return added;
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

            if (!candidate.Validate(out error))
            {
                return false;
            }

            Params = candidate.Clone();
            RebuildPresetsAndQuiz();
            ParamsChanged?.Invoke();
            return true;
        }

        public void RestoreDefaultParameters()
        {
            if (AreParamsLocked)
            {
                return;
            }

            Params.ResetDefaults();
            RebuildPresetsAndQuiz();
            ParamsChanged?.Invoke();
        }

        public bool StartExperiment(float currentTimeSeconds, out string error)
        {
            if (!Params.Validate(out error))
            {
                return false;
            }

            ExperimentStartTime = currentTimeSeconds;
            Stage = LessonStage.Stage1Guided;
            RebuildPresetsAndQuiz();
            StageChanged?.Invoke();
            return true;
        }

        public void SkipToNextStage(float currentTimeSeconds = 0f)
        {
            switch (Stage)
            {
                case LessonStage.EnterClass:
                    Stage = LessonStage.InspectEquipment;
                    break;
                case LessonStage.InspectEquipment:
                    _inspectedDevices.Add(LabDeviceKind.Battery);
                    _inspectedDevices.Add(LabDeviceKind.Switch);
                    _inspectedDevices.Add(LabDeviceKind.Ammeter);
                    _inspectedDevices.Add(LabDeviceKind.Voltmeter);
                    _inspectedDevices.Add(LabDeviceKind.Lamp);
                    Stage = LessonStage.ConfigureParams;
                    break;
                case LessonStage.ConfigureParams:
                    ExperimentStartTime = currentTimeSeconds;
                    Stage = LessonStage.Stage1Guided;
                    break;
                case LessonStage.Stage1Guided:
                    Stage = LessonStage.Stage2Independent;
                    break;
                case LessonStage.Stage2Independent:
                    CurrentFaultIndex = 0;
                    Stage = LessonStage.Stage3FaultFinding;
                    break;
                case LessonStage.Stage3FaultFinding:
                    CurrentQuizIndex = 0;
                    Stage = LessonStage.Quiz;
                    break;
                case LessonStage.Quiz:
                    ExperimentEndTime = currentTimeSeconds;
                    Stage = LessonStage.Results;
                    break;
                case LessonStage.Results:
                    ResetAll(currentTimeSeconds);
                    return;
            }

            StageChanged?.Invoke();
        }

        public LiveCircuitEvaluation EvaluateBoard(BoardSnapshot s)
        {
            bool hasSeriesBridge1 = s.AmmeterAtPos1 || s.HasJumperAtPos1;
            bool hasSeriesBridge2 = s.AmmeterAtPos2 || s.HasJumperAtPos2;
            bool isSeriesClosed = s.HasBattery && s.HasLamp && s.SwitchClosed && hasSeriesBridge1 && hasSeriesBridge2;

            decimal rawCurrent = isSeriesClosed
                ? CircuitMath.CalculateRawCurrent(s.BatteryVolts, Params.LampResistanceOhms, s.RheostatOhms)
                : 0m;
            decimal roundedAmps = isSeriesClosed ? CircuitMath.RoundCurrent(rawCurrent) : 0m;

            decimal lampVolts = isSeriesClosed
                ? s.BatteryVolts * Params.LampResistanceOhms / (Params.LampResistanceOhms + s.RheostatOhms)
                : 0m;

            bool ammeterInstalled = s.AmmeterAtPos1 || s.AmmeterAtPos2;
            bool voltmeterInstalled = s.VoltmeterAtSource || s.VoltmeterAtLamp;

            decimal rawVoltmeter = 0m;
            if (s.VoltmeterAtSource && s.HasBattery)
            {
                rawVoltmeter = s.BatteryVolts;
            }
            else if (s.VoltmeterAtLamp && isSeriesClosed)
            {
                rawVoltmeter = lampVolts;
            }

            decimal roundedVolts = CircuitMath.RoundVoltage(rawVoltmeter);
            bool ammeterOver = ammeterInstalled && isSeriesClosed && rawCurrent > Params.AmmeterMaxAmps;
            bool voltmeterOver = voltmeterInstalled && rawVoltmeter > Params.VoltmeterMaxVolts;

            float brightness = CircuitMath.CalculateLampBrightness(rawCurrent, isSeriesClosed, Params.RatedLampCurrent);
            bool overRating = isSeriesClosed && s.BatteryVolts > LessonParams.RatedLampVolts;

            var eval = new LiveCircuitEvaluation
            {
                IsMainSeriesClosed = isSeriesClosed,
                RawCurrentAmps = rawCurrent,
                RoundedAmps = ammeterOver ? Params.AmmeterMaxAmps : roundedAmps,
                RawVoltmeterVolts = rawVoltmeter,
                RoundedVolts = voltmeterOver ? Params.VoltmeterMaxVolts : roundedVolts,
                LampBrightness = brightness,
                IsOverLampRating = overRating,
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
                eval.Reason = MeasurementEligibilityReason.EmptySlot;
                eval.StatusMessage = "Chưa có pin trong khe nguồn.";
                return;
            }

            if (!s.HasLamp)
            {
                eval.Reason = MeasurementEligibilityReason.MissingLamp;
                eval.StatusMessage = "Mạch chưa có bóng đèn.";
                return;
            }

            // Ưu tiên kiểm tra đo U nếu vôn kế đang lắp (và ở Chặng 2)
            if (Stage == LessonStage.Stage2Independent && (s.VoltmeterAtSource || s.VoltmeterAtLamp))
            {
                if (s.VoltmeterReversed)
                {
                    eval.Reason = MeasurementEligibilityReason.ReversedPolarity;
                    eval.StatusMessage = "Vôn kế đang ngược cực! Hãy mở K và bấm [R] xoay lại.";
                    return;
                }

                if (s.BatteryIndex != Params.VoltageBatteryIndexA && s.BatteryIndex != Params.VoltageBatteryIndexB)
                {
                    eval.Reason = MeasurementEligibilityReason.VoltageBatteryNotSelected;
                    eval.StatusMessage = "Bảng 25.2 chỉ ghi cho 2 mức pin đã chọn trong Cấu hình.";
                    return;
                }

                bool isFirstVoltBattery = s.BatteryIndex == Params.VoltageBatteryIndexA;
                if (s.VoltmeterAtSource)
                {
                    if (eval.IsVoltmeterOverScale)
                    {
                        eval.Reason = MeasurementEligibilityReason.OverScale;
                        eval.StatusMessage = $"Vượt thang vôn kế {LessonFormat.Volts(Params.VoltmeterMaxVolts)} V! Hãy đổi sang thang 15 V.";
                        return;
                    }

                    eval.CanRecord = true;
                    eval.TargetCell = isFirstVoltBattery ? ReportCellId.U_A_Source : ReportCellId.U_B_Source;
                    eval.RecordValue = eval.RoundedVolts;
                    eval.RecordUnit = "V";
                    eval.StatusMessage = $"Sẵn sàng ghi U nguồn = {LessonFormat.Volts(eval.RecordValue)} V.";
                    return;
                }

                // VoltmeterAtLamp
                if (!s.SwitchClosed || !eval.IsMainSeriesClosed)
                {
                    eval.Reason = MeasurementEligibilityReason.SwitchOpen;
                    eval.StatusMessage = "Cần đóng K (và lắp đủ dây nối ở A) thì vôn kế hai đầu đèn mới có số chỉ.";
                    return;
                }

                if (eval.IsVoltmeterOverScale)
                {
                    eval.Reason = MeasurementEligibilityReason.OverScale;
                    eval.StatusMessage = $"Vượt thang vôn kế {LessonFormat.Volts(Params.VoltmeterMaxVolts)} V! Hãy đổi sang thang 15 V.";
                    return;
                }

                eval.CanRecord = true;
                eval.TargetCell = isFirstVoltBattery ? ReportCellId.U_A_Lamp : ReportCellId.U_B_Lamp;
                eval.RecordValue = eval.RoundedVolts;
                eval.RecordUnit = "V";
                eval.StatusMessage = $"Sẵn sàng ghi U đèn = {LessonFormat.Volts(eval.RecordValue)} V.";
                return;
            }

            // Đo dòng I (Chặng 1 & Chặng 2)
            if (!s.AmmeterAtPos1 && !s.AmmeterAtPos2)
            {
                eval.Reason = MeasurementEligibilityReason.MissingAmmeter;
                eval.StatusMessage = "Chưa ghi được: hãy mắc ampe kế nối tiếp vào A (1) hoặc A (2) và đóng K.";
                return;
            }

            if (s.AmmeterReversed)
            {
                eval.Reason = MeasurementEligibilityReason.ReversedPolarity;
                eval.StatusMessage = "Ampe kế đang ngược cực! Hãy mở K và bấm [R] xoay lại.";
                return;
            }

            if (Stage == LessonStage.Stage1Guided && s.BatteryIndex != 0)
            {
                eval.Reason = MeasurementEligibilityReason.WrongBatteryForStage1;
                eval.StatusMessage = $"Chặng 1 dùng mức pin thấp nhất ({LessonFormat.Volts(Params.BatteryVolts[0])} V).";
                return;
            }

            if (!s.SwitchClosed || !eval.IsMainSeriesClosed)
            {
                eval.Reason = MeasurementEligibilityReason.SwitchOpen;
                eval.StatusMessage = "Chưa ghi được: hãy đóng K và nối dây dẫn vào vị trí A còn lại.";
                return;
            }

            if (eval.IsAmmeterOverScale)
            {
                eval.Reason = MeasurementEligibilityReason.OverScale;
                eval.StatusMessage =
                    $"I = {LessonFormat.Amps(eval.RawCurrentAmps)} A vượt thang {LessonFormat.Volts(Params.AmmeterMaxAmps)} A! Đổi sang thang 3 A.";
                return;
            }

            if (s.BatteryIndex < 0 || s.BatteryIndex > 2)
            {
                eval.Reason = MeasurementEligibilityReason.WrongBatteryForStage1;
                eval.StatusMessage = "Hãy chọn đúng 1 trong 3 mức pin của bài thực hành.";
                return;
            }

            eval.CanRecord = true;
            eval.TargetCell = ResolveCurrentCell(s.BatteryIndex, s.AmmeterAtPos1);
            eval.RecordValue = eval.RoundedAmps;
            eval.RecordUnit = "A";
            eval.StatusMessage = $"Sẵn sàng ghi I = {LessonFormat.Amps(eval.RecordValue)} A.";
        }

        public bool CommitCurrentMeasurement(out SolutionEntry? solution, float currentTimeSeconds = 0f, bool autoAdvance = true)
        {
            solution = null;
            LiveCircuitEvaluation eval = LatestEvaluation;
            if (!eval.CanRecord || eval.TargetCell == ReportCellId.None)
            {
                return false;
            }

            _recordedValues[eval.TargetCell] = eval.RecordValue;
            SolutionEntry built = BuildSolutionForCell(eval.TargetCell, eval.RecordValue);
            _cellSolutions[eval.TargetCell] = built;
            solution = built;

            CellRecorded?.Invoke(eval.TargetCell, eval.RecordValue, built);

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
                CurrentFaultIndex = 0;
                IsCurrentFaultDiagnosed = false;
                Stage = LessonStage.Stage3FaultFinding;
                StageChanged?.Invoke();
            }

            return true;
        }

        public void ConfirmAdvanceToStage2()
        {
            if (Stage == LessonStage.Stage1Guided && IsStage1PendingAdvance)
            {
                IsStage1PendingAdvance = false;
                Stage = LessonStage.Stage2Independent;
                StageChanged?.Invoke();
            }
        }

        public bool TryGetSolutionForCell(ReportCellId cellId, out SolutionEntry entry)
        {
            return _cellSolutions.TryGetValue(cellId, out entry);
        }

        public FaultCircuitPreset GetCurrentFaultPreset()
        {
            if (CurrentFaultIndex >= 0 && CurrentFaultIndex < _faultPresets.Count)
            {
                return _faultPresets[CurrentFaultIndex];
            }
            return null;
        }

        public bool IsCurrentFaultFixed(BoardSnapshot s, LiveCircuitEvaluation eval)
        {
            FaultCircuitPreset preset = GetCurrentFaultPreset();
            if (preset == null)
            {
                return false;
            }

            if (!eval.IsMainSeriesClosed || eval.LampBrightness <= 0.001f)
            {
                return false;
            }

            if (preset.Index == 2 && (!eval.IsAmmeterInstalled || eval.AmmeterReversed))
            {
                return false;
            }

            if (preset.Index == 3 && (!s.VoltmeterAtLamp || eval.VoltmeterReversed))
            {
                return false;
            }

            return true;
        }

        public bool ConfirmFaultFixed(BoardSnapshot s, LiveCircuitEvaluation eval, out SolutionEntry? solution)
        {
            solution = null;
            FaultCircuitPreset preset = GetCurrentFaultPreset();
            if (preset == null || !IsCurrentFaultFixed(s, eval))
            {
                return false;
            }

            FaultFixedCount++;
            solution = preset.FixedSolution;
            AdvanceFaultOrQuiz();
            return true;
        }

        public void SkipCurrentFault()
        {
            if (Stage == LessonStage.Stage3FaultFinding)
            {
                AdvanceFaultOrQuiz();
            }
        }

        public bool AnswerFaultDiagnosis(int optionIndex, out bool isCorrect)
        {
            FaultCircuitPreset preset = GetCurrentFaultPreset();
            if (preset == null || preset.DiagnosisOptions == null || optionIndex < 0 || optionIndex >= preset.DiagnosisOptions.Length)
            {
                isCorrect = false;
                return false;
            }

            isCorrect = optionIndex == preset.CorrectDiagnosisIndex;
            if (isCorrect)
            {
                IsCurrentFaultDiagnosed = true;
            }
            return true;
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

        public QuizQuestion GetCurrentQuizQuestion()
        {
            if (CurrentQuizIndex >= 0 && CurrentQuizIndex < _quizQuestions.Count)
            {
                return _quizQuestions[CurrentQuizIndex];
            }
            return null;
        }

        public bool AnswerCurrentQuiz(int optionIndex, float currentTimeSeconds, out bool isCorrect, out string explanation)
        {
            QuizQuestion q = GetCurrentQuizQuestion();
            if (q == null)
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
                if (isCorrect)
                {
                    QuizCorrectCount++;
                }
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

        /// <summary>
        /// Mức 1 miễn phí (tránh ngại bấm gợi ý); từ mức 2 trở đi mỗi lần trừ 3 điểm (tối đa mất 10 điểm).
        /// </summary>
        public void RegisterHintUsed(int level = 1)
        {
            UsedHint = true;
            HintCount++;
            if (level >= 2)
            {
                HintPenaltyPoints = Math.Min(10, HintPenaltyPoints + 3);
            }
        }

        public LessonScoreBreakdown CalculateScore()
        {
            float elapsed = Math.Max(0f, ExperimentEndTime - ExperimentStartTime);
            return new LessonScoreBreakdown
            {
                TableScore = Math.Min(10, _recordedValues.Count) * 4,
                FaultScore = Math.Min(4, FaultFixedCount) * 6,
                QuizScore = Math.Min(3, QuizCorrectCount) * 6,
                NoHintBonus = Math.Max(0, 10 - HintPenaltyPoints),
                SpeedBonus = elapsed <= 480f ? 8 : 0,
                ElapsedSeconds = elapsed,
                HintCount = HintCount
            };
        }

        private SolutionEntry BuildSolutionForCell(ReportCellId cellId, decimal value)
        {
            decimal r = Params.LampResistanceOhms;
            switch (cellId)
            {
                case ReportCellId.I_B0_Pos1:
                case ReportCellId.I_B1_Pos1:
                case ReportCellId.I_B2_Pos1:
                {
                    int b = cellId == ReportCellId.I_B0_Pos1 ? 0 : (cellId == ReportCellId.I_B1_Pos1 ? 1 : 2);
                    decimal u = Params.BatteryVolts[b];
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
                    decimal u = Params.BatteryVolts[b];
                    return new SolutionEntry(
                        $"Bảng 25.1 – Vị trí (2), Pin {LessonFormat.Volts(u)} V",
                        $"cùng pin {LessonFormat.Volts(u)} V ở vị trí (2) sau đèn.",
                        $"I tại (2) = I tại (1) = {LessonFormat.Volts(u)} / {LessonFormat.Ohms(r)} ≈ {LessonFormat.Amps(value)} A.",
                        "Trong mạch nối tiếp, cường độ dòng điện như nhau tại mọi điểm.");
                }
                case ReportCellId.U_A_Source:
                case ReportCellId.U_B_Source:
                {
                    int b = cellId == ReportCellId.U_A_Source ? Params.VoltageBatteryIndexA : Params.VoltageBatteryIndexB;
                    decimal u = Params.BatteryVolts[b];
                    return new SolutionEntry(
                        $"Bảng 25.2 – U nguồn, Pin {LessonFormat.Volts(u)} V",
                        $"hiệu điện thế hai cực nguồn pin {LessonFormat.Volts(u)} V.",
                        $"Vôn kế mắc song song hai cực pin chỉ {LessonFormat.Volts(value)} V.",
                        "Số chỉ bằng hiệu điện thế định mức ghi trên pin (kể cả khi K mở).");
                }
                case ReportCellId.U_A_Lamp:
                case ReportCellId.U_B_Lamp:
                {
                    int b = cellId == ReportCellId.U_A_Lamp ? Params.VoltageBatteryIndexA : Params.VoltageBatteryIndexB;
                    decimal u = Params.BatteryVolts[b];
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

        private void RebuildPresetsAndQuiz(bool shuffleQuiz = false)
        {
            decimal u0 = Params.BatteryVolts[0];
            decimal u1 = Params.BatteryVolts[1];
            decimal u2 = Params.BatteryVolts[2];
            decimal r = Params.LampResistanceOhms;
            decimal i0 = CircuitMath.RoundCurrent(CircuitMath.CalculateRawCurrent(u0, r, 0m));
            decimal i1 = CircuitMath.RoundCurrent(CircuitMath.CalculateRawCurrent(u1, r, 0m));
            decimal i2 = CircuitMath.RoundCurrent(CircuitMath.CalculateRawCurrent(u2, r, 0m));

            _faultPresets.Clear();
            _faultPresets.Add(new FaultCircuitPreset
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
                FixedSolution = new SolutionEntry(
                    "Đã sửa Mạch 1",
                    "kiểm tra trạng thái công tắc K.",
                    $"Mạch kín cho dòng I = {LessonFormat.Volts(u1)} / {LessonFormat.Ohms(r)} ≈ {LessonFormat.Amps(i1)} A.",
                    "Mạch hở thì I = 0; đóng K để mạch kín thì đèn sáng.")
            });

            _faultPresets.Add(new FaultCircuitPreset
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
                FixedSolution = new SolutionEntry(
                    "Đã sửa Mạch 2",
                    "đảo lại chiều cực của Ampe kế.",
                    $"Chốt (+) về phía cực (+) pin giúp kim chỉ đúng +{LessonFormat.Amps(i1)} A.",
                    "Dòng điện phải đi vào chốt (+) và ra ở chốt (−) của ampe kế.")
            });

            _faultPresets.Add(new FaultCircuitPreset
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
                FixedSolution = new SolutionEntry(
                    "Đã sửa Mạch 3",
                    "đảo lại chiều cực của Vôn kế.",
                    $"Vôn kế chỉ đúng hiệu điện thế hai đầu đèn U = {LessonFormat.Volts(u1)} V.",
                    "Chốt (+) của vôn kế phải nối về phía cực dương của nguồn.")
            });

            _faultPresets.Add(new FaultCircuitPreset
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
                FixedSolution = new SolutionEntry(
                    "Đã sửa Mạch 4",
                    "lắp lại bóng đèn vào ô đèn trên bảng mạch.",
                    $"Mạch kín, I = {LessonFormat.Volts(u1)} / {LessonFormat.Ohms(r)} ≈ {LessonFormat.Amps(i1)} A.",
                    "Thiếu bóng đèn thì mạch hở (I = 0); lắp đủ thiết bị mạch mới hoạt động.")
            });

            var pool = new List<QuizQuestion>
            {
                new QuizQuestion
                {
                    Id = 1,
                    Prompt = $"Với bóng đèn {LessonFormat.Ohms(r)} Ω, ampe kế mắc nối tiếp ở vị trí (1) và (2) cho số chỉ thế nào?",
                    Options = new[]
                    {
                        "Vị trí (1) lớn hơn.",
                        "Vị trí (2) lớn hơn.",
                        "Bằng nhau.",
                        "Phụ thuộc màu dây."
                    },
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

            _quizQuestions.Clear();
            if (!shuffleQuiz)
            {
                for (int i = 0; i < 3; i++)
                {
                    _quizQuestions.Add(FormatQuestionOptions(pool[i], i + 1, shuffleOptions: false, null));
                }
                return;
            }

            var rng = new Random();
            for (int i = pool.Count - 1; i > 0; i--)
            {
                int j = rng.Next(i + 1);
                var tmp = pool[i];
                pool[i] = pool[j];
                pool[j] = tmp;
            }

            for (int i = 0; i < 3; i++)
            {
                _quizQuestions.Add(FormatQuestionOptions(pool[i], i + 1, shuffleOptions: true, rng));
            }
        }

        private static QuizQuestion FormatQuestionOptions(QuizQuestion src, int number, bool shuffleOptions, Random rng)
        {
            string[] letters = { "A", "B", "C", "D" };
            var indices = new[] { 0, 1, 2, 3 };
            if (shuffleOptions && rng != null)
            {
                for (int i = indices.Length - 1; i > 0; i--)
                {
                    int j = rng.Next(i + 1);
                    int tmp = indices[i];
                    indices[i] = indices[j];
                    indices[j] = tmp;
                }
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
    }
}
