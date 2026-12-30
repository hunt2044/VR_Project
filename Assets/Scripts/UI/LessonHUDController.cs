using Bai25.Interaction;
using Bai25.Lab;
using Bai25.Player;
using Bai25.VR;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace Bai25.UI
{
    public sealed class LessonHUDController : MonoBehaviour
    {
        private LabBenchController _bench;
        private LabInteractor _interactor;
        private VRClassroomProps _classroom;
        private FirstPersonController _player;
        private CrosshairHUD _crosshair;
        private Lesson25Simulation _sim;
        private ChalkboardStyle _style;
        private LessonReportSheet _sheet;
        private LessonModals _modals;
        private Button _reportButton;
        private TMP_Text _reportLabel;
        private bool _restoreLock;
        private GameObject _faultPanel;
        private Camera _viewCamera;
        private MeshRenderer[] _lampMeshes;
        private static readonly Rect RightPanel = new Rect(.69f, .41f, .30f, .49f);
        private static readonly Rect CompactPanel = new Rect(.69f, .54f, .30f, .36f);
        // Leave room above the left panel for the previous circuit's solution.
        private static readonly Rect LeftPanel = new Rect(.01f, .25f, .30f, .49f);
        private Rect _panelRect = RightPanel;
        private TMP_Text _stageTitleText, _teacherPromptText, _hintText;
        private Button _faultConfirmBtn;
        private TMP_Text _diagnosisFeedback;
        private readonly Button[] _diagnosisBtns = new Button[3];
        private int _currentHintLevel;
        private GameObject _solutionCard;
        private TMP_Text _solutionTitle, _solutionBody;

        public void Initialize(LabBenchController bench, LabInteractor interactor, FirstPersonController player)
        {
            _bench = bench;
            _interactor = interactor;
            _sim = bench != null ? bench.Lesson : new Lesson25Simulation();
            _player = player;
            if (player != null && player.TryGetComponent(out _classroom))
                _classroom.ResultSheetRequested += OpenReport;
            if (player != null && player.enabled && player.CameraTransform != null)
                _viewCamera = player.CameraTransform.GetComponent<Camera>();
            if (bench != null && bench.LampBulbTransform != null)
                _lampMeshes = bench.LampBulbTransform.parent.GetComponentsInChildren<MeshRenderer>();
            _crosshair = GetComponent<CrosshairHUD>();

            TMP_FontAsset font = TMP_Settings.instance != null ? TMP_Settings.defaultFontAsset : null;
            _style = new ChalkboardStyle(font);
            BuildUI();
            if (bench != null) _sheet.AttachToNotebook(bench.transform);

            if (_bench != null)
            {
                _bench.EvaluationUpdated += OnEvaluationUpdated;
                _bench.SourceVoltageChanged += RefreshTableHeaders;
            }
            if (_interactor != null)
            {
                _interactor.BlackboardInteracted += OnBlackboardInteracted;
                _interactor.ReportRequested += OpenReport;
            }
            if (_sim != null)
            {
                _sim.StageChanged += OnStageChanged;
                _sim.ParamsChanged += RefreshTableHeaders;
                _sim.ProgressReset += ResetReport;
                _sim.CellRecorded += OnCellRecorded;
            }

            OnStageChanged();
            RefreshTableHeaders();
        }

        private void OnDestroy()
        {
            if (_classroom != null) _classroom.ResultSheetRequested -= OpenReport;
            if (_bench != null)
            {
                _bench.EvaluationUpdated -= OnEvaluationUpdated;
                _bench.SourceVoltageChanged -= RefreshTableHeaders;
            }
            if (_interactor != null)
            {
                _interactor.BlackboardInteracted -= OnBlackboardInteracted;
                _interactor.ReportRequested -= OpenReport;
            }
            if (_sim != null)
            {
                _sim.StageChanged -= OnStageChanged;
                _sim.ParamsChanged -= RefreshTableHeaders;
                _sim.ProgressReset -= ResetReport;
                _sim.CellRecorded -= OnCellRecorded;
            }
            if (_sheet != null && _sheet.IsOpen) CloseReport(false);
            _style?.Dispose();
        }

        private bool QuestControls => _interactor is QuestHandRayInteractor;
        private bool CanViewReport => _sim.Stage is LessonStage.Stage1Guided or LessonStage.Stage2Independent
            or LessonStage.Stage3FaultFinding or LessonStage.Results;

        private void Update()
        {
            if (_sim == null || QuestControls || _modals.IsOpen ||
                (_interactor != null && _interactor.IsHandlingDevice)) return;
#if ENABLE_INPUT_SYSTEM
            var keyboard = Keyboard.current;
            if (keyboard == null) return;
            bool report = keyboard.pKey.wasPressedThisFrame;
            bool escape = keyboard.escapeKey.wasPressedThisFrame;
            bool hide = keyboard.hKey.wasPressedThisFrame;
#else
            bool report = Input.GetKeyDown(KeyCode.P);
            bool escape = Input.GetKeyDown(KeyCode.Escape);
            bool hide = Input.GetKeyDown(KeyCode.H);
#endif
            if (_sheet.IsOpen)
            {
                if (report || escape) CloseReport(!escape);
                return;
            }
            if (report) OpenReport();
            else if (hide && _sim.Stage == LessonStage.Stage3FaultFinding)
                _faultPanel.SetActive(!_faultPanel.activeSelf);
        }

        private void LateUpdate()
        {
            if (_faultPanel == null || !_faultPanel.activeSelf || _viewCamera == null ||
                _lampMeshes == null || _lampMeshes.Length == 0 || _sheet.IsOpen) return;

            Bounds bounds = _lampMeshes[0].bounds;
            for (int i = 1; i < _lampMeshes.Length; i++) bounds.Encapsulate(_lampMeshes[i].bounds);
            Rect next = GetFaultPanelRect(_viewCamera, bounds, _panelRect);
            if (next == _panelRect) return;
            _panelRect = next;
            ChalkboardStyle.SetRect((RectTransform)_faultPanel.transform, next.min, next.max);
        }

        public static Rect GetFaultPanelRect(Camera camera, Bounds lamp, Rect previous = default)
        {
            Vector3 min = lamp.min, max = lamp.max;
            Vector2 lower = Vector2.positiveInfinity, upper = Vector2.negativeInfinity;
            for (int i = 0; i < 8; i++)
            {
                var corner = new Vector3((i & 1) == 0 ? min.x : max.x,
                                         (i & 2) == 0 ? min.y : max.y,
                                         (i & 4) == 0 ? min.z : max.z);
                Vector3 point = camera.WorldToViewportPoint(corner);
                if (point.z <= 0) continue;
                lower = Vector2.Min(lower, point);
                upper = Vector2.Max(upper, point);
            }

            // Require extra clearance before returning, so small mouse movements
            // along the panel edge do not keep swapping the controls.
            bool Clear(Rect panel, float gap) => !panel.Overlaps(
                Rect.MinMaxRect(lower.x - gap, lower.y - gap, upper.x + gap, upper.y + gap));

            if (Clear(RightPanel, previous == LeftPanel || previous == CompactPanel ? .04f : .012f))
                return RightPanel;
            // Prefer staying above the loose bulb so the ammeter remains readable.
            if (Clear(CompactPanel, previous == LeftPanel ? .04f : .012f))
                return CompactPanel;
            return LeftPanel;
        }

        internal LessonReportSheet Report => _sheet;
        internal bool IsFindingFaults => _sim.Stage == LessonStage.Stage3FaultFinding;
        internal Transform ActiveDialog => _sheet.IsOpen ? _sheet.Root : _modals.IsOpen ? _modals.Root : null;

        // The XR canvas moves with a dialog. Only show the bench controls at the bench.
        internal void UpdateBenchControls(bool dialogOpen)
        {
            _faultPanel.SetActive(!dialogOpen && IsFindingFaults);
            _reportButton.gameObject.SetActive(!dialogOpen && CanViewReport);
        }

        internal void OpenReport()
        {
            if (!CanViewReport || _sheet.IsOpen || _modals.IsOpen ||
                (_interactor != null && _interactor.IsHandlingDevice)) return;
            _restoreLock = Cursor.lockState == CursorLockMode.Locked;
            SetModalActive(true);
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            _sheet.SetVisible(true);
            _sheet.Refresh(_sim, _teacherPromptText.text);
            var eval = _sim.LatestEvaluation;
            if (_sim.Stage is LessonStage.Stage3FaultFinding or LessonStage.Results)
                SetFeedback("Phiếu đã ghi. Chọn một số đo để xem lời giải.", ChalkboardStyle.ChalkWhite);
            else if (_sim.IsStage1PendingAdvance)
                ShowComparison();
            else OnEvaluationUpdated(eval);
        }

        private void CloseReport(bool resume)
        {
            if (!_sheet.IsOpen) return;
            _sheet.SetVisible(false);
            SetModalActive(false);
            if (_player != null && resume && _restoreLock) _player.CaptureCursor();
        }

        private void SetFeedback(string text, Color color)
        {
            _sheet.Feedback.text = _interactor != null ? _interactor.FormatControls(text) : text;
            _sheet.Feedback.color = color;
        }

        private void OnEvaluationUpdated(LiveCircuitEvaluation eval)
        {
            if (_sheet.IsOpen)
            {
                _sheet.Refresh(_sim, _teacherPromptText.text);
                string message = eval.CanRecord
                    ? "Nhập số đọc trên đồng hồ. Kết quả sẽ được ghi vào ô màu vàng."
                    : eval.StatusMessage;
                if (eval.IsOverLampRating) message = "Điện áp trên đèn vượt 6 V. " + message;
                SetFeedback(message, eval.CanRecord && !eval.IsOverLampRating
                    ? ChalkboardStyle.ChalkWhite : ChalkboardStyle.ChalkWarn);
            }
            if (_sim.Stage == LessonStage.Stage3FaultFinding)
                _faultConfirmBtn.interactable = _sim.IsCurrentFaultFixed(_bench.BuildSnapshot(), eval);
        }

        private void OnCellRecorded(ReportCellId cellId, decimal value, SolutionEntry solution)
        {
            _sheet.Tables.SetCellValue(cellId, value, _sim.LatestEvaluation.Board);
            UpdateStagePromptText();
        }

        private void OnStageChanged()
        {
            CloseReport(false);
            _currentHintLevel = 0;
            _hintText.text = string.Empty;
            _solutionCard.SetActive(false);
            bool isFault = _sim.Stage == LessonStage.Stage3FaultFinding;
            if (isFault && _bench != null)
            {
                FaultCircuitPreset preset = _sim.GetCurrentFaultPreset();
                if (preset != null)
                {
                    _bench.ApplyFaultPreset(preset);
                    RefreshDiagnosisButtons(preset);
                }
            }
            UpdateStagePromptText();
            _modals.ShowCurrentStage();
            UpdateBenchControls(QuestControls && _modals.IsOpen);
            _bench?.RefreshCircuit();
        }

        private void UpdateStagePromptText()
        {
            string shortcut = QuestControls ? "" : " [P]";
            _reportLabel.text = $"Phiếu kết quả{shortcut}    {_sim.RecordedValues.Count}/10";
            switch (_sim.Stage)
            {
                case LessonStage.Stage1Guided:
                    decimal volts = _bench != null ? _bench.GetSourceVoltage(0) : _sim.Params.BatteryVolts[0];
                    _teacherPromptText.text = $"Dùng pin thứ nhất ({LessonFormat.Volts(volts)} V). Mắc ampe kế ở A(1), dây nối ở A(2) rồi đóng K. Ghi số đo. Mở K, đổi chỗ hai dụng cụ và đo lại.";
                    break;
                case LessonStage.Stage2Independent:
                    _teacherPromptText.text = "Đo dòng điện ở hai vị trí với các pin còn lại. Đo điện áp tại V • NGUỒN và V • ĐÈN theo Bảng 25.2.";
                    break;
                case LessonStage.Stage3FaultFinding:
                    FaultCircuitPreset preset = _sim.GetCurrentFaultPreset();
                    _stageTitleText.text = $"Chặng 3: Tìm lỗi ({_sim.CurrentFaultIndex + 1}/4)" + (QuestControls ? "" : "   [H]");
                    string confirm = QuestControls ? "Sửa xong, chọn “Xác nhận sửa”." : "Sửa xong bấm [Tab] và xác nhận.";
                    _teacherPromptText.text = preset != null
                        ? $"{preset.Title}\nHiện tượng: {preset.SymptomText}\n{confirm}"
                        : "Hoàn thành Chặng 3.";
                    break;
            }
        }

        private void RefreshTableHeaders()
        {
            if (_sim.Stage >= LessonStage.Stage3FaultFinding) return;
            _sheet.Tables.RefreshHeaders(_sim, _bench);
            UpdateStagePromptText();
        }

        private void ResetReport()
        {
            _sheet.Tables.ResetAll();
            _sheet.Tables.RefreshHeaders(_sim, _bench);
            _solutionCard.SetActive(false);
        }

        private void OnRecordClicked()
        {
            if (!_sheet.IsOpen || !_sim.LatestEvaluation.CanRecord) return;
            string raw = _sheet.Reading.text.Trim().Replace(',', '.');
            if (!decimal.TryParse(raw, System.Globalization.NumberStyles.AllowDecimalPoint |
                    System.Globalization.NumberStyles.AllowLeadingSign,
                    System.Globalization.CultureInfo.InvariantCulture, out decimal entered))
            {
                SetFeedback("Hãy nhập số đọc trên đồng hồ, ví dụ 0,13 hoặc 1,5.", ChalkboardStyle.ChalkWarn);
                return;
            }
            if (!_sim.CommitWithStudentReading(entered, out _, out string feedback, out var solution,
                    Time.unscaledTime, autoAdvance: false))
            {
                SetFeedback(feedback, ChalkboardStyle.ChalkError);
                return;
            }

            // The last cell advances the simulation and closes the window synchronously.
            if (!_sheet.IsOpen) return;
            _sheet.Reading.SetTextWithoutNotify(string.Empty);
            _sheet.Refresh(_sim, _teacherPromptText.text);
            if (_sim.IsStage1PendingAdvance) ShowComparison();
            else if (_sim.Params.SolutionMode == SolutionDisplayMode.AfterEachCell && solution.HasValue)
                SetFeedback(solution.Value.FormatThreeLines(), ChalkboardStyle.ChalkGreen);
            else SetFeedback(feedback, ChalkboardStyle.ChalkGreen);
        }

        private void ShowComparison()
        {
            decimal first = _sim.RecordedValues[ReportCellId.I_B0_Pos1];
            decimal second = _sim.RecordedValues[ReportCellId.I_B0_Pos2];
            string result = first == second ? "Cường độ dòng điện bằng nhau tại hai vị trí trong mạch nối tiếp."
                : "Hãy kiểm tra điện áp nguồn và biến trở ở mỗi lần đo.";
            SetFeedback($"A(1) chỉ {LessonFormat.Amps(first)} A, A(2) chỉ {LessonFormat.Amps(second)} A. {result}",
                ChalkboardStyle.ChalkGreen);
        }

        private void ReviewCell(ReportCellId id)
        {
            if (_sim.Params.SolutionMode == SolutionDisplayMode.AtEnd && _sim.Stage != LessonStage.Results)
                SetFeedback("Lời giải sẽ xuất hiện khi kết thúc bài.", ChalkboardStyle.ChalkWhite);
            else if (_sim.TryGetSolutionForCell(id, out SolutionEntry entry))
                SetFeedback(entry.FormatThreeLines(), ChalkboardStyle.ChalkGreen);
            else SetFeedback("Ô này chưa có số đo. Hãy lắp mạch tương ứng để ghi kết quả.", ChalkboardStyle.ChalkWarn);
        }

        private void OnBlackboardInteracted()
        {
            if (_sim.Stage == LessonStage.ConfigureParams ||
                _sim.Stage == LessonStage.Quiz || _sim.Stage == LessonStage.Results)
            {
                _modals.ShowCurrentStage();
            }
            else if (!_sim.AreParamsLocked)
            {
                _modals.ShowParameters();
            }
            else
            {
                _modals.ShowTeacherQuick(_teacherPromptText != null ? _teacherPromptText.text : string.Empty);
            }
        }

        private void OnHintClicked()
        {
            _currentHintLevel = (_currentHintLevel % 3) + 1;
            int before = _sim.HintPenaltyPoints;
            _sim.RegisterHintUsed(_currentHintLevel);
            int deducted = _sim.HintPenaltyPoints - before;
            string cost = deducted == 0 ? " (miễn phí)" : $" (−{deducted} điểm)";
            if (_hintText == null) return;

            if (_sim.Stage == LessonStage.Stage3FaultFinding)
            {
                FaultCircuitPreset p = _sim.GetCurrentFaultPreset();
                if (p == null) return;
                _hintText.text = _currentHintLevel == 1 ? $"Gợi ý 1{cost}: {p.HintLevel1}" :
                                 _currentHintLevel == 2 ? $"Gợi ý 2{cost}: Em thử nhìn kỹ {p.HintLevel2Device}." :
                                                          $"Gợi ý 3{cost}: {_interactor.FormatControls(p.HintLevel3Action)}";
                return;
            }

            string msg = _currentHintLevel == 1
                ? $"Gợi ý 1{cost}: Mở K trước khi đổi pin hoặc di chuyển dụng cụ. Chốt (+) luôn hướng về cực (+) pin."
                : _currentHintLevel == 2
                    ? $"Gợi ý 2{cost}: Kiểm tra dây nối đã bắc qua ô A còn lại chưa, và Vôn kế đã đặt đúng V•NGUỒN hay V•ĐÈN chưa."
                    : $"Gợi ý 3{cost}: Đóng K để đo dòng điện hoặc điện áp trên đèn. Đo điện áp nguồn ngay cả khi K mở.";
            SetFeedback(msg, ChalkboardStyle.ChalkWarn);
        }

        private void RefreshDiagnosisButtons(FaultCircuitPreset preset)
        {
            if (_diagnosisFeedback != null)
            {
                _diagnosisFeedback.text = "Chọn nguyên nhân. Bỏ qua sẽ mất điểm thưởng.";
                _diagnosisFeedback.color = ChalkboardStyle.ChalkWarn;
            }

            for (int i = 0; i < _diagnosisBtns.Length; i++)
            {
                bool active = preset?.DiagnosisOptions != null && i < preset.DiagnosisOptions.Length;
                _diagnosisBtns[i].gameObject.SetActive(active);
                if (!active) continue;

                TMP_Text lbl = _diagnosisBtns[i].GetComponentInChildren<TMP_Text>();
                if (lbl != null) lbl.text = preset.DiagnosisOptions[i];

                int choiceIdx = i;
                _diagnosisBtns[i].onClick.RemoveAllListeners();
                _diagnosisBtns[i].onClick.AddListener(() =>
                {
                    if (_sim.AnswerFaultDiagnosis(choiceIdx, out bool ok) && _diagnosisFeedback != null)
                    {
                        _diagnosisFeedback.text = ok
                            ? "[Đúng] Hãy sửa mạch rồi xác nhận."
                            : "[Chưa đúng] Xem lại đèn và kim nhé.";
                        _bench.RefreshCircuit();
                        _diagnosisFeedback.color = ok ? ChalkboardStyle.ChalkGreen : ChalkboardStyle.ChalkError;
                    }
                });
            }
        }

        private void OnFaultConfirmClicked()
        {
            if (_bench == null || !_sim.ConfirmFaultFixed(_bench.BuildSnapshot(), _sim.LatestEvaluation, out SolutionEntry? sol))
            {
                return;
            }
            if (sol.HasValue && _sim.Stage == LessonStage.Stage3FaultFinding)
                ShowSolutionCard(sol.Value);
        }

        private void OnFaultSkipClicked()
        {
            _sim.SkipCurrentFault();
        }

        private void ShowSolutionCard(SolutionEntry entry)
        {
            if (_solutionCard == null) return;
            _solutionCard.SetActive(true);
            if (_solutionTitle != null) _solutionTitle.text = $"Lời giải: {entry.Title}";
            if (_solutionBody != null) _solutionBody.text = entry.FormatThreeLines();
        }

        private void BuildUI()
        {
            _reportButton = _style.CreateButton("OpenReport", transform, "", LessonReportSheet.Ink, 16);
            _reportLabel = _reportButton.GetComponentInChildren<TMP_Text>();
            ChalkboardStyle.SetRect((RectTransform)_reportButton.transform, new Vector2(.79f, .92f), new Vector2(.98f, .98f));
            _reportButton.onClick.AddListener(OpenReport);
            BuildFaultPanel();
            BuildSolutionCard();
            _sheet = new LessonReportSheet(_style, transform, () => CloseReport(true), OnRecordClicked,
                _sim.ConfirmAdvanceToStage2, OnHintClicked, ReviewCell, QuestControls);
            _modals = new LessonModals(_style, transform, _sim, SetModalActive, QuestControls);
        }

        private void SetModalActive(bool active)
        {
            if (active)
            {
                _solutionCard.SetActive(false);
                _classroom?.PauseInteractions();
            }
            if (_player != null) _player.Inspecting = active;
            _crosshair?.SetInspecting(active);
        }

        private void BuildFaultPanel()
        {
            _faultPanel = _style.CreateSlicedPanel("FaultPanel", transform, _style.BoardSprite, Color.white);
            ChalkboardStyle.SetRect((RectTransform)_faultPanel.transform, _panelRect.min, _panelRect.max);
            Transform parent = _faultPanel.transform;
            _stageTitleText = _style.CreateText("StageTitle", parent, "", 17, ChalkboardStyle.ChalkGold, TextAlignmentOptions.Left);
            _stageTitleText.fontStyle = FontStyles.Bold;
            ChalkboardStyle.SetRect(_stageTitleText.rectTransform, new Vector2(.05f,.86f), new Vector2(.95f,.97f));
            _teacherPromptText = _style.CreateText("TeacherPrompt", parent, "", 14, ChalkboardStyle.ChalkWhite, TextAlignmentOptions.TopLeft);
            ChalkboardStyle.SetRect(_teacherPromptText.rectTransform, new Vector2(.05f,.61f), new Vector2(.95f,.85f));
            _hintText = _style.CreateText("HintText", parent, "", 13, ChalkboardStyle.ChalkWarn, TextAlignmentOptions.TopLeft);
            ChalkboardStyle.SetRect(_hintText.rectTransform, new Vector2(.05f,.41f), new Vector2(.95f,.61f));
            var faultButtonsRow = new GameObject("FaultButtonsRow");
            faultButtonsRow.transform.SetParent(parent, false);
            ChalkboardStyle.SetRect(faultButtonsRow.AddComponent<RectTransform>(), new Vector2(0.05f, 0.28f), new Vector2(0.95f, 0.395f));
            _faultConfirmBtn = _style.CreateButton("ConfirmFaultBtn", faultButtonsRow.transform, "Xác nhận sửa", ChalkboardStyle.AccentGreen, 12.5f);
            ChalkboardStyle.SetRect(_faultConfirmBtn.GetComponent<RectTransform>(), new Vector2(0f, 0f), new Vector2(0.425f, 1f));
            _faultConfirmBtn.onClick.AddListener(OnFaultConfirmClicked);
            Button skipBtn = _style.CreateButton("SkipFaultBtn", faultButtonsRow.transform, "Bỏ qua", ChalkboardStyle.AccentAmber, 12f);
            ChalkboardStyle.SetRect(skipBtn.GetComponent<RectTransform>(), new Vector2(0.735f, 0f), new Vector2(1f, 1f));
            skipBtn.onClick.AddListener(OnFaultSkipClicked);
            var hint = _style.CreateButton("HintBtn", faultButtonsRow.transform, "Gợi ý", ChalkboardStyle.AccentBlue, 13);
            ChalkboardStyle.SetRect((RectTransform)hint.transform, new Vector2(.445f, 0), new Vector2(.715f, 1));
            hint.onClick.AddListener(OnHintClicked);

            var diagnosisRow = new GameObject("FaultDiagnosisRow");
            diagnosisRow.transform.SetParent(parent, false);
            ChalkboardStyle.SetRect(diagnosisRow.AddComponent<RectTransform>(), new Vector2(0.05f, 0.04f), new Vector2(0.95f, 0.265f));
            _diagnosisFeedback = _style.CreateText("DiagPrompt", diagnosisRow.transform, "Chọn đúng nguyên nhân trước khi xác nhận.", 11, ChalkboardStyle.ChalkWarn, TextAlignmentOptions.Left);
            ChalkboardStyle.SetRect(_diagnosisFeedback.rectTransform, new Vector2(0f, 0.56f), new Vector2(1f, 1f));
            for (int i = 0; i < 3; i++)
            {
                float xMin = i * 0.34f;
                _diagnosisBtns[i] = _style.CreateButton($"Diag_{i}", diagnosisRow.transform, $"Lỗi {i + 1}", ChalkboardStyle.AccentBlue, 10.5f);
                ChalkboardStyle.SetRect(_diagnosisBtns[i].GetComponent<RectTransform>(), new Vector2(xMin, 0f), new Vector2(xMin + 0.32f, 0.52f));
                TMP_Text label = _diagnosisBtns[i].GetComponentInChildren<TMP_Text>();
                label.enableAutoSizing = true;
                label.fontSizeMin = QuestControls ? 11f : 8f;
                label.fontSizeMax = QuestControls ? 15f : 10.5f;
            }
        }

        private void BuildSolutionCard()
        {
            _solutionCard = _style.CreateSlicedPanel("SolutionCard", transform, _style.CardSprite, Color.white);
            ChalkboardStyle.SetRect(_solutionCard.GetComponent<RectTransform>(), new Vector2(0.02f, 0.76f), new Vector2(0.46f, 0.96f));
            _solutionTitle = _style.CreateText("SolTitle", _solutionCard.transform, "Lời giải", 15, ChalkboardStyle.ChalkGreen, TextAlignmentOptions.Left);
            _solutionTitle.fontStyle = FontStyles.Bold;
            ChalkboardStyle.SetRect(_solutionTitle.rectTransform, new Vector2(0.04f, 0.72f), new Vector2(0.84f, 0.94f));
            _solutionBody = _style.CreateText("SolBody", _solutionCard.transform, string.Empty, 13, ChalkboardStyle.ChalkWhite, TextAlignmentOptions.TopLeft);
            ChalkboardStyle.SetRect(_solutionBody.rectTransform, new Vector2(0.04f, 0.08f), new Vector2(0.96f, 0.70f));
            Button closeSol = _style.CreateButton("CloseSol", _solutionCard.transform, "×", ChalkboardStyle.AccentWood, 15);
            ChalkboardStyle.SetRect(closeSol.GetComponent<RectTransform>(), new Vector2(0.88f, 0.74f), new Vector2(0.97f, 0.93f));
            closeSol.onClick.AddListener(() => _solutionCard.SetActive(false));
            _solutionCard.SetActive(false);
        }
    }
}
