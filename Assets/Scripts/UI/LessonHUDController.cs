using Bai25.Interaction;
using Bai25.Lab;
using Bai25.Player;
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
        private const string PrefKeyHudCollapsed = "Bai25_HudCollapsed";

        private LabBenchController _bench;
        private PlayerInteractor _interactor;
        private Lesson25Simulation _sim;
        private ChalkboardStyle _style;
        private LessonReportTables _tables;
        private LessonModals _modals;

        private GameObject _sidePanel;
        private Button _collapseToggleBtn;
        private TMP_Text _collapseToggleLabel;
        private bool _isPanelCollapsed;

        private GameObject _progressRow;
        private Image _progressFill;
        private TMP_Text _progressLabel;
        private readonly Image[] _stepDots = new Image[3];
        private readonly TMP_Text[] _stepLabels = new TMP_Text[3];

        private TMP_Text _stageTitleText;
        private TMP_Text _teacherPromptText;
        private TMP_Text _statusText;
        private TMP_Text _hintText;
        private GameObject _readingInputRow;
        private TMP_InputField _readingInput;
        private Button _recordBtn;
        private Button _continueStage2Btn;
        private Button _paramsBtn;
        private Button _faultConfirmBtn;
        private GameObject _faultButtonsRow;
        private GameObject _diagnosisRow;
        private TMP_Text _diagnosisFeedback;
        private readonly Button[] _diagnosisBtns = new Button[3];
        private int _currentHintLevel;

        private GameObject _solutionCard;
        private TMP_Text _solutionTitle;
        private TMP_Text _solutionBody;

        public void Initialize(LabBenchController bench, PlayerInteractor interactor, FirstPersonController player)
        {
            _bench = bench;
            _interactor = interactor;
            _sim = bench != null ? bench.Lesson : new Lesson25Simulation();
            _isPanelCollapsed = PlayerPrefs.GetInt(PrefKeyHudCollapsed, 0) == 1;

            TMP_FontAsset font = TMP_Settings.instance != null ? TMP_Settings.defaultFontAsset : null;
            _style = new ChalkboardStyle(font);
            BuildUI();
            ApplyPanelCollapsedState();

            if (_bench != null) _bench.EvaluationUpdated += OnEvaluationUpdated;
            if (_interactor != null) _interactor.BlackboardInteracted += OnBlackboardInteracted;
            if (_sim != null)
            {
                _sim.StageChanged += OnStageChanged;
                _sim.ParamsChanged += RefreshTableHeaders;
                _sim.EquipmentInspected += UpdateStagePromptText;
                _sim.CellRecorded += OnCellRecorded;
            }

            OnStageChanged();
            RefreshTableHeaders();
        }

        private void OnDestroy()
        {
            if (_bench != null) _bench.EvaluationUpdated -= OnEvaluationUpdated;
            if (_interactor != null) _interactor.BlackboardInteracted -= OnBlackboardInteracted;
            if (_sim != null)
            {
                _sim.StageChanged -= OnStageChanged;
                _sim.ParamsChanged -= RefreshTableHeaders;
                _sim.EquipmentInspected -= UpdateStagePromptText;
                _sim.CellRecorded -= OnCellRecorded;
            }
            _style?.Dispose();
        }

        private void Update()
        {
            if (_sim == null) return;
#if ENABLE_INPUT_SYSTEM
            bool nPressed = Keyboard.current != null && Keyboard.current.nKey.wasPressedThisFrame;
            bool hPressed = Keyboard.current != null && Keyboard.current.hKey.wasPressedThisFrame;
#else
            bool nPressed = Input.GetKeyDown(KeyCode.N);
            bool hPressed = Input.GetKeyDown(KeyCode.H);
#endif
            if (hPressed) TogglePanelCollapsed();
            if (nPressed) _sim.SkipToNextStage(Time.unscaledTime);
        }

        private void TogglePanelCollapsed()
        {
            _isPanelCollapsed = !_isPanelCollapsed;
            PlayerPrefs.SetInt(PrefKeyHudCollapsed, _isPanelCollapsed ? 1 : 0);
            PlayerPrefs.Save();
            ApplyPanelCollapsedState();
        }

        private void ApplyPanelCollapsedState()
        {
            if (_sidePanel != null) _sidePanel.SetActive(!_isPanelCollapsed);
            if (_collapseToggleLabel != null)
            {
                _collapseToggleLabel.text = _isPanelCollapsed ? "Hiện bảng [H]" : "Thu gọn [H]";
            }
            if (_collapseToggleBtn != null)
            {
                RectTransform rt = _collapseToggleBtn.GetComponent<RectTransform>();
                if (_isPanelCollapsed) ChalkboardStyle.SetRect(rt, new Vector2(0.87f, 0.94f), new Vector2(0.99f, 0.985f));
                else ChalkboardStyle.SetRect(rt, new Vector2(0.64f, 0.94f), new Vector2(0.745f, 0.985f));
            }
        }

        private void OnBlackboardInteracted()
        {
            if (_sim.Stage == LessonStage.EnterClass || _sim.Stage == LessonStage.ConfigureParams ||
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

        private void OnEvaluationUpdated(LiveCircuitEvaluation eval)
        {
            if (_statusText != null)
            {
                if (eval.IsOverLampRating)
                {
                    _statusText.text = "Cảnh báo: Pin > 6 V (vượt định mức đèn). " + eval.StatusMessage;
                    _statusText.color = ChalkboardStyle.ChalkWarn;
                }
                else
                {
                    _statusText.text = eval.StatusMessage;
                    _statusText.color = eval.CanRecord ? ChalkboardStyle.ChalkGreen :
                        eval.Reason == MeasurementEligibilityReason.ReversedPolarity ||
                        eval.Reason == MeasurementEligibilityReason.OverScale
                            ? ChalkboardStyle.ChalkError : ChalkboardStyle.ChalkWarn;
                }
            }

            if (_recordBtn != null) _recordBtn.interactable = eval.CanRecord;
            if (_faultConfirmBtn != null && _sim.Stage == LessonStage.Stage3FaultFinding)
            {
                _faultConfirmBtn.interactable = _sim.IsCurrentFaultFixed(_bench.BuildSnapshot(), eval);
            }
        }

        private void OnCellRecorded(ReportCellId cellId, decimal value, SolutionEntry solution)
        {
            _tables?.SetCellValue(cellId, value);
            RefreshProgressAndStepBadges();
            if (_sim.Params.SolutionMode == SolutionDisplayMode.AfterEachCell)
            {
                ShowSolutionCard(solution);
            }
        }

        private void OnStageChanged()
        {
            _currentHintLevel = 0;
            if (_hintText != null) _hintText.text = string.Empty;

            bool isFault = _sim.Stage == LessonStage.Stage3FaultFinding;
            bool isMeasure = (_sim.Stage == LessonStage.Stage1Guided && !_sim.IsStage1PendingAdvance) ||
                             _sim.Stage == LessonStage.Stage2Independent;
            _faultButtonsRow?.SetActive(isFault);
            _diagnosisRow?.SetActive(isFault);
            _readingInputRow?.SetActive(isMeasure);
            _continueStage2Btn?.gameObject.SetActive(_sim.IsStage1PendingAdvance);
            _recordBtn?.gameObject.SetActive(isMeasure);
            if (_paramsBtn != null) _paramsBtn.interactable = !_sim.AreParamsLocked;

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
            _modals?.ShowCurrentStage();
            _bench?.RefreshCircuit();
        }

        private void UpdateStagePromptText()
        {
            if (_stageTitleText == null || _teacherPromptText == null) return;

            switch (_sim.Stage)
            {
                case LessonStage.EnterClass:
                    _stageTitleText.text = "Cảnh 0: Vào lớp (KHTN 8 – Bài 25)";
                    _teacherPromptText.text = "Đi tới bảng đen và bấm [E] (hoặc bấm nút trên bảng) để bắt đầu tiết học.";
                    break;
                case LessonStage.InspectEquipment:
                    _stageTitleText.text = $"Cảnh 1: Kiểm kê dụng cụ ({_sim.InspectedDevices.Count}/5)";
                    _teacherPromptText.text = "Hãy nhìn vào đủ 5 loại dụng cụ trên bàn: Pin, Công tắc K, Ampe kế, Vôn kế, Đèn Đ.";
                    break;
                case LessonStage.ConfigureParams:
                    _stageTitleText.text = "Cảnh 2: Cấu hình tham số";
                    _teacherPromptText.text = "Kiểm tra tham số bài thí nghiệm và bấm \"Bắt đầu thí nghiệm\".";
                    break;
                case LessonStage.Stage1Guided:
                    _stageTitleText.text = "Chặng 1: Làm theo hướng dẫn";
                    _teacherPromptText.text =
                        $"Dùng pin {LessonFormat.Volts(_sim.Params.BatteryVolts[0])} V. Mắc Ampe kế ở A(1) (dây nối ở A(2)), đóng K [E], bấm [Tab] rồi bấm \"Ghi số đo\". Sau đó mở K, đổi sang A(2) và ghi tiếp.";
                    break;
                case LessonStage.Stage2Independent:
                    _stageTitleText.text = $"Chặng 2: Tự làm ({_sim.RecordedValues.Count}/10 ô)";
                    _teacherPromptText.text =
                        "Đo 8 ô còn lại (4 ô Bảng 25.1 + 4 ô Bảng 25.2), tổng 10/10. Lắp Vôn kế vào V•NGUỒN và V•ĐÈN cho 2 mức pin của Bảng 25.2.";
                    break;
                case LessonStage.Stage3FaultFinding:
                    FaultCircuitPreset preset = _sim.GetCurrentFaultPreset();
                    _stageTitleText.text = $"Chặng 3: Tìm lỗi ({_sim.CurrentFaultIndex + 1}/4)";
                    _teacherPromptText.text = preset != null
                        ? $"{preset.Title}\nHiện tượng: {preset.SymptomText}\nSửa xong bấm [Tab] → \"Xác nhận sửa\"."
                        : "Hoàn thành Chặng 3.";
                    break;
                case LessonStage.Quiz:
                    _stageTitleText.text = "Chặng 6: Câu hỏi cuối bài";
                    _teacherPromptText.text = "Trả lời 3 câu trắc nghiệm trên bảng đen.";
                    break;
                case LessonStage.Results:
                    _stageTitleText.text = "Cảnh 7: Kết quả tiết thực hành";
                    _teacherPromptText.text = "Xem điểm số, nhận xét và bấm vào từng ô bảng để xem lại lời giải.";
                    break;
            }

            RefreshProgressAndStepBadges();
        }

        private void RefreshProgressAndStepBadges()
        {
            if (_sim == null) return;
            bool showProgress = _sim.Stage == LessonStage.InspectEquipment ||
                                _sim.Stage == LessonStage.Stage1Guided ||
                                _sim.Stage == LessonStage.Stage2Independent;
            _progressRow?.SetActive(showProgress);

            if (showProgress && _progressFill != null && _progressLabel != null)
            {
                bool inspecting = _sim.Stage == LessonStage.InspectEquipment;
                int cur = inspecting ? _sim.InspectedDevices.Count : _sim.RecordedValues.Count;
                int max = inspecting ? 5 : 10;
                _progressFill.rectTransform.anchorMax = new Vector2(Mathf.Clamp01((float)cur / max), 1f);
                _progressFill.color = cur >= max ? ChalkboardStyle.AccentGreen :
                    inspecting ? ChalkboardStyle.ChalkGold : new Color(0.26f, 0.72f, 0.48f, 1f);
                _progressLabel.text = inspecting ? $"Kiểm kê: {cur}/5 dụng cụ" : $"Đã ghi {cur}/10 ô";
            }

            bool[] done =
            {
                _sim.Stage > LessonStage.InspectEquipment || _sim.InspectedDevices.Count >= 5,
                _sim.Stage > LessonStage.Stage2Independent || _sim.RecordedValues.Count >= 10,
                _sim.Stage > LessonStage.Stage3FaultFinding
            };
            bool[] active =
            {
                _sim.Stage == LessonStage.InspectEquipment,
                _sim.Stage == LessonStage.Stage1Guided || _sim.Stage == LessonStage.Stage2Independent,
                _sim.Stage == LessonStage.Stage3FaultFinding
            };

            for (int i = 0; i < 3; i++)
            {
                if (_stepDots[i] != null)
                {
                    _stepDots[i].sprite = done[i] ? _style.StepDoneSprite : _style.StepPendingSprite;
                    _stepDots[i].color = done[i] ? ChalkboardStyle.ChalkGreen :
                        active[i] ? ChalkboardStyle.ChalkGold : new Color(0.75f, 0.80f, 0.76f, 0.7f);
                }
                if (_stepLabels[i] != null)
                {
                    _stepLabels[i].color = done[i] ? ChalkboardStyle.ChalkGreen :
                        active[i] ? ChalkboardStyle.ChalkGold : new Color(0.82f, 0.86f, 0.82f, 0.8f);
                }
            }
        }

        private void RefreshTableHeaders()
        {
            if (_sim != null) _tables?.RefreshHeaders(_sim.Params);
        }

        private void OnRecordClicked()
        {
            if (_readingInput != null && _readingInputRow != null && _readingInputRow.activeSelf)
            {
                string raw = (_readingInput.text ?? string.Empty).Trim().Replace(',', '.');
                if (raw.Length == 0 || !decimal.TryParse(raw, System.Globalization.NumberStyles.Number,
                        System.Globalization.CultureInfo.InvariantCulture, out decimal entered))
                {
                    if (_statusText != null)
                    {
                        _statusText.text = "Hãy đọc kim đồng hồ rồi nhập số vào ô (vd: 0,13 hoặc 1,5).";
                        _statusText.color = ChalkboardStyle.ChalkWarn;
                    }
                    return;
                }

                if (!_sim.CommitWithStudentReading(entered, out _, out string fb, out _, Time.unscaledTime, autoAdvance: false))
                {
                    if (_statusText != null)
                    {
                        _statusText.text = fb;
                        _statusText.color = ChalkboardStyle.ChalkError;
                    }
                    return;
                }

                _readingInput.text = string.Empty;
                if (_statusText != null)
                {
                    _statusText.text = fb;
                    _statusText.color = ChalkboardStyle.ChalkGreen;
                }
            }
            else if (!_sim.CommitCurrentMeasurement(out _, Time.unscaledTime, autoAdvance: false))
            {
                return;
            }

            if (_sim.IsStage1PendingAdvance)
            {
                decimal u0 = _sim.Params.BatteryVolts[0];
                decimal i0 = CircuitMath.RoundCurrent(CircuitMath.CalculateRawCurrent(u0, _sim.Params.LampResistanceOhms, 0m));
                ShowSolutionCard(new SolutionEntry(
                    "Hoàn thành Chặng 1",
                    $"dòng điện tại A(1) và A(2) với pin {LessonFormat.Volts(u0)} V.",
                    $"I tại A(1) = I tại A(2) = {LessonFormat.Volts(u0)} / {LessonFormat.Ohms(_sim.Params.LampResistanceOhms)} ≈ {LessonFormat.Amps(i0)} A.",
                    "Trong mạch nối tiếp, cường độ dòng điện như nhau tại mọi điểm. Bấm \"Tiếp tục →\" khi đọc xong."));
                _recordBtn?.gameObject.SetActive(false);
                _readingInputRow?.SetActive(false);
                _continueStage2Btn?.gameObject.SetActive(true);
            }

            UpdateStagePromptText();
            _bench?.RefreshCircuit();
        }

        private void OnHintClicked()
        {
            _currentHintLevel = (_currentHintLevel % 3) + 1;
            _sim.RegisterHintUsed(_currentHintLevel);
            string cost = _currentHintLevel == 1 ? " (miễn phí)" : " (−3 điểm)";
            if (_hintText == null) return;

            if (_sim.Stage == LessonStage.Stage3FaultFinding)
            {
                FaultCircuitPreset p = _sim.GetCurrentFaultPreset();
                if (p == null) return;
                _hintText.text = _currentHintLevel == 1 ? $"Gợi ý 1{cost}: {p.HintLevel1}" :
                                 _currentHintLevel == 2 ? $"Gợi ý 2{cost}: Em thử nhìn kỹ {p.HintLevel2Device}." :
                                                          $"Gợi ý 3{cost}: {p.HintLevel3Action}";
                return;
            }

            string msg = _currentHintLevel == 1
                ? $"Gợi ý 1{cost}: Mở K [E] trước khi đổi pin hoặc di chuyển dụng cụ. Chốt (+) luôn hướng về cực (+) pin."
                : _currentHintLevel == 2
                    ? $"Gợi ý 2{cost}: Kiểm tra dây nối đã bắc qua ô A còn lại chưa, và Vôn kế đã đặt đúng V•NGUỒN hay V•ĐÈN chưa."
                    : $"Gợi ý 3{cost}: Đóng K [E], đợi số đo hiện rõ trên đồng hồ rồi nhập số đọc và bấm [Tab] → \"Ghi số đo\".";
            _hintText.text = msg;
            if (_readingInputRow != null && _readingInputRow.activeSelf && _statusText != null)
            {
                _statusText.text = msg;
                _statusText.color = ChalkboardStyle.ChalkWarn;
            }
        }

        private void RefreshDiagnosisButtons(FaultCircuitPreset preset)
        {
            if (_diagnosisFeedback != null)
            {
                _diagnosisFeedback.text = "Theo em lỗi là gì?";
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
                            ? "[Đúng] Giờ em hãy sửa mạch rồi bấm Xác nhận sửa!"
                            : "[Chưa đúng] Quan sát lại đèn và kim đồng hồ nhé.";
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
            if (sol.HasValue) ShowSolutionCard(sol.Value);
            AdvanceFaultUI();
        }

        private void OnFaultSkipClicked()
        {
            _sim.SkipCurrentFault();
            AdvanceFaultUI();
        }

        private void AdvanceFaultUI()
        {
            if (_sim.Stage == LessonStage.Stage3FaultFinding)
            {
                FaultCircuitPreset next = _sim.GetCurrentFaultPreset();
                if (next != null)
                {
                    _bench?.ApplyFaultPreset(next);
                    RefreshDiagnosisButtons(next);
                }
            }
            UpdateStagePromptText();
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
            _collapseToggleBtn = _style.CreateButton("CollapseHudBtn", transform, "Thu gọn [H]", ChalkboardStyle.AccentWood, 12);
            _collapseToggleLabel = _collapseToggleBtn.GetComponentInChildren<TMP_Text>();
            _collapseToggleBtn.onClick.AddListener(TogglePanelCollapsed);

            _sidePanel = _style.CreateSlicedPanel("LessonSidePanel", transform, _style.BoardSprite, Color.white);
            ChalkboardStyle.SetRect(_sidePanel.GetComponent<RectTransform>(), new Vector2(0.75f, 0.03f), new Vector2(0.99f, 0.97f));

            BuildStepStrip(_sidePanel.transform);
            BuildHeaderAndProgress(_sidePanel.transform);
            BuildActionRows(_sidePanel.transform);

            _tables = new LessonReportTables(_style, _sidePanel.transform, cellId =>
            {
                if (_sim.TryGetSolutionForCell(cellId, out SolutionEntry entry)) ShowSolutionCard(entry);
            });

            BuildSolutionCard();
            _modals = new LessonModals(_style, transform, _sim, _bench, () =>
            {
                _tables?.ResetAll();
                RefreshProgressAndStepBadges();
            });
        }

        private void BuildStepStrip(Transform parent)
        {
            string[] names = { "Kiểm kê", "Đo 10 ô", "Tìm lỗi" };
            for (int i = 0; i < 3; i++)
            {
                float xMin = 0.05f + i * 0.305f;
                var dotGo = new GameObject($"StepDot_{i}");
                dotGo.transform.SetParent(parent, false);
                ChalkboardStyle.SetRect(dotGo.AddComponent<RectTransform>(), new Vector2(xMin, 0.935f), new Vector2(xMin + 0.06f, 0.968f));
                _stepDots[i] = dotGo.AddComponent<Image>();
                _stepDots[i].preserveAspect = true;
                _stepDots[i].sprite = _style.StepPendingSprite;
                _stepDots[i].raycastTarget = false;

                _stepLabels[i] = _style.CreateText($"StepLbl_{i}", parent, names[i], 11, ChalkboardStyle.ChalkWhite, TextAlignmentOptions.Left);
                ChalkboardStyle.SetRect(_stepLabels[i].rectTransform, new Vector2(xMin + 0.065f, 0.932f), new Vector2(xMin + 0.30f, 0.972f));
            }
        }

        private void BuildHeaderAndProgress(Transform parent)
        {
            _stageTitleText = _style.CreateText("StageTitle", parent, "BÀI 25", 16, ChalkboardStyle.ChalkGold, TextAlignmentOptions.Left);
            _stageTitleText.fontStyle = FontStyles.Bold;
            ChalkboardStyle.SetRect(_stageTitleText.rectTransform, new Vector2(0.05f, 0.875f), new Vector2(0.95f, 0.928f));

            _teacherPromptText = _style.CreateText("TeacherPrompt", parent, string.Empty, 12.5f, ChalkboardStyle.ChalkWhite, TextAlignmentOptions.TopLeft);
            ChalkboardStyle.SetRect(_teacherPromptText.rectTransform, new Vector2(0.05f, 0.745f), new Vector2(0.95f, 0.870f));

            _progressRow = _style.CreateSlicedPanel("ProgressBarBg", parent, _style.ButtonSprite, new Color(0.08f, 0.16f, 0.13f, 0.95f));
            ChalkboardStyle.SetRect(_progressRow.GetComponent<RectTransform>(), new Vector2(0.05f, 0.700f), new Vector2(0.95f, 0.738f));

            GameObject fillGo = _style.CreateSlicedPanel("ProgressFill", _progressRow.transform, _style.ButtonSprite, ChalkboardStyle.AccentGreen);
            _progressFill = fillGo.GetComponent<Image>();
            ChalkboardStyle.SetRect(_progressFill.rectTransform, Vector2.zero, new Vector2(0f, 1f));

            _progressLabel = _style.CreateText("ProgressLabel", _progressRow.transform, "Đã ghi 0/10 ô", 11.5f, ChalkboardStyle.ChalkWhite, TextAlignmentOptions.Center);
            _progressLabel.fontStyle = FontStyles.Bold;
            ChalkboardStyle.SetRect(_progressLabel.rectTransform, Vector2.zero, Vector2.one);
            _progressLabel.raycastTarget = false;

            _statusText = _style.CreateText("StatusText", parent, string.Empty, 12, ChalkboardStyle.ChalkWarn, TextAlignmentOptions.TopLeft);
            ChalkboardStyle.SetRect(_statusText.rectTransform, new Vector2(0.05f, 0.630f), new Vector2(0.95f, 0.694f));
        }

        private void BuildActionRows(Transform parent)
        {
            _recordBtn = _style.CreateButton("RecordMeasureBtn", parent, "Ghi số đo", ChalkboardStyle.AccentGreen, 13.5f);
            ChalkboardStyle.SetRect(_recordBtn.GetComponent<RectTransform>(), new Vector2(0.05f, 0.562f), new Vector2(0.43f, 0.620f));
            _recordBtn.onClick.AddListener(OnRecordClicked);
            _recordBtn.interactable = false;

            _continueStage2Btn = _style.CreateButton("ContinueStage2Btn", parent, "Tiếp tục →", ChalkboardStyle.AccentGreen, 12.5f);
            ChalkboardStyle.SetRect(_continueStage2Btn.GetComponent<RectTransform>(), new Vector2(0.05f, 0.562f), new Vector2(0.43f, 0.620f));
            _continueStage2Btn.onClick.AddListener(() => _sim.ConfirmAdvanceToStage2());
            _continueStage2Btn.gameObject.SetActive(false);

            Button hintBtn = _style.CreateButton("HintBtn", parent, "Gợi ý", ChalkboardStyle.AccentAmber, 12.5f);
            ChalkboardStyle.SetRect(hintBtn.GetComponent<RectTransform>(), new Vector2(0.45f, 0.562f), new Vector2(0.69f, 0.620f));
            hintBtn.onClick.AddListener(OnHintClicked);

            _paramsBtn = _style.CreateButton("ParamsBtn", parent, "Tham số", ChalkboardStyle.AccentBlue, 12.5f);
            ChalkboardStyle.SetRect(_paramsBtn.GetComponent<RectTransform>(), new Vector2(0.71f, 0.562f), new Vector2(0.95f, 0.620f));
            _paramsBtn.onClick.AddListener(() => _modals.ShowParameters());

            _faultButtonsRow = new GameObject("FaultButtonsRow");
            _faultButtonsRow.transform.SetParent(parent, false);
            ChalkboardStyle.SetRect(_faultButtonsRow.AddComponent<RectTransform>(), new Vector2(0.05f, 0.562f), new Vector2(0.95f, 0.620f));
            _faultConfirmBtn = _style.CreateButton("ConfirmFaultBtn", _faultButtonsRow.transform, "Xác nhận sửa", ChalkboardStyle.AccentGreen, 12.5f);
            ChalkboardStyle.SetRect(_faultConfirmBtn.GetComponent<RectTransform>(), new Vector2(0f, 0f), new Vector2(0.60f, 1f));
            _faultConfirmBtn.onClick.AddListener(OnFaultConfirmClicked);
            Button skipBtn = _style.CreateButton("SkipFaultBtn", _faultButtonsRow.transform, "Bỏ qua", ChalkboardStyle.AccentAmber, 12f);
            ChalkboardStyle.SetRect(skipBtn.GetComponent<RectTransform>(), new Vector2(0.63f, 0f), new Vector2(1f, 1f));
            skipBtn.onClick.AddListener(OnFaultSkipClicked);
            _faultButtonsRow.SetActive(false);

            _diagnosisRow = new GameObject("FaultDiagnosisRow");
            _diagnosisRow.transform.SetParent(parent, false);
            ChalkboardStyle.SetRect(_diagnosisRow.AddComponent<RectTransform>(), new Vector2(0.05f, 0.490f), new Vector2(0.95f, 0.556f));
            _diagnosisFeedback = _style.CreateText("DiagPrompt", _diagnosisRow.transform, "Theo em lỗi là gì?", 11, ChalkboardStyle.ChalkWarn, TextAlignmentOptions.Left);
            ChalkboardStyle.SetRect(_diagnosisFeedback.rectTransform, new Vector2(0f, 0.56f), new Vector2(1f, 1f));
            for (int i = 0; i < 3; i++)
            {
                float xMin = i * 0.34f;
                _diagnosisBtns[i] = _style.CreateButton($"Diag_{i}", _diagnosisRow.transform, $"Lỗi {i + 1}", ChalkboardStyle.AccentBlue, 10.5f);
                ChalkboardStyle.SetRect(_diagnosisBtns[i].GetComponent<RectTransform>(), new Vector2(xMin, 0f), new Vector2(xMin + 0.32f, 0.52f));
            }
            _diagnosisRow.SetActive(false);

            _hintText = _style.CreateText("HintText", parent, string.Empty, 11.5f, ChalkboardStyle.ChalkWarn, TextAlignmentOptions.TopLeft);
            ChalkboardStyle.SetRect(_hintText.rectTransform, new Vector2(0.05f, 0.490f), new Vector2(0.95f, 0.556f));

            BuildReadingInputRow(parent);
        }

        private void BuildReadingInputRow(Transform parent)
        {
            _readingInputRow = _style.CreateSlicedPanel("ReadingInputRow", parent, _style.ButtonSprite, new Color(0.06f, 0.14f, 0.11f, 0.96f));
            ChalkboardStyle.SetRect(_readingInputRow.GetComponent<RectTransform>(), new Vector2(0.05f, 0.492f), new Vector2(0.95f, 0.550f));

            TMP_Text lbl = _style.CreateText("ReadLbl", _readingInputRow.transform, "Số đọc:", 11.5f, ChalkboardStyle.ChalkGold, TextAlignmentOptions.Left);
            ChalkboardStyle.SetRect(lbl.rectTransform, new Vector2(0.04f, 0.08f), new Vector2(0.32f, 0.92f));

            GameObject inputGo = _style.CreateSlicedPanel("ReadingField", _readingInputRow.transform, _style.ButtonSprite, new Color(0.14f, 0.28f, 0.22f, 1f));
            ChalkboardStyle.SetRect(inputGo.GetComponent<RectTransform>(), new Vector2(0.33f, 0.12f), new Vector2(0.96f, 0.88f));

            _readingInput = inputGo.AddComponent<TMP_InputField>();
            _readingInput.contentType = TMP_InputField.ContentType.Standard;
            _readingInput.characterLimit = 8;

            TMP_Text textComp = _style.CreateText("InputText", inputGo.transform, string.Empty, 12, ChalkboardStyle.ChalkWhite, TextAlignmentOptions.Left);
            ChalkboardStyle.SetRect(textComp.rectTransform, new Vector2(0.06f, 0f), new Vector2(0.94f, 1f));
            TMP_Text placeholder = _style.CreateText("Placeholder", inputGo.transform, "vd: 0,13 hoặc 1,5", 11, new Color(0.75f, 0.82f, 0.78f, 0.65f), TextAlignmentOptions.Left);
            ChalkboardStyle.SetRect(placeholder.rectTransform, new Vector2(0.06f, 0f), new Vector2(0.94f, 1f));

            _readingInput.textViewport = inputGo.GetComponent<RectTransform>();
            _readingInput.textComponent = textComp;
            _readingInput.placeholder = placeholder;
            _readingInputRow.SetActive(false);
        }

        private void BuildSolutionCard()
        {
            _solutionCard = _style.CreateSlicedPanel("SolutionCard", transform, _style.CardSprite, Color.white);
            ChalkboardStyle.SetRect(_solutionCard.GetComponent<RectTransform>(), new Vector2(0.02f, 0.04f), new Vector2(0.46f, 0.24f));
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
