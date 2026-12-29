using System;
using System.Text;
using Bai25.Lab;
using Bai25.VR;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Bai25.UI
{
    public sealed class LessonModals
    {
        private readonly ChalkboardStyle _style;
        private readonly Lesson25Simulation _sim;
        private readonly Action<bool> _setModalActive;
        private readonly bool _quest;

        private readonly GameObject _root;
        private readonly TMP_Text _title;
        private readonly TMP_Text _body;
        private readonly RectTransform _card;
        private readonly RectTransform _contentArea;

        private LessonParams _draftParams;
        private bool _quizAnsweredCurrent;

        public LessonModals(
            ChalkboardStyle style,
            Transform parent,
            Lesson25Simulation sim,
            Action<bool> setModalActive, bool quest)
        {
            _style = style;
            _sim = sim;
            _setModalActive = setModalActive;
            _quest = quest;

            _root = _style.CreatePanel("LessonModal", parent, new Color(0.04f, 0.07f, 0.06f, 0.80f));
            ChalkboardStyle.SetRect(_root.GetComponent<RectTransform>(), Vector2.zero, Vector2.one);

            GameObject card = _style.CreateSlicedPanel("ModalCard", _root.transform, _style.BoardSprite, Color.white);
            _card = card.GetComponent<RectTransform>();

            _title = _style.CreateText("ModalTitle", card.transform, string.Empty, 21, ChalkboardStyle.ChalkGold, TextAlignmentOptions.Center);
            _title.fontStyle = FontStyles.Bold;

            _body = _style.CreateText("ModalBody", card.transform, string.Empty, 15.5f, ChalkboardStyle.ChalkWhite, TextAlignmentOptions.TopLeft);

            var area = new GameObject("ModalContentArea");
            area.transform.SetParent(card.transform, false);
            _contentArea = area.AddComponent<RectTransform>();
            _root.SetActive(false);
        }

        public Transform Root => _root.transform;
        public bool IsOpen => _root.activeSelf;

        public void Hide()
        {
            if (_root == null || !IsOpen) return;
            _root.SetActive(false);
            _setModalActive(false);
        }

        public void ShowCurrentStage()
        {
            switch (_sim.Stage)
            {
                case LessonStage.ConfigureParams: ShowParameters(); break;
                case LessonStage.Quiz: ShowQuiz(); break;
                case LessonStage.Results: ShowResults(); break;
                default: Hide(); break;
            }
        }

        public void ShowTeacherQuick(string promptText)
        {
            Open("HƯỚNG DẪN THỰC HÀNH  ·  BÀI 25", promptText + "\n\n" +
                "<b>Đo dòng điện</b>   Mắc ampe kế ở A(1) hoặc A(2), lắp dây nối vào ô còn lại. Đóng K để đọc số đo. Giữ nguyên điện áp và biến trở khi đổi vị trí.\n\n" +
                "<b>Đo điện áp</b>   Lắp hai dây nối vào hai ô A. Đặt vôn kế ở V • NGUỒN để đo pin hoặc ở V • ĐÈN và đóng K để đo đèn.\n\n" +
                "Mở K trước khi di chuyển dụng cụ. Chọn phiếu kết quả trên bàn để ghi số đo.");
            _body.fontSize = 19;
            ChalkboardStyle.SetRect(_body.rectTransform, new Vector2(.07f, .21f), new Vector2(.93f, .84f));
            AddButton("Đóng & Tiếp tục", ChalkboardStyle.AccentBlue, new Vector2(0.35f, 0.08f), new Vector2(0.65f, 0.22f), Hide);
        }

        public void ShowParameters()
        {
            _draftParams = _sim.Params.Clone();
            string controls = "<b>WASD</b> di chuyển   ·   Nhấp để xem, giữ để cầm   ·   <b>E</b> dùng   ·   <b>R</b> đảo cực   ·   <b>P</b> mở phiếu";
            if (_quest)
            {
                controls = QuestVRRig.HasRunningDisplay()
                    ? "<b>Trigger</b> dùng và viết phấn   ·   <b>Grip</b> cầm   ·   <b>A</b> xem và chỉnh   ·   <b>B</b> đảo cực"
                    : "<b>Trigger</b> (chuột trái) dùng   ·   <b>Grip</b> (G) cầm   ·   <b>A</b> (E) xem và chỉnh   ·   <b>B</b> (R) đảo cực";
            }
            Open("BÀI 25  ·  CẤU HÌNH THAM SỐ THÍ NGHIỆM", controls);
            ChalkboardStyle.SetRect(_card, new Vector2(.065f, .045f), new Vector2(.935f, .955f));
            ChalkboardStyle.SetRect(_title.rectTransform, new Vector2(.04f, .865f), new Vector2(.96f, .97f));
            ChalkboardStyle.SetRect(_body.rectTransform, new Vector2(.05f, .805f), new Vector2(.95f, .88f));
            ChalkboardStyle.SetRect(_contentArea, new Vector2(.055f, .055f), new Vector2(.945f, .79f));
            _title.fontSize = 28;
            _body.fontSize = 20;
            _body.alignment = TextAlignmentOptions.Center;

            TMP_Text errText = _style.CreateText("ParamError", _contentArea, string.Empty, 18, ChalkboardStyle.ChalkWarn, TextAlignmentOptions.Center);
            ChalkboardStyle.SetRect(errText.rectTransform, new Vector2(.01f, .135f), new Vector2(.99f, .255f));

            RefreshParamRows(errText);
        }

        private void RefreshParamRows(TMP_Text errText)
        {
            ClearChildren(_contentArea, keepName: "ParamError");

            BuildParamRow(1f,
                $"Điện áp pin     {LessonFormat.Volts(_draftParams.BatteryVolts[0])} V  /  {LessonFormat.Volts(_draftParams.BatteryVolts[1])} V  /  {LessonFormat.Volts(_draftParams.BatteryVolts[2])} V",
                "Chỉnh điện áp pin thứ ba theo bước 1,5 V.",
                "− 1,5 V", () => { _draftParams.BatteryVolts[2] = Math.Max(4.5m, _draftParams.BatteryVolts[2] - 1.5m); RefreshParamRows(errText); },
                "+ 1,5 V", () => { _draftParams.BatteryVolts[2] = Math.Min(9m, _draftParams.BatteryVolts[2] + 1.5m); RefreshParamRows(errText); });

            BuildParamRow(.84f,
                $"Điện trở bóng đèn R = {LessonFormat.Ohms(_draftParams.LampResistanceOhms)} Ω",
                "Với cùng một pin, tăng R thì dòng điện giảm.",
                "− 1 Ω", () => { _draftParams.LampResistanceOhms = Math.Max(6m, _draftParams.LampResistanceOhms - 1m); RefreshParamRows(errText); },
                "+ 1 Ω", () => { _draftParams.LampResistanceOhms = Math.Min(24m, _draftParams.LampResistanceOhms + 1m); RefreshParamRows(errText); });

            BuildParamRow(.68f,
                $"Ampe kế  0 – {LessonFormat.Volts(_draftParams.AmmeterMaxAmps)} A     Vôn kế  0 – {LessonFormat.Volts(_draftParams.VoltmeterMaxVolts)} V",
                "Chọn thang đo đủ lớn để ghi được số đo.",
                "Đổi thang A", () => { _draftParams.AmmeterMaxAmps = _draftParams.AmmeterMaxAmps == 0.6m ? 3.0m : 0.6m; RefreshParamRows(errText); },
                "Đổi thang V", () => { _draftParams.VoltmeterMaxVolts = _draftParams.VoltmeterMaxVolts == 7.5m ? 15.0m : 7.5m; RefreshParamRows(errText); });

            BuildParamRow(.52f,
                $"Bảng 25.2     Pin {_draftParams.VoltageBatteryIndexA + 1} và pin {_draftParams.VoltageBatteryIndexB + 1}",
                _draftParams.SolutionMode == SolutionDisplayMode.AfterEachCell ? "Hiện lời giải sau mỗi ô." : "Hiện lời giải vào cuối bài.",
                "Đổi cặp pin", () =>
                {
                    if (_draftParams.VoltageBatteryIndexB == 1) _draftParams.VoltageBatteryIndexB = 2;
                    else { _draftParams.VoltageBatteryIndexA = 0; _draftParams.VoltageBatteryIndexB = 1; }
                    RefreshParamRows(errText);
                },
                "Đổi thời điểm", () =>
                {
                    _draftParams.SolutionMode = _draftParams.SolutionMode == SolutionDisplayMode.AfterEachCell
                        ? SolutionDisplayMode.AtEnd : SolutionDisplayMode.AfterEachCell;
                    RefreshParamRows(errText);
                });

            TMP_Text expected = _style.CreateText("ExpectedI", _contentArea, BuildExpectedCurrentsText(), 20, ChalkboardStyle.ChalkWhite, TextAlignmentOptions.Center);
            ChalkboardStyle.SetRect(expected.rectTransform, new Vector2(.01f, .255f), new Vector2(.99f, .35f));

            bool valid = _draftParams.Validate(out string err);
            errText.text = valid ? string.Empty : err;

            Button resetBtn = _style.CreateButton("ResetParamsBtn", _contentArea, "Khôi phục mặc định", ChalkboardStyle.AccentAmber, 21);
            ChalkboardStyle.SetRect(resetBtn.GetComponent<RectTransform>(), new Vector2(.1f, 0), new Vector2(.48f, .12f));
            resetBtn.onClick.AddListener(() => { _draftParams.ResetDefaults(); RefreshParamRows(errText); });

            Button startBtn = _style.CreateButton("StartExpBtn", _contentArea, "Bắt đầu thí nghiệm", ChalkboardStyle.AccentGreen, 22);
            ChalkboardStyle.SetRect(startBtn.GetComponent<RectTransform>(), new Vector2(.52f, 0), new Vector2(.9f, .12f));
            startBtn.interactable = valid;
            startBtn.onClick.AddListener(() =>
            {
                if (_sim.ApplyParameters(_draftParams, out string e))
                {
                    _sim.StartExperiment(Time.unscaledTime, out _);
                }
                else
                {
                    errText.text = e;
                }
            });
        }

        private string BuildExpectedCurrentsText()
        {
            var sb = new StringBuilder("I dự kiến (I = U / R):  ");
            for (int i = 0; i < 3; i++)
            {
                decimal u = _draftParams.BatteryVolts[i];
                decimal rawI = u / _draftParams.LampResistanceOhms;
                decimal roundedI = CircuitMath.RoundCurrent(rawI);
                string colorHex = rawI > _draftParams.AmmeterMaxAmps ? "#FF7A70" : "#6EEB9B";
                if (i > 0) sb.Append("   |   ");
                sb.Append($"U{i + 1}={LessonFormat.Volts(u)}V → <color={colorHex}>{LessonFormat.Amps(roundedI)} A</color>");
            }
            return sb.ToString();
        }

        private void BuildParamRow(
            float yTop,
            string title,
            string note,
            string btnALabel,
            Action onBtnA,
            string btnBLabel,
            Action onBtnB)
        {
            TMP_Text t = _style.CreateText("Title", _contentArea,
                $"<b>{title}</b>\n<size=18><color=#D1E1D8>{note}</color></size>", 22, ChalkboardStyle.ChalkWhite, TextAlignmentOptions.Left);
            ChalkboardStyle.SetRect(t.rectTransform, new Vector2(0, yTop - .16f), new Vector2(.58f, yTop));

            Button bA = _style.CreateButton("BtnA", _contentArea, btnALabel, ChalkboardStyle.AccentBlue, 19);
            ChalkboardStyle.SetRect(bA.GetComponent<RectTransform>(), new Vector2(.60f, yTop - .135f), new Vector2(.79f, yTop - .025f));
            bA.onClick.AddListener(() => onBtnA());

            Button bB = _style.CreateButton("BtnB", _contentArea, btnBLabel, ChalkboardStyle.AccentBlue, 19);
            ChalkboardStyle.SetRect(bB.GetComponent<RectTransform>(), new Vector2(.81f, yTop - .135f), new Vector2(1, yTop - .025f));
            bB.onClick.AddListener(() => onBtnB());
        }

        private void ShowQuiz()
        {
            QuizQuestion q = _sim.GetCurrentQuizQuestion();
            if (q == null) { Hide(); return; }

            _quizAnsweredCurrent = false;
            Open($"CÂU HỎI CUỐI BÀI ({_sim.CurrentQuizIndex + 1}/3)", q.Prompt);

            TMP_Text feedback = _style.CreateText("QuizFeedback", _contentArea, string.Empty, 16, ChalkboardStyle.ChalkGreen, TextAlignmentOptions.Left);
            ChalkboardStyle.SetRect(feedback.rectTransform, new Vector2(0.06f, 0.01f), new Vector2(0.65f, 0.23f));
            feedback.raycastTarget = false;
            feedback.fontSizeMin = 11;
            feedback.fontSizeMax = 16;
            feedback.enableAutoSizing = true;

            for (int i = 0; i < q.Options.Length; i++)
            {
                int idx = i;
                float yMax = 0.92f - i * 0.18f;
                Button optBtn = _style.CreateButton($"Option_{i}", _contentArea, q.Options[i], ChalkboardStyle.AccentBlue, 16);
                ChalkboardStyle.SetRect(optBtn.GetComponent<RectTransform>(), new Vector2(0.06f, yMax - 0.14f), new Vector2(0.94f, yMax));
                optBtn.onClick.AddListener(() =>
                {
                    if (_quizAnsweredCurrent) return;
                    _quizAnsweredCurrent = true;
                    _sim.AnswerCurrentQuiz(idx, Time.unscaledTime, out bool ok, out string exp);
                    feedback.text = (ok ? "[Đúng] Chính xác! " : "[Chưa đúng] ") + exp;
                    feedback.color = ok ? ChalkboardStyle.ChalkGreen : ChalkboardStyle.ChalkError;

                    if (_sim.Stage == LessonStage.Quiz)
                    {
                        AddButton("Câu tiếp theo →", ChalkboardStyle.AccentGreen, new Vector2(0.68f, 0.02f), new Vector2(0.94f, 0.14f), ShowCurrentStage);
                    }
                });
            }
        }

        private void ShowResults()
        {
            var score = _sim.CalculateScore();
            int totalSec = Mathf.RoundToInt(score.ElapsedSeconds);
            string praise = score.TotalScore >= 85 && _sim.RecordedValues.Count == 10 && _sim.FaultFixedCount == 4
                ? "Xuất sắc! Em đã làm đủ hai bảng và sửa hết lỗi."
                : score.TotalScore >= 60
                    ? "Khá tốt! Em đã nắm được cách đo I và U."
                    : "Em đã hoàn thành tiết thực hành. Hãy chơi lại để cải thiện điểm nhé.";

            Open($"KẾT QUẢ BÀI 25: {score.TotalScore}/100 ĐIỂM  ({score.Stars}/3 sao)",
                $"{praise}\n" +
                $"• Điểm: Bảng {score.TableScore}/40 | Tìm lỗi {score.FaultScore}/24 | Trắc nghiệm {score.QuizScore}/18 | Gợi ý {score.NoHintBonus}/10 | Tốc độ {score.SpeedBonus}/8\n" +
                $"• Thời gian: {totalSec / 60:00}:{totalSec % 60:00} | Số lần dùng gợi ý: {score.HintCount}\n" +
                "Trong mạch nối tiếp, I như nhau tại mọi điểm. Khi K đóng, U nguồn = U đèn + U biến trở. Nếu biến trở ở 0 Ω thì U đèn = U nguồn.");

            TMP_Text detail = _style.CreateText("StepsList", _contentArea,
                "Đối chiếu 2 sơ đồ mạch mẫu bên dưới. Bấm \"Lời giải từng bước\" để xem chi tiết hoặc đóng bảng và mở phiếu kết quả.",
                13.5f, ChalkboardStyle.ChalkWhite, TextAlignmentOptions.TopLeft);
            ChalkboardStyle.SetRect(detail.rectTransform, new Vector2(0.04f, 0.80f), new Vector2(0.96f, 0.96f));

            GameObject posterRow = new GameObject("ResultDiagramsRow");
            posterRow.transform.SetParent(_contentArea, false);
            ChalkboardStyle.SetRect(posterRow.AddComponent<RectTransform>(), new Vector2(0.04f, 0.18f), new Vector2(0.96f, 0.78f));
            AddDiagramCard(posterRow.transform, "Posters/Tex_Poster_25_1", "Hình 25.1: Đo cường độ dòng điện I",
                new Vector2(0.00f, 0f), new Vector2(0.485f, 1f));
            AddDiagramCard(posterRow.transform, "Posters/Tex_Poster_25_2", "Hình 25.2: Đo hiệu điện thế U",
                new Vector2(0.515f, 0f), new Vector2(1.00f, 1f));

            AddButton("Lời giải từng bước", ChalkboardStyle.AccentBlue, new Vector2(0.04f, 0.02f), new Vector2(0.28f, 0.14f), () =>
            {
                posterRow.SetActive(false);
                ChalkboardStyle.SetRect(detail.rectTransform, new Vector2(0.04f, 0.18f), new Vector2(0.96f, 0.95f));
                ShowAllSolutions(detail);
            });
            AddButton("Đóng", ChalkboardStyle.AccentBlue, new Vector2(0.30f, 0.02f), new Vector2(0.45f, 0.14f), Hide);
            AddButton("Đổi tham số", ChalkboardStyle.AccentAmber, new Vector2(0.47f, 0.02f), new Vector2(0.68f, 0.14f), () =>
            {
                _sim.Replay(keepParams: false, Time.unscaledTime);
            });
            AddButton("Chơi lại (giữ tham số)", ChalkboardStyle.AccentGreen, new Vector2(0.70f, 0.02f), new Vector2(0.96f, 0.14f), () =>
            {
                _sim.Replay(keepParams: true, Time.unscaledTime);
            });
        }

        private void AddDiagramCard(Transform parent, string resourcePath, string caption, Vector2 min, Vector2 max)
        {
            GameObject card = _style.CreateSlicedPanel("DiagramCard", parent, _style.CardSprite, Color.white);
            ChalkboardStyle.SetRect(card.GetComponent<RectTransform>(), min, max);

            Texture2D tex = Resources.Load<Texture2D>(resourcePath);
            if (tex != null)
            {
                var area = new GameObject("DiagramArea", typeof(RectTransform));
                area.transform.SetParent(card.transform, false);
                ChalkboardStyle.SetRect((RectTransform)area.transform, new Vector2(0.04f, 0.16f), new Vector2(0.96f, 0.94f));
                var image = new GameObject("DiagramImg", typeof(RectTransform));
                image.transform.SetParent(area.transform, false);
                image.AddComponent<RawImage>().texture = tex;
                var fit = image.AddComponent<AspectRatioFitter>();
                fit.aspectRatio = (float)tex.width / tex.height;
                fit.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            }

            TMP_Text cap = _style.CreateText("Caption", card.transform, caption, 12, ChalkboardStyle.ChalkGold, TextAlignmentOptions.Center);
            ChalkboardStyle.SetRect(cap.rectTransform, new Vector2(0.04f, 0.02f), new Vector2(0.96f, 0.14f));
        }

        private void ShowAllSolutions(TMP_Text detail)
        {
            var sb = new StringBuilder();
            foreach (ReportCellId id in Enum.GetValues(typeof(ReportCellId)))
            {
                if (id != ReportCellId.None && _sim.TryGetSolutionForCell(id, out SolutionEntry s))
                {
                    sb.Append("• ").Append(s.Title).Append(": ").AppendLine(s.Calculation);
                }
            }
            detail.text = sb.Length > 0 ? sb.ToString() : "Chưa có ô nào được ghi (bạn đã nhảy nhanh qua chặng).";
        }

        private void Open(string title, string body)
        {
            ClearChildren(_contentArea, keepName: null);
            _root.SetActive(true);
            _setModalActive(true);
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            ChalkboardStyle.SetRect(_card, new Vector2(.16f, .11f), new Vector2(.84f, .89f));
            ChalkboardStyle.SetRect(_contentArea, new Vector2(.04f, .05f), new Vector2(.96f, .64f));
            _body.alignment = TextAlignmentOptions.TopLeft;
            _title.fontSize = 21;
            _body.fontSize = 15.5f;
            ChalkboardStyle.SetRect(_title.rectTransform, new Vector2(.05f, .86f), new Vector2(.95f, .95f));
            ChalkboardStyle.SetRect(_body.rectTransform, new Vector2(.06f, .66f), new Vector2(.94f, .84f));
            _title.text = title;
            _body.text = body;
        }

        private void AddButton(string label, Color bg, Vector2 min, Vector2 max, Action onClick, float fontSize = 15)
        {
            Button btn = _style.CreateButton("ModalBtn", _contentArea, label, bg, fontSize);
            ChalkboardStyle.SetRect(btn.GetComponent<RectTransform>(), min, max);
            btn.onClick.AddListener(() => onClick());
        }

        private static void ClearChildren(Transform root, string keepName)
        {
            for (int i = root.childCount - 1; i >= 0; i--)
            {
                GameObject child = root.GetChild(i).gameObject;
                if (keepName == null || child.name != keepName) UnityEngine.Object.Destroy(child);
            }
        }
    }
}
