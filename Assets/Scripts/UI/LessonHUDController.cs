using System;
using System.Collections.Generic;
using System.Text;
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
    /// <summary>
    /// Giao diện kịch bản Bài 25 (8 cảnh, Bảng 25.1 & 25.2, Cấu hình tham số,
    /// Khung Lời giải động, Gợi ý 3 mức, 3 Câu hỏi cuối bài, Kết quả & Sao, phím N nhảy chặng).
    /// </summary>
    public sealed class LessonHUDController : MonoBehaviour
    {
        private LabBenchController _bench;
        private PlayerInteractor _interactor;
        private FirstPersonController _player;
        private Lesson25Simulation _sim;
        private TMP_FontAsset _font;

        // Right-side HUD panel
        private const string PrefKeyHudCollapsed = "Bai25_HudCollapsed";
        private GameObject _sidePanel;
        private Button _collapseToggleBtn;
        private TMP_Text _collapseToggleLabel;
        private bool _isPanelCollapsed;

        // Progress bar & step badges
        private GameObject _progressRow;
        private Image _progressFill;
        private TMP_Text _progressLabel;
        private readonly Image[] _stepDots = new Image[3];
        private readonly TMP_Text[] _stepLabels = new TMP_Text[3];

        // Procedural UI sprites (Stage 3 chalkboard style, no missing font glyphs)
        private Texture2D _boardTex;
        private Sprite _boardSprite;
        private Texture2D _cardTex;
        private Sprite _cardSprite;
        private Texture2D _btnTex;
        private Sprite _btnSprite;
        private Texture2D _stepDoneTex;
        private Sprite _stepDoneSprite;
        private Texture2D _stepPendingTex;
        private Sprite _stepPendingSprite;

        private TMP_Text _stageTitleText;
        private TMP_Text _teacherPromptText;
        private TMP_Text _statusText;
        private TMP_Text _hintText;
        private Button _recordBtn;
        private Button _hintBtn;
        private Button _paramsBtn;
        private Button _faultConfirmBtn;
        private Button _faultSkipBtn;
        private Button _continueStage2Btn;
        private GameObject _faultButtonsRow;
        private GameObject _diagnosisRow;
        private TMP_Text _diagnosisFeedback;
        private readonly Button[] _diagnosisBtns = new Button[3];
        private int _currentHintLevel;

        // Solution card
        private GameObject _solutionCard;
        private TMP_Text _solutionTitle;
        private TMP_Text _solutionBody;

        // Tables
        private readonly Dictionary<ReportCellId, TMP_Text> _cellTexts = new Dictionary<ReportCellId, TMP_Text>();
        private readonly Dictionary<ReportCellId, Image> _cellBgs = new Dictionary<ReportCellId, Image>();
        private readonly TMP_Text[] _t1Headers = new TMP_Text[3];
        private readonly TMP_Text[] _t2Headers = new TMP_Text[2];

        // Modal overlays
        private GameObject _modalRoot;
        private TMP_Text _modalTitle;
        private TMP_Text _modalBody;
        private Transform _modalContentArea;
        private LessonParams _draftParams;

        private bool _quizAnsweredCurrent;

        // Chalkboard palette (Stage 3)
        private static readonly Color PanelBg = Color.white; // tinted inside _boardSprite (#17352A + wood frame)
        private static readonly Color CardBg = Color.white;  // tinted inside _cardSprite (#1F4436 + light wood border)
        private static readonly Color ChalkWhite = new Color(0.95f, 0.96f, 0.94f, 1f);
        private static readonly Color ChalkGold = new Color(0.97f, 0.85f, 0.42f, 1f);
        private static readonly Color ChalkGreen = new Color(0.43f, 0.92f, 0.61f, 1f);
        private static readonly Color ChalkWarn = new Color(1.00f, 0.82f, 0.40f, 1f);
        private static readonly Color ChalkError = new Color(1.00f, 0.48f, 0.44f, 1f);
        private static readonly Color AccentGreen = new Color(0.18f, 0.56f, 0.36f, 1f);
        private static readonly Color AccentBlue = new Color(0.20f, 0.44f, 0.62f, 1f);
        private static readonly Color AccentAmber = new Color(0.72f, 0.50f, 0.16f, 1f);
        private static readonly Color AccentWood = new Color(0.46f, 0.30f, 0.17f, 1f);
        private static readonly Color CellMissing = new Color(0.36f, 0.30f, 0.14f, 0.95f);
        private static readonly Color CellDone = new Color(0.14f, 0.42f, 0.27f, 0.95f);

        public void Initialize(LabBenchController bench, PlayerInteractor interactor, FirstPersonController player)
        {
            _bench = bench;
            _interactor = interactor;
            _player = player;
            _sim = bench != null ? bench.Lesson : new Lesson25Simulation();
            _font = TMP_Settings.instance != null ? TMP_Settings.defaultFontAsset : null;
            _isPanelCollapsed = PlayerPrefs.GetInt(PrefKeyHudCollapsed, 0) == 1;

            CreateChalkboardSprites();
            BuildUI();
            ApplyPanelCollapsedState();

            if (_bench != null)
            {
                _bench.EvaluationUpdated += OnEvaluationUpdated;
            }
            if (_interactor != null)
            {
                _interactor.BlackboardInteracted += OnBlackboardInteracted;
            }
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

            DestroySpriteAndTex(ref _boardSprite, ref _boardTex);
            DestroySpriteAndTex(ref _cardSprite, ref _cardTex);
            DestroySpriteAndTex(ref _btnSprite, ref _btnTex);
            DestroySpriteAndTex(ref _stepDoneSprite, ref _stepDoneTex);
            DestroySpriteAndTex(ref _stepPendingSprite, ref _stepPendingTex);
        }

        private static void DestroySpriteAndTex(ref Sprite sprite, ref Texture2D tex)
        {
            if (sprite != null) { Destroy(sprite); sprite = null; }
            if (tex != null) { Destroy(tex); tex = null; }
        }

        private void Update()
        {
            if (_sim == null) return;

            bool nPressed = false;
            bool hPressed = false;
#if ENABLE_INPUT_SYSTEM
            if (Keyboard.current != null)
            {
                nPressed = Keyboard.current.nKey.wasPressedThisFrame;
                hPressed = Keyboard.current.hKey.wasPressedThisFrame;
            }
#else
            nPressed = Input.GetKeyDown(KeyCode.N);
            hPressed = Input.GetKeyDown(KeyCode.H);
#endif
            if (hPressed)
            {
                TogglePanelCollapsed();
            }
            if (nPressed)
            {
                _sim.SkipToNextStage(Time.unscaledTime);
            }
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
                if (_isPanelCollapsed)
                    SetRect(rt, new Vector2(0.87f, 0.94f), new Vector2(0.99f, 0.985f));
                else
                    SetRect(rt, new Vector2(0.64f, 0.94f), new Vector2(0.745f, 0.985f));
            }
        }

        private void OnBlackboardInteracted()
        {
            if (_sim.Stage == LessonStage.EnterClass ||
                _sim.Stage == LessonStage.ConfigureParams ||
                _sim.Stage == LessonStage.Quiz ||
                _sim.Stage == LessonStage.Results)
            {
                ShowStageModal();
            }
            else if (!_sim.AreParamsLocked)
            {
                ShowParametersModal();
            }
            else
            {
                ShowTeacherQuickModal();
            }
        }

        private void OnEvaluationUpdated(LiveCircuitEvaluation eval)
        {
            if (_statusText != null)
            {
                if (eval.IsOverLampRating)
                {
                    _statusText.text = "Cảnh báo: Pin > 6 V (vượt định mức đèn). " + eval.StatusMessage;
                    _statusText.color = ChalkWarn;
                }
                else
                {
                    _statusText.text = eval.StatusMessage;
                    _statusText.color = eval.CanRecord ? ChalkGreen :
                        eval.Reason == MeasurementEligibilityReason.ReversedPolarity ||
                        eval.Reason == MeasurementEligibilityReason.OverScale ? ChalkError : ChalkWarn;
                }
            }

            if (_recordBtn != null)
            {
                _recordBtn.interactable = eval.CanRecord;
            }

            if (_faultConfirmBtn != null && _sim.Stage == LessonStage.Stage3FaultFinding)
            {
                _faultConfirmBtn.interactable = _sim.IsCurrentFaultFixed(_bench.BuildSnapshot(), eval);
            }
        }

        private void OnCellRecorded(ReportCellId cellId, decimal value, SolutionEntry solution)
        {
            if (_cellTexts.TryGetValue(cellId, out TMP_Text txt))
            {
                bool isCurrent = cellId <= ReportCellId.I_B2_Pos2;
                txt.text = isCurrent ? $"{LessonFormat.Amps(value)} A" : $"{LessonFormat.Volts(value)} V";
            }

            if (_cellBgs.TryGetValue(cellId, out Image bg))
            {
                bg.color = CellDone;
            }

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

            if (_faultButtonsRow != null)
            {
                _faultButtonsRow.SetActive(_sim.Stage == LessonStage.Stage3FaultFinding);
            }
            if (_diagnosisRow != null)
            {
                _diagnosisRow.SetActive(_sim.Stage == LessonStage.Stage3FaultFinding);
            }
            if (_continueStage2Btn != null)
            {
                _continueStage2Btn.gameObject.SetActive(_sim.IsStage1PendingAdvance);
            }
            if (_recordBtn != null)
            {
                _recordBtn.gameObject.SetActive((_sim.Stage == LessonStage.Stage1Guided && !_sim.IsStage1PendingAdvance) ||
                                                _sim.Stage == LessonStage.Stage2Independent);
            }
            if (_paramsBtn != null)
            {
                _paramsBtn.interactable = !_sim.AreParamsLocked;
            }

            if (_sim.Stage == LessonStage.Stage3FaultFinding && _bench != null)
            {
                var preset = _sim.GetCurrentFaultPreset();
                if (preset != null)
                {
                    _bench.ApplyFaultPreset(preset);
                    RefreshDiagnosisButtons(preset);
                }
            }

            UpdateStagePromptText();

            if (_sim.Stage == LessonStage.EnterClass ||
                _sim.Stage == LessonStage.ConfigureParams ||
                _sim.Stage == LessonStage.Quiz ||
                _sim.Stage == LessonStage.Results)
            {
                ShowStageModal();
            }
            else
            {
                HideModal();
            }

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
                    decimal u0 = _sim.Params.BatteryVolts[0];
                    _stageTitleText.text = "Chặng 1: Làm theo hướng dẫn";
                    _teacherPromptText.text =
                        $"Dùng pin {LessonFormat.Volts(u0)} V. Mắc Ampe kế ở A(1) (dây nối ở A(2)), đóng K [E], bấm [Tab] rồi bấm \"Ghi số đo\". Sau đó mở K, đổi sang A(2) và ghi tiếp.";
                    break;
                case LessonStage.Stage2Independent:
                    _stageTitleText.text = $"Chặng 2: Tự làm ({_sim.RecordedValues.Count}/10 ô)";
                    _teacherPromptText.text =
                        "Đo 8 ô còn lại (4 ô Bảng 25.1 + 4 ô Bảng 25.2), tổng 10/10. Lắp Vôn kế vào V•NGUỒN và V•ĐÈN cho 2 mức pin của Bảng 25.2.";
                    break;
                case LessonStage.Stage3FaultFinding:
                    var preset = _sim.GetCurrentFaultPreset();
                    _stageTitleText.text = $"Chặng 3: Tìm lỗi ({_sim.CurrentFaultIndex + 1}/4)";
                    _teacherPromptText.text = preset != null
                        ? $"{preset.Title}\nHiện tượng: {preset.SymptomText}\nSửa xong bấm [Tab] → \"Xác nhận đã sửa\"."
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
            if (_progressRow != null) _progressRow.SetActive(showProgress);
            if (showProgress && _progressFill != null && _progressLabel != null)
            {
                if (_sim.Stage == LessonStage.InspectEquipment)
                {
                    int inspected = _sim.InspectedDevices.Count;
                    _progressFill.rectTransform.anchorMax = new Vector2(Mathf.Clamp01(inspected / 5f), 1f);
                    _progressFill.color = inspected >= 5 ? AccentGreen : ChalkGold;
                    _progressLabel.text = $"Kiểm kê: {inspected}/5 dụng cụ";
                }
                else
                {
                    int done = _sim.RecordedValues.Count;
                    _progressFill.rectTransform.anchorMax = new Vector2(Mathf.Clamp01(done / 10f), 1f);
                    _progressFill.color = done >= 10 ? AccentGreen : new Color(0.26f, 0.72f, 0.48f, 1f);
                    _progressLabel.text = $"Đã ghi {done}/10 ô";
                }
            }

            bool[] doneFlags =
            {
                _sim.Stage > LessonStage.InspectEquipment || _sim.InspectedDevices.Count >= 5,
                _sim.Stage > LessonStage.Stage2Independent || _sim.RecordedValues.Count >= 10,
                _sim.Stage > LessonStage.Stage3FaultFinding
            };
            bool[] activeFlags =
            {
                _sim.Stage == LessonStage.InspectEquipment,
                _sim.Stage == LessonStage.Stage1Guided || _sim.Stage == LessonStage.Stage2Independent,
                _sim.Stage == LessonStage.Stage3FaultFinding
            };

            for (int i = 0; i < 3; i++)
            {
                if (_stepDots[i] != null)
                {
                    _stepDots[i].sprite = doneFlags[i] ? _stepDoneSprite : _stepPendingSprite;
                    _stepDots[i].color = doneFlags[i] ? ChalkGreen : activeFlags[i] ? ChalkGold : new Color(0.75f, 0.80f, 0.76f, 0.7f);
                }
                if (_stepLabels[i] != null)
                {
                    _stepLabels[i].color = doneFlags[i] ? ChalkGreen : activeFlags[i] ? ChalkGold : new Color(0.82f, 0.86f, 0.82f, 0.8f);
                }
            }
        }

        private void RefreshTableHeaders()
        {
            if (_sim == null) return;
            for (int i = 0; i < 3; i++)
            {
                if (_t1Headers[i] != null)
                {
                    _t1Headers[i].text = $"{LessonFormat.Volts(_sim.Params.BatteryVolts[i])} V";
                }
            }
            if (_t2Headers[0] != null)
            {
                _t2Headers[0].text = $"{LessonFormat.Volts(_sim.Params.BatteryVolts[_sim.Params.VoltageBatteryIndexA])} V";
            }
            if (_t2Headers[1] != null)
            {
                _t2Headers[1].text = $"{LessonFormat.Volts(_sim.Params.BatteryVolts[_sim.Params.VoltageBatteryIndexB])} V";
            }
        }

        private void OnRecordClicked()
        {
            if (_sim.CommitCurrentMeasurement(out SolutionEntry? sol, Time.unscaledTime, autoAdvance: false))
            {
                if (_sim.IsStage1PendingAdvance)
                {
                    decimal u0 = _sim.Params.BatteryVolts[0];
                    decimal i0 = CircuitMath.RoundCurrent(CircuitMath.CalculateRawCurrent(u0, _sim.Params.LampResistanceOhms, 0m));
                    ShowSolutionCard(new SolutionEntry(
                        "Hoàn thành Chặng 1",
                        $"dòng điện tại A(1) và A(2) với pin {LessonFormat.Volts(u0)} V.",
                        $"I tại A(1) = I tại A(2) = {LessonFormat.Volts(u0)} / {LessonFormat.Ohms(_sim.Params.LampResistanceOhms)} ≈ {LessonFormat.Amps(i0)} A.",
                        "Trong mạch nối tiếp, cường độ dòng điện như nhau tại mọi điểm. Bấm \"Tiếp tục → Chặng 2\" khi đọc xong."));
                    if (_recordBtn != null) _recordBtn.gameObject.SetActive(false);
                    if (_continueStage2Btn != null) _continueStage2Btn.gameObject.SetActive(true);
                }

                UpdateStagePromptText();
                _bench?.RefreshCircuit();
            }
        }

        private void OnHintClicked()
        {
            _currentHintLevel = (_currentHintLevel % 3) + 1;
            _sim.RegisterHintUsed(_currentHintLevel);
            string costNote = _currentHintLevel == 1 ? " (miễn phí)" : " (−3 điểm)";

            if (_sim.Stage == LessonStage.Stage3FaultFinding)
            {
                var p = _sim.GetCurrentFaultPreset();
                if (p != null && _hintText != null)
                {
                    _hintText.text = _currentHintLevel == 1 ? $"Gợi ý 1{costNote}: {p.HintLevel1}" :
                                     _currentHintLevel == 2 ? $"Gợi ý 2{costNote}: Em thử nhìn kỹ {p.HintLevel2Device}." :
                                                              $"Gợi ý 3{costNote}: {p.HintLevel3Action}";
                }
                return;
            }

            if (_hintText != null)
            {
                _hintText.text = _currentHintLevel == 1
                    ? $"Gợi ý 1{costNote}: Mở K [E] trước khi đổi pin hoặc di chuyển dụng cụ. Chốt (+) luôn hướng về cực (+) pin."
                    : _currentHintLevel == 2
                        ? $"Gợi ý 2{costNote}: Kiểm tra dây nối đã bắc qua ô A còn lại chưa, và Vôn kế đã đặt đúng V•NGUỒN hay V•ĐÈN chưa."
                        : $"Gợi ý 3{costNote}: Đóng K [E], đợi số đo hiện rõ trên đồng hồ rồi bấm [Tab] → \"Ghi số đo\".";
            }
        }

        private void RefreshDiagnosisButtons(FaultCircuitPreset preset)
        {
            if (_diagnosisFeedback != null)
            {
                _diagnosisFeedback.text = "Theo em lỗi là gì?";
                _diagnosisFeedback.color = new Color(1f, 0.90f, 0.55f);
            }

            for (int i = 0; i < _diagnosisBtns.Length; i++)
            {
                if (_diagnosisBtns[i] == null) continue;
                bool active = preset != null && preset.DiagnosisOptions != null && i < preset.DiagnosisOptions.Length;
                _diagnosisBtns[i].gameObject.SetActive(active);
                if (!active) continue;

                var lbl = _diagnosisBtns[i].GetComponentInChildren<TMP_Text>();
                if (lbl != null) lbl.text = preset.DiagnosisOptions[i];

                int choiceIdx = i;
                _diagnosisBtns[i].onClick.RemoveAllListeners();
                _diagnosisBtns[i].onClick.AddListener(() =>
                {
                    if (_sim.AnswerFaultDiagnosis(choiceIdx, out bool ok) && _diagnosisFeedback != null)
                    {
                        _diagnosisFeedback.text = ok
                            ? "[Đúng] Giờ em hãy sửa mạch rồi bấm Xác nhận đã sửa!"
                            : "[Chưa đúng] Quan sát lại đèn và kim đồng hồ nhé.";
                        _diagnosisFeedback.color = ok ? new Color(0.55f, 0.96f, 0.68f) : new Color(1f, 0.62f, 0.45f);
                    }
                });
            }
        }

        private void OnFaultConfirmClicked()
        {
            if (_bench == null) return;
            if (_sim.ConfirmFaultFixed(_bench.BuildSnapshot(), _sim.LatestEvaluation, out SolutionEntry? sol))
            {
                if (sol.HasValue) ShowSolutionCard(sol.Value);
                var next = _sim.GetCurrentFaultPreset();
                if (next != null)
                {
                    if (_bench != null) _bench.ApplyFaultPreset(next);
                    RefreshDiagnosisButtons(next);
                }
                UpdateStagePromptText();
            }
        }

        private void OnFaultSkipClicked()
        {
            _sim.SkipCurrentFault();
            if (_sim.Stage == LessonStage.Stage3FaultFinding)
            {
                var next = _sim.GetCurrentFaultPreset();
                if (next != null)
                {
                    if (_bench != null) _bench.ApplyFaultPreset(next);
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

        private void ShowStageModal()
        {
            if (_modalRoot == null) return;
            ClearModalContent();
            _modalRoot.SetActive(true);
            UnlockCursorForUI();

            switch (_sim.Stage)
            {
                case LessonStage.EnterClass:
                    _modalTitle.text = "KHTN 8 – BÀI 25: ĐO CƯỜNG ĐỘ DÒNG ĐIỆN VÀ HIỆU ĐIỆN THẾ";
                    _modalBody.text =
                        "Cô giáo: \"Chào các em. Hôm nay lớp mình thực hành đo cường độ dòng điện và hiệu điện thế. " +
                        "Em sẽ qua ba chặng: làm theo hướng dẫn, tự làm, rồi tìm lỗi.\"\n\n" +
                        "Phím tắt: WASD di chuyển | E tương tác | Giữ chuột trái kéo/thả | R xoay cực | Tab bật/tắt chuột | N nhảy chặng.";
                    AddModalButton("Bắt đầu tiết học", AccentGreen, new Vector2(0.32f, 0.08f), new Vector2(0.68f, 0.22f), () =>
                    {
                        _sim.StartClass();
                    });
                    break;

                case LessonStage.ConfigureParams:
                    ShowParametersModal();
                    break;

                case LessonStage.Quiz:
                    BuildQuizModalContent();
                    break;

                case LessonStage.Results:
                    BuildResultsModalContent();
                    break;
            }
        }

        private void ShowTeacherQuickModal()
        {
            ClearModalContent();
            _modalRoot.SetActive(true);
            UnlockCursorForUI();
            _modalTitle.text = "NHIỆM VỤ HIỆN TẠI – BÀI 25";
            _modalBody.text = _teacherPromptText != null ? _teacherPromptText.text : string.Empty;
            AddModalButton("Đóng & Tiếp tục", AccentBlue, new Vector2(0.35f, 0.08f), new Vector2(0.65f, 0.22f), HideModal);
        }

        private void ShowParametersModal()
        {
            ClearModalContent();
            _modalRoot.SetActive(true);
            UnlockCursorForUI();
            _draftParams = _sim.Params.Clone();

            _modalTitle.text = "CẤU HÌNH THAM SỐ THÍ NGHIỆM (BÀI 25)";
            _modalBody.text = "Chỉnh các tham số của thí nghiệm (chỉ chỉnh được trước Chặng 1):";

            TMP_Text errText = CreateText("ParamError", _modalContentArea, string.Empty, 16, Color.red, TextAlignmentOptions.Center);
            SetRect(errText.rectTransform, new Vector2(0.04f, 0.14f), new Vector2(0.96f, 0.22f));

            void RefreshDraftUi()
            {
                ClearChildren(_modalContentArea, keepName: "ParamError");
                BuildParamRow(_modalContentArea, 0.84f,
                    $"Pin U1/U2/U3: {LessonFormat.Volts(_draftParams.BatteryVolts[0])} / {LessonFormat.Volts(_draftParams.BatteryVolts[1])} / {LessonFormat.Volts(_draftParams.BatteryVolts[2])} V",
                    "Pin càng lớn thì hiệu điện thế giữa hai cực càng lớn.",
                    "U3 -1,5", () => { _draftParams.BatteryVolts[2] = Mathf.Max(4.5f, (float)_draftParams.BatteryVolts[2] - 1.5f) is float f ? (decimal)f : 6m; RefreshDraftUi(); },
                    "U3 +1,5", () => { _draftParams.BatteryVolts[2] = Mathf.Min(9.0f, (float)_draftParams.BatteryVolts[2] + 1.5f) is float f ? (decimal)f : 6m; RefreshDraftUi(); });

                BuildParamRow(_modalContentArea, 0.68f,
                    $"Điện trở bóng đèn R = {LessonFormat.Ohms(_draftParams.LampResistanceOhms)} Ω",
                    "Với cùng một pin, R càng lớn thì dòng điện càng nhỏ, đèn càng tối.",
                    "R -1 Ω", () => { _draftParams.LampResistanceOhms = Math.Max(6m, _draftParams.LampResistanceOhms - 1m); RefreshDraftUi(); },
                    "R +1 Ω", () => { _draftParams.LampResistanceOhms = Math.Min(24m, _draftParams.LampResistanceOhms + 1m); RefreshDraftUi(); });

                BuildParamRow(_modalContentArea, 0.52f,
                    $"Thang Ampe kế: 0 – {LessonFormat.Volts(_draftParams.AmmeterMaxAmps)} A | Vôn kế: 0 – {LessonFormat.Volts(_draftParams.VoltmeterMaxVolts)} V",
                    "Chọn thang lớn hơn dòng/áp cần đo; vượt thang sẽ không ghi được.",
                    "Đổi thang A", () => { _draftParams.AmmeterMaxAmps = _draftParams.AmmeterMaxAmps == 0.6m ? 3.0m : 0.6m; RefreshDraftUi(); },
                    "Đổi thang V", () => { _draftParams.VoltmeterMaxVolts = _draftParams.VoltmeterMaxVolts == 7.5m ? 15.0m : 7.5m; RefreshDraftUi(); });

                BuildParamRow(_modalContentArea, 0.42f,
                    $"Bảng 25.2 đo: Pin {_draftParams.VoltageBatteryIndexA + 1} & Pin {_draftParams.VoltageBatteryIndexB + 1} | Lời giải: {(_draftParams.SolutionMode == SolutionDisplayMode.AfterEachCell ? "Sau mỗi ô" : "Cuối bài")}",
                    "Chọn 2 mức pin để so sánh U nguồn và U đèn; chọn thời điểm hiện Lời giải.",
                    "Đổi 2 pin", () =>
                    {
                        if (_draftParams.VoltageBatteryIndexB == 1) _draftParams.VoltageBatteryIndexB = 2;
                        else { _draftParams.VoltageBatteryIndexA = 0; _draftParams.VoltageBatteryIndexB = 1; }
                        RefreshDraftUi();
                    },
                    "Chế độ Lời giải", () =>
                    {
                        _draftParams.SolutionMode = _draftParams.SolutionMode == SolutionDisplayMode.AfterEachCell
                            ? SolutionDisplayMode.AtEnd : SolutionDisplayMode.AfterEachCell;
                        RefreshDraftUi();
                    });

                // Bảng I dự kiến theo 3 mức pin để người chơi tự đối chiếu với thang đo
                var sb = new StringBuilder("I dự kiến (I = U / R):  ");
                for (int i = 0; i < 3; i++)
                {
                    decimal u = _draftParams.BatteryVolts[i];
                    decimal rawI = u / _draftParams.LampResistanceOhms;
                    decimal roundedI = CircuitMath.RoundCurrent(rawI);
                    string colorHex = rawI > _draftParams.AmmeterMaxAmps ? "#FF7070" : "#80F5B0";
                    if (i > 0) sb.Append("   |   ");
                    sb.Append($"U{i + 1}={LessonFormat.Volts(u)}V → <color={colorHex}>{LessonFormat.Amps(roundedI)} A</color>");
                }
                TMP_Text expectedText = CreateText("ExpectedI", _modalContentArea, sb.ToString(), 15, Color.white, TextAlignmentOptions.Center);
                SetRect(expectedText.rectTransform, new Vector2(0.04f, 0.23f), new Vector2(0.96f, 0.30f));

                bool valid = _draftParams.Validate(out string err);
                errText.text = valid ? string.Empty : err;

                Button resetBtn = CreateButton("ResetParamsBtn", _modalContentArea, "Khôi phục mặc định", AccentAmber, _font, 16);
                SetRect(resetBtn.GetComponent<RectTransform>(), new Vector2(0.12f, 0.01f), new Vector2(0.45f, 0.12f));
                resetBtn.onClick.AddListener(() => { _draftParams.ResetDefaults(); RefreshDraftUi(); });

                Button startBtn = CreateButton("StartExpBtn", _modalContentArea, "Bắt đầu thí nghiệm", AccentGreen, _font, 18);
                SetRect(startBtn.GetComponent<RectTransform>(), new Vector2(0.55f, 0.01f), new Vector2(0.88f, 0.12f));
                startBtn.interactable = valid;
                startBtn.onClick.AddListener(() =>
                {
                    if (_sim.ApplyParameters(_draftParams, out string e))
                    {
                        _bench?.ApplyLessonParameters(_sim.Params);
                        _sim.StartExperiment(Time.unscaledTime, out _);
                    }
                    else
                    {
                        errText.text = e;
                    }
                });
            }

            RefreshDraftUi();
        }

        private void BuildParamRow(
            Transform parent,
            float yTop,
            string title,
            string note,
            string btnALabel,
            Action onBtnA,
            string btnBLabel,
            Action onBtnB)
        {
            TMP_Text t = CreateText("Title", parent, $"{title}\n<size=13><color=#B8C8DC>{note}</color></size>", 16, Color.white, TextAlignmentOptions.Left);
            SetRect(t.rectTransform, new Vector2(0.04f, yTop - 0.13f), new Vector2(0.62f, yTop));

            Button bA = CreateButton("BtnA", parent, btnALabel, AccentBlue, _font, 14);
            SetRect(bA.GetComponent<RectTransform>(), new Vector2(0.64f, yTop - 0.11f), new Vector2(0.79f, yTop - 0.02f));
            bA.onClick.AddListener(() => onBtnA());

            Button bB = CreateButton("BtnB", parent, btnBLabel, AccentBlue, _font, 14);
            SetRect(bB.GetComponent<RectTransform>(), new Vector2(0.81f, yTop - 0.11f), new Vector2(0.96f, yTop - 0.02f));
            bB.onClick.AddListener(() => onBtnB());
        }

        private void BuildQuizModalContent()
        {
            QuizQuestion q = _sim.GetCurrentQuizQuestion();
            if (q == null)
            {
                HideModal();
                return;
            }

            _quizAnsweredCurrent = false;
            _modalTitle.text = $"CÂU HỎI CUỐI BÀI ({_sim.CurrentQuizIndex + 1}/3)";
            _modalBody.text = q.Prompt;

            TMP_Text feedback = CreateText("QuizFeedback", _modalContentArea, string.Empty, 16, new Color(0.55f, 0.96f, 0.68f), TextAlignmentOptions.Left);
            SetRect(feedback.rectTransform, new Vector2(0.06f, 0.04f), new Vector2(0.94f, 0.22f));

            for (int i = 0; i < q.Options.Length; i++)
            {
                int idx = i;
                float yMax = 0.92f - i * 0.18f;
                Button optBtn = CreateButton($"Option_{i}", _modalContentArea, q.Options[i], AccentBlue, _font, 16);
                SetRect(optBtn.GetComponent<RectTransform>(), new Vector2(0.06f, yMax - 0.14f), new Vector2(0.94f, yMax));
                optBtn.onClick.AddListener(() =>
                {
                    if (_quizAnsweredCurrent) return;
                    _quizAnsweredCurrent = true;
                    _sim.AnswerCurrentQuiz(idx, Time.unscaledTime, out bool ok, out string exp);
                    feedback.text = (ok ? "[Đúng] Chính xác! " : "[Chưa đúng] ") + exp;
                    feedback.color = ok ? new Color(0.55f, 0.96f, 0.68f) : new Color(1f, 0.65f, 0.45f);

                    if (_sim.Stage == LessonStage.Quiz)
                    {
                        Button nextBtn = CreateButton("NextQ", _modalContentArea, "Câu tiếp theo →", AccentGreen, _font, 16);
                        SetRect(nextBtn.GetComponent<RectTransform>(), new Vector2(0.68f, 0.02f), new Vector2(0.94f, 0.14f));
                        nextBtn.onClick.AddListener(ShowStageModal);
                    }
                });
            }
        }

        private void BuildResultsModalContent()
        {
            var score = _sim.CalculateScore();
            string stars = $"{score.Stars}/3 sao";
            int totalSec = Mathf.RoundToInt(score.ElapsedSeconds);
            string timeLabel = $"{totalSec / 60:00}:{totalSec % 60:00}";
            string praise = score.TotalScore >= 85
                ? "Xuất sắc! Em đã làm đủ hai bảng và sửa hết lỗi."
                : score.TotalScore >= 60
                    ? "Khá tốt! Em đã nắm được cách đo I và U."
                    : "Em đã hoàn thành tiết thực hành. Hãy chơi lại để cải thiện điểm nhé.";

            _modalTitle.text = $"KẾT QUẢ BÀI 25: {score.TotalScore}/100 ĐIỂM  ({stars})";
            _modalBody.text =
                $"{praise}\n" +
                $"• Điểm: Bảng {score.TableScore}/40 | Tìm lỗi {score.FaultScore}/24 | Trắc nghiệm {score.QuizScore}/18 | Gợi ý {score.NoHintBonus}/10 | Tốc độ {score.SpeedBonus}/8\n" +
                $"• Thời gian: {timeLabel} | Số lần dùng gợi ý: {score.HintCount}\n" +
                "Nhận xét 1: Trong mạch nối tiếp, I như nhau tại mọi điểm. Nhận xét 2: U nguồn tăng thì I tăng, đèn sáng hơn; U đèn = U nguồn.";

            TMP_Text detailText = CreateText("StepsList", _modalContentArea,
                "Bấm \"Xem lời giải từng bước\" hoặc bấm từng ô ở bảng bên phải để xem chi tiết.",
                14, new Color(0.88f, 0.94f, 1f), TextAlignmentOptions.TopLeft);
            SetRect(detailText.rectTransform, new Vector2(0.04f, 0.18f), new Vector2(0.96f, 0.95f));

            Button viewStepsBtn = CreateButton("ViewSolutionsBtn", _modalContentArea, "Lời giải từng bước", AccentBlue, _font, 14);
            SetRect(viewStepsBtn.GetComponent<RectTransform>(), new Vector2(0.04f, 0.02f), new Vector2(0.28f, 0.14f));
            viewStepsBtn.onClick.AddListener(() =>
            {
                var sb = new StringBuilder();
                foreach (ReportCellId id in Enum.GetValues(typeof(ReportCellId)))
                {
                    if (id != ReportCellId.None && _sim.TryGetSolutionForCell(id, out SolutionEntry s))
                    {
                        sb.Append("• ").Append(s.Title).Append(": ").AppendLine(s.Calculation);
                    }
                }
                detailText.text = sb.Length > 0 ? sb.ToString() : "Chưa có ô nào được ghi (bạn đã nhảy nhanh qua chặng).";
            });

            Button closeBtn = CreateButton("CloseResultsBtn", _modalContentArea, "Đóng", AccentBlue, _font, 14);
            SetRect(closeBtn.GetComponent<RectTransform>(), new Vector2(0.30f, 0.02f), new Vector2(0.45f, 0.14f));
            closeBtn.onClick.AddListener(HideModal);

            Button changeParamsBtn = CreateButton("ChangeParamsBtn", _modalContentArea, "Đổi tham số", AccentAmber, _font, 14);
            SetRect(changeParamsBtn.GetComponent<RectTransform>(), new Vector2(0.47f, 0.02f), new Vector2(0.68f, 0.14f));
            changeParamsBtn.onClick.AddListener(() =>
            {
                ResetTableVisuals();
                _sim.Replay(keepParams: false, Time.unscaledTime);
            });

            Button replayBtn = CreateButton("ReplayKeepParamsBtn", _modalContentArea, "Chơi lại (giữ tham số)", AccentGreen, _font, 14);
            SetRect(replayBtn.GetComponent<RectTransform>(), new Vector2(0.70f, 0.02f), new Vector2(0.96f, 0.14f));
            replayBtn.onClick.AddListener(() =>
            {
                ResetTableVisuals();
                _sim.Replay(keepParams: true, Time.unscaledTime);
            });
        }

        private void ResetTableVisuals()
        {
            foreach (var kv in _cellTexts) kv.Value.text = "--";
            foreach (var kv in _cellBgs) kv.Value.color = CellMissing;
            RefreshProgressAndStepBadges();
        }

        private void HideModal()
        {
            if (_modalRoot != null) _modalRoot.SetActive(false);
        }

        private void ClearModalContent()
        {
            if (_modalContentArea == null) return;
            for (int i = _modalContentArea.childCount - 1; i >= 0; i--)
            {
                Destroy(_modalContentArea.GetChild(i).gameObject);
            }
        }

        private static void ClearChildren(Transform root, string keepName)
        {
            for (int i = root.childCount - 1; i >= 0; i--)
            {
                var child = root.GetChild(i).gameObject;
                if (child.name != keepName) Destroy(child);
            }
        }

        private static void UnlockCursorForUI()
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        private void BuildUI()
        {
            // Nút thu gọn/mở rộng bảng phấn bên phải (phím H)
            _collapseToggleBtn = CreateButton("CollapseHudBtn", transform, "Thu gọn [H]", AccentWood, _font, 12);
            _collapseToggleLabel = _collapseToggleBtn.GetComponentInChildren<TMP_Text>();
            _collapseToggleBtn.onClick.AddListener(TogglePanelCollapsed);

            // Panel bảng phấn bên phải (rộng 24%, không che bàn thí nghiệm)
            _sidePanel = CreateSlicedPanel("LessonSidePanel", transform, _boardSprite, PanelBg);
            RectTransform sideRt = _sidePanel.GetComponent<RectTransform>();
            SetRect(sideRt, new Vector2(0.75f, 0.03f), new Vector2(0.99f, 0.97f));

            // 3 bước tiến độ nhỏ (dùng sprite vẽ tay, tránh glyph ✓ bị thiếu)
            string[] stepNames = { "Kiểm kê", "Đo 10 ô", "Tìm lỗi" };
            for (int i = 0; i < 3; i++)
            {
                float xMin = 0.05f + i * 0.305f;
                var dotGo = new GameObject($"StepDot_{i}");
                dotGo.transform.SetParent(_sidePanel.transform, false);
                var dotRt = dotGo.AddComponent<RectTransform>();
                SetRect(dotRt, new Vector2(xMin, 0.935f), new Vector2(xMin + 0.06f, 0.968f));
                _stepDots[i] = dotGo.AddComponent<Image>();
                _stepDots[i].preserveAspect = true;
                _stepDots[i].sprite = _stepPendingSprite;
                _stepDots[i].raycastTarget = false;

                _stepLabels[i] = CreateText($"StepLbl_{i}", _sidePanel.transform, stepNames[i], 11, ChalkWhite, TextAlignmentOptions.Left);
                SetRect(_stepLabels[i].rectTransform, new Vector2(xMin + 0.065f, 0.932f), new Vector2(xMin + 0.30f, 0.972f));
            }

            _stageTitleText = CreateText("StageTitle", _sidePanel.transform, "BÀI 25", 16, ChalkGold, TextAlignmentOptions.Left);
            _stageTitleText.fontStyle = FontStyles.Bold;
            SetRect(_stageTitleText.rectTransform, new Vector2(0.05f, 0.875f), new Vector2(0.95f, 0.928f));

            _teacherPromptText = CreateText("TeacherPrompt", _sidePanel.transform, string.Empty, 12.5f, ChalkWhite, TextAlignmentOptions.TopLeft);
            SetRect(_teacherPromptText.rectTransform, new Vector2(0.05f, 0.745f), new Vector2(0.95f, 0.870f));

            // Thanh tiến độ "Đã ghi x/10 ô" / "Kiểm kê x/5 dụng cụ"
            _progressRow = CreateSlicedPanel("ProgressBarBg", _sidePanel.transform, _btnSprite, new Color(0.08f, 0.16f, 0.13f, 0.95f));
            SetRect(_progressRow.GetComponent<RectTransform>(), new Vector2(0.05f, 0.700f), new Vector2(0.95f, 0.738f));
            var fillGo = CreateSlicedPanel("ProgressFill", _progressRow.transform, _btnSprite, AccentGreen);
            _progressFill = fillGo.GetComponent<Image>();
            SetRect(_progressFill.rectTransform, new Vector2(0f, 0f), new Vector2(0f, 1f));
            _progressLabel = CreateText("ProgressLabel", _progressRow.transform, "Đã ghi 0/10 ô", 11.5f, ChalkWhite, TextAlignmentOptions.Center);
            _progressLabel.fontStyle = FontStyles.Bold;
            SetRect(_progressLabel.rectTransform, Vector2.zero, Vector2.one);
            _progressLabel.raycastTarget = false;

            _statusText = CreateText("StatusText", _sidePanel.transform, string.Empty, 12, ChalkWarn, TextAlignmentOptions.TopLeft);
            SetRect(_statusText.rectTransform, new Vector2(0.05f, 0.630f), new Vector2(0.95f, 0.694f));

            // Nút hành động
            _recordBtn = CreateButton("RecordMeasureBtn", _sidePanel.transform, "Ghi số đo", AccentGreen, _font, 13.5f);
            SetRect(_recordBtn.GetComponent<RectTransform>(), new Vector2(0.05f, 0.562f), new Vector2(0.43f, 0.620f));
            _recordBtn.onClick.AddListener(OnRecordClicked);
            _recordBtn.interactable = false;

            _continueStage2Btn = CreateButton("ContinueStage2Btn", _sidePanel.transform, "Tiếp tục →", AccentGreen, _font, 12.5f);
            SetRect(_continueStage2Btn.GetComponent<RectTransform>(), new Vector2(0.05f, 0.562f), new Vector2(0.43f, 0.620f));
            _continueStage2Btn.onClick.AddListener(() => _sim.ConfirmAdvanceToStage2());
            _continueStage2Btn.gameObject.SetActive(false);

            _hintBtn = CreateButton("HintBtn", _sidePanel.transform, "Gợi ý", AccentAmber, _font, 12.5f);
            SetRect(_hintBtn.GetComponent<RectTransform>(), new Vector2(0.45f, 0.562f), new Vector2(0.69f, 0.620f));
            _hintBtn.onClick.AddListener(OnHintClicked);

            _paramsBtn = CreateButton("ParamsBtn", _sidePanel.transform, "Tham số", AccentBlue, _font, 12.5f);
            SetRect(_paramsBtn.GetComponent<RectTransform>(), new Vector2(0.71f, 0.562f), new Vector2(0.95f, 0.620f));
            _paramsBtn.onClick.AddListener(ShowParametersModal);

            _faultButtonsRow = new GameObject("FaultButtonsRow");
            _faultButtonsRow.transform.SetParent(_sidePanel.transform, false);
            RectTransform fRt = _faultButtonsRow.AddComponent<RectTransform>();
            SetRect(fRt, new Vector2(0.05f, 0.562f), new Vector2(0.95f, 0.620f));
            _faultConfirmBtn = CreateButton("ConfirmFaultBtn", _faultButtonsRow.transform, "Xác nhận sửa", AccentGreen, _font, 12.5f);
            SetRect(_faultConfirmBtn.GetComponent<RectTransform>(), new Vector2(0f, 0f), new Vector2(0.60f, 1f));
            _faultConfirmBtn.onClick.AddListener(OnFaultConfirmClicked);
            _faultSkipBtn = CreateButton("SkipFaultBtn", _faultButtonsRow.transform, "Bỏ qua", AccentAmber, _font, 12.5f);
            SetRect(_faultSkipBtn.GetComponent<RectTransform>(), new Vector2(0.63f, 0f), new Vector2(1f, 1f));
            _faultSkipBtn.onClick.AddListener(OnFaultSkipClicked);
            _faultButtonsRow.SetActive(false);

            _diagnosisRow = new GameObject("FaultDiagnosisRow");
            _diagnosisRow.transform.SetParent(_sidePanel.transform, false);
            RectTransform dRt = _diagnosisRow.AddComponent<RectTransform>();
            SetRect(dRt, new Vector2(0.05f, 0.490f), new Vector2(0.95f, 0.556f));
            _diagnosisFeedback = CreateText("DiagPrompt", _diagnosisRow.transform, "Theo em lỗi là gì?", 11, ChalkWarn, TextAlignmentOptions.Left);
            SetRect(_diagnosisFeedback.rectTransform, new Vector2(0f, 0.56f), new Vector2(1f, 1f));
            for (int i = 0; i < 3; i++)
            {
                float xMin = i * 0.34f;
                _diagnosisBtns[i] = CreateButton($"Diag_{i}", _diagnosisRow.transform, $"Lỗi {i + 1}", AccentBlue, _font, 10.5f);
                SetRect(_diagnosisBtns[i].GetComponent<RectTransform>(), new Vector2(xMin, 0f), new Vector2(xMin + 0.32f, 0.52f));
            }
            _diagnosisRow.SetActive(false);

            _hintText = CreateText("HintText", _sidePanel.transform, string.Empty, 11.5f, ChalkWarn, TextAlignmentOptions.TopLeft);
            SetRect(_hintText.rectTransform, new Vector2(0.05f, 0.490f), new Vector2(0.95f, 0.556f));

            // Bảng 25.1
            TMP_Text t1Title = CreateText("T1Title", _sidePanel.transform, "Bảng 25.1: Cường độ dòng điện I (A)", 12.5f, ChalkGold, TextAlignmentOptions.Left);
            t1Title.fontStyle = FontStyles.Bold;
            SetRect(t1Title.rectTransform, new Vector2(0.05f, 0.440f), new Vector2(0.95f, 0.482f));
            BuildTable251(_sidePanel.transform);

            // Bảng 25.2
            TMP_Text t2Title = CreateText("T2Title", _sidePanel.transform, "Bảng 25.2: Hiệu điện thế U (V)", 12.5f, ChalkGold, TextAlignmentOptions.Left);
            t2Title.fontStyle = FontStyles.Bold;
            SetRect(t2Title.rectTransform, new Vector2(0.05f, 0.235f), new Vector2(0.95f, 0.275f));
            BuildTable252(_sidePanel.transform);

            // Khung Lời giải (góc dưới trái, phong cách bảng phấn)
            _solutionCard = CreateSlicedPanel("SolutionCard", transform, _cardSprite, CardBg);
            SetRect(_solutionCard.GetComponent<RectTransform>(), new Vector2(0.02f, 0.04f), new Vector2(0.46f, 0.24f));
            _solutionTitle = CreateText("SolTitle", _solutionCard.transform, "Lời giải", 15, ChalkGreen, TextAlignmentOptions.Left);
            _solutionTitle.fontStyle = FontStyles.Bold;
            SetRect(_solutionTitle.rectTransform, new Vector2(0.04f, 0.72f), new Vector2(0.84f, 0.94f));
            _solutionBody = CreateText("SolBody", _solutionCard.transform, string.Empty, 13, ChalkWhite, TextAlignmentOptions.TopLeft);
            SetRect(_solutionBody.rectTransform, new Vector2(0.04f, 0.08f), new Vector2(0.96f, 0.70f));
            Button closeSol = CreateButton("CloseSol", _solutionCard.transform, "×", AccentWood, _font, 15);
            SetRect(closeSol.GetComponent<RectTransform>(), new Vector2(0.88f, 0.74f), new Vector2(0.97f, 0.93f));
            closeSol.onClick.AddListener(() => _solutionCard.SetActive(false));
            _solutionCard.SetActive(false);

            // Modal overlay (Cảnh 0, 2, 6, 7) — bảng phấn bo góc + viền gỗ
            _modalRoot = CreatePanel("LessonModal", transform, new Color(0.04f, 0.07f, 0.06f, 0.80f));
            SetRect(_modalRoot.GetComponent<RectTransform>(), Vector2.zero, Vector2.one);
            GameObject card = CreateSlicedPanel("ModalCard", _modalRoot.transform, _boardSprite, CardBg);
            SetRect(card.GetComponent<RectTransform>(), new Vector2(0.16f, 0.11f), new Vector2(0.84f, 0.89f));

            _modalTitle = CreateText("ModalTitle", card.transform, string.Empty, 21, ChalkGold, TextAlignmentOptions.Center);
            _modalTitle.fontStyle = FontStyles.Bold;
            SetRect(_modalTitle.rectTransform, new Vector2(0.05f, 0.86f), new Vector2(0.95f, 0.95f));
            _modalBody = CreateText("ModalBody", card.transform, string.Empty, 15.5f, ChalkWhite, TextAlignmentOptions.TopLeft);
            SetRect(_modalBody.rectTransform, new Vector2(0.06f, 0.66f), new Vector2(0.94f, 0.84f));

            GameObject area = new GameObject("ModalContentArea");
            area.transform.SetParent(card.transform, false);
            RectTransform areaRt = area.AddComponent<RectTransform>();
            SetRect(areaRt, new Vector2(0.04f, 0.05f), new Vector2(0.96f, 0.64f));
            _modalContentArea = area.transform;
            _modalRoot.SetActive(false);
        }

        private void BuildTable251(Transform parent)
        {
            Color rowLabelBg = new Color(0.11f, 0.25f, 0.20f, 0.95f);
            string[] cols = { "Vị trí", "1,5 V", "3,0 V", "6,0 V" };
            for (int c = 0; c < 4; c++)
            {
                float xMin = 0.05f + c * 0.228f;
                TMP_Text h = CreateCellBox(parent, cols[c], new Vector2(xMin, 0.39f), new Vector2(xMin + 0.218f, 0.435f), AccentBlue, out _);
                if (c > 0) _t1Headers[c - 1] = h;
            }

            CreateCellBox(parent, "Vị trí (1)", new Vector2(0.05f, 0.335f), new Vector2(0.268f, 0.382f), rowLabelBg, out _);
            CreateReportCell(parent, ReportCellId.I_B0_Pos1, new Vector2(0.278f, 0.335f), new Vector2(0.496f, 0.382f));
            CreateReportCell(parent, ReportCellId.I_B1_Pos1, new Vector2(0.506f, 0.335f), new Vector2(0.724f, 0.382f));
            CreateReportCell(parent, ReportCellId.I_B2_Pos1, new Vector2(0.734f, 0.335f), new Vector2(0.952f, 0.382f));

            CreateCellBox(parent, "Vị trí (2)", new Vector2(0.05f, 0.280f), new Vector2(0.268f, 0.327f), rowLabelBg, out _);
            CreateReportCell(parent, ReportCellId.I_B0_Pos2, new Vector2(0.278f, 0.280f), new Vector2(0.496f, 0.327f));
            CreateReportCell(parent, ReportCellId.I_B1_Pos2, new Vector2(0.506f, 0.280f), new Vector2(0.724f, 0.327f));
            CreateReportCell(parent, ReportCellId.I_B2_Pos2, new Vector2(0.734f, 0.280f), new Vector2(0.952f, 0.327f));
        }

        private void BuildTable252(Transform parent)
        {
            Color rowLabelBg = new Color(0.11f, 0.25f, 0.20f, 0.95f);
            string[] cols = { "Điểm đo", "1,5 V", "3,0 V" };
            for (int c = 0; c < 3; c++)
            {
                float xMin = 0.05f + c * 0.302f;
                TMP_Text h = CreateCellBox(parent, cols[c], new Vector2(xMin, 0.182f), new Vector2(xMin + 0.292f, 0.228f), AccentBlue, out _);
                if (c > 0) _t2Headers[c - 1] = h;
            }

            CreateCellBox(parent, "U nguồn", new Vector2(0.05f, 0.118f), new Vector2(0.342f, 0.172f), rowLabelBg, out _);
            CreateReportCell(parent, ReportCellId.U_A_Source, new Vector2(0.352f, 0.118f), new Vector2(0.644f, 0.172f));
            CreateReportCell(parent, ReportCellId.U_B_Source, new Vector2(0.654f, 0.118f), new Vector2(0.946f, 0.172f));

            CreateCellBox(parent, "U đèn", new Vector2(0.05f, 0.054f), new Vector2(0.342f, 0.108f), rowLabelBg, out _);
            CreateReportCell(parent, ReportCellId.U_A_Lamp, new Vector2(0.352f, 0.054f), new Vector2(0.644f, 0.108f));
            CreateReportCell(parent, ReportCellId.U_B_Lamp, new Vector2(0.654f, 0.054f), new Vector2(0.946f, 0.108f));
        }

        private void CreateReportCell(Transform parent, ReportCellId cellId, Vector2 min, Vector2 max)
        {
            TMP_Text txt = CreateCellBox(parent, "--", min, max, CellMissing, out GameObject box);
            _cellTexts[cellId] = txt;
            _cellBgs[cellId] = box.GetComponent<Image>();

            Button btn = box.AddComponent<Button>();
            btn.onClick.AddListener(() =>
            {
                if (_sim.TryGetSolutionForCell(cellId, out SolutionEntry entry))
                {
                    ShowSolutionCard(entry);
                }
            });
        }

        private TMP_Text CreateCellBox(Transform parent, string label, Vector2 min, Vector2 max, Color bg, out GameObject box)
        {
            box = CreateSlicedPanel("Cell", parent, _btnSprite, bg);
            SetRect(box.GetComponent<RectTransform>(), min, max);
            TMP_Text txt = CreateText("Text", box.transform, label, 11.5f, ChalkWhite, TextAlignmentOptions.Center);
            SetRect(txt.rectTransform, Vector2.zero, Vector2.one);
            txt.raycastTarget = false;
            return txt;
        }

        private void AddModalButton(string label, Color bg, Vector2 min, Vector2 max, Action onClick)
        {
            Button btn = CreateButton("ModalBtn", _modalContentArea, label, bg, _font, 18);
            SetRect(btn.GetComponent<RectTransform>(), min, max);
            btn.onClick.AddListener(() => onClick());
        }

        private static GameObject CreatePanel(string name, Transform parent, Color color)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<RectTransform>();
            go.AddComponent<Image>().color = color;
            return go;
        }

        private static GameObject CreateSlicedPanel(string name, Transform parent, Sprite sprite, Color color)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<RectTransform>();
            var img = go.AddComponent<Image>();
            img.color = color;
            if (sprite != null)
            {
                img.sprite = sprite;
                img.type = Image.Type.Sliced;
            }
            return go;
        }

        private void CreateChalkboardSprites()
        {
            Color boardFill = new Color(0.09f, 0.21f, 0.17f, 0.94f);
            Color woodBorder = new Color(0.49f, 0.31f, 0.18f, 1f);
            Color cardFill = new Color(0.11f, 0.25f, 0.20f, 0.96f);
            Color lightWood = new Color(0.58f, 0.38f, 0.22f, 1f);

            _boardSprite = BuildRoundedSprite(64, 14f, 6f, boardFill, woodBorder, out _boardTex);
            _cardSprite = BuildRoundedSprite(64, 12f, 4f, cardFill, lightWood, out _cardTex);
            _btnSprite = BuildRoundedSprite(32, 7f, 0f, Color.white, Color.white, out _btnTex);
            _stepDoneSprite = BuildCheckBadgeSprite(24, out _stepDoneTex);
            _stepPendingSprite = BuildRingBadgeSprite(24, out _stepPendingTex);
        }

        private static Sprite BuildRoundedSprite(int size, float radius, float border, Color fill, Color borderColor, out Texture2D tex)
        {
            tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };
            float maxCoord = size - 1f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = Mathf.Max(radius - x, 0f, x - (maxCoord - radius));
                    float dy = Mathf.Max(radius - y, 0f, y - (maxCoord - radius));
                    float distCorner = Mathf.Sqrt(dx * dx + dy * dy);
                    float outerAlpha = Mathf.Clamp01(radius + 0.5f - distCorner);

                    if (outerAlpha <= 0f)
                    {
                        tex.SetPixel(x, y, Color.clear);
                        continue;
                    }

                    Color c = fill;
                    if (border > 0f)
                    {
                        float innerRadius = Mathf.Max(1f, radius - border);
                        float ix = Mathf.Max(border + innerRadius - x, 0f, x - (maxCoord - border - innerRadius));
                        float iy = Mathf.Max(border + innerRadius - y, 0f, y - (maxCoord - border - innerRadius));
                        float distInner = Mathf.Sqrt(ix * ix + iy * iy);
                        float innerEdge = Mathf.Clamp01(innerRadius + 0.5f - distInner);
                        c = Color.Lerp(borderColor, fill, innerEdge);
                    }
                    c.a *= outerAlpha;
                    tex.SetPixel(x, y, c);
                }
            }
            tex.Apply();
            int pad = Mathf.CeilToInt(radius + border + 1f);
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0,
                SpriteMeshType.FullRect, new Vector4(pad, pad, pad, pad));
        }

        private static Sprite BuildCheckBadgeSprite(int size, out Texture2D tex)
        {
            tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear };
            float half = (size - 1) * 0.5f;
            float r = half - 1f;
            Vector2 p1 = new Vector2(size * 0.27f, size * 0.48f);
            Vector2 p2 = new Vector2(size * 0.44f, size * 0.30f);
            Vector2 p3 = new Vector2(size * 0.74f, size * 0.68f);

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    Vector2 p = new Vector2(x, y);
                    float dCircle = Vector2.Distance(p, new Vector2(half, half));
                    float a = Mathf.Clamp01(r + 0.5f - dCircle);
                    if (a <= 0f) { tex.SetPixel(x, y, Color.clear); continue; }

                    float dSeg = Mathf.Min(DistToSegment(p, p1, p2), DistToSegment(p, p2, p3));
                    float mark = Mathf.Clamp01(2.0f - dSeg);
                    Color c = Color.Lerp(Color.white, new Color(0.08f, 0.20f, 0.14f, 1f), mark);
                    c.a = a;
                    tex.SetPixel(x, y, c);
                }
            }
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
        }

        private static Sprite BuildRingBadgeSprite(int size, out Texture2D tex)
        {
            tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear };
            float half = (size - 1) * 0.5f;
            float rOuter = half - 1f;
            float rInner = half - 3.6f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float d = Mathf.Sqrt((x - half) * (x - half) + (y - half) * (y - half));
                    float aOuter = Mathf.Clamp01(rOuter + 0.5f - d);
                    float aInner = Mathf.Clamp01(d - rInner + 0.5f);
                    float a = aOuter * aInner;
                    tex.SetPixel(x, y, a <= 0f ? Color.clear : new Color(1f, 1f, 1f, a));
                }
            }
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
        }

        private static float DistToSegment(Vector2 p, Vector2 a, Vector2 b)
        {
            Vector2 ab = b - a;
            float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / Mathf.Max(0.0001f, ab.sqrMagnitude));
            return Vector2.Distance(p, a + t * ab);
        }

        private TMP_Text CreateText(string name, Transform parent, string text, float size, Color color, TextAlignmentOptions align)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<RectTransform>();
            var tmp = go.AddComponent<TextMeshProUGUI>();
            tmp.text = text;
            tmp.fontSize = size;
            tmp.color = color;
            tmp.alignment = align;
            if (_font != null) tmp.font = _font;
            return tmp;
        }

        private Button CreateButton(string name, Transform parent, string label, Color bg, TMP_FontAsset font, float size)
        {
            GameObject go = CreateSlicedPanel(name, parent, _btnSprite, bg);
            Button btn = go.AddComponent<Button>();
            var colors = btn.colors;
            colors.highlightedColor = new Color(1.12f, 1.12f, 1.12f, 1f);
            colors.pressedColor = new Color(0.82f, 0.82f, 0.82f, 1f);
            colors.disabledColor = new Color(0.55f, 0.55f, 0.55f, 0.65f);
            btn.colors = colors;
            var tGo = new GameObject("Label");
            tGo.transform.SetParent(go.transform, false);
            tGo.AddComponent<RectTransform>();
            var tmp = tGo.AddComponent<TextMeshProUGUI>();
            tmp.text = label;
            tmp.fontSize = size;
            tmp.fontStyle = FontStyles.Bold;
            tmp.color = ChalkWhite;
            tmp.alignment = TextAlignmentOptions.Center;
            if (font != null) tmp.font = font;
            SetRect(tmp.rectTransform, Vector2.zero, Vector2.one);
            tmp.raycastTarget = false;
            return btn;
        }

        private static void SetRect(RectTransform rt, Vector2 anchorMin, Vector2 anchorMax)
        {
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }
    }
}
