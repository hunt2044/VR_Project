using System;
using System.Text;
using Bai25.Lab;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Bai25.UI
{
    public sealed class LessonModals
    {
        private readonly ChalkboardStyle _style;
        private readonly Lesson25Simulation _sim;
        private readonly LabBenchController _bench;
        private readonly Action _onResetTables;

        private readonly GameObject _root;
        private readonly TMP_Text _title;
        private readonly TMP_Text _body;
        private readonly Transform _contentArea;

        private LessonParams _draftParams;
        private bool _quizAnsweredCurrent;

        public LessonModals(
            ChalkboardStyle style,
            Transform parent,
            Lesson25Simulation sim,
            LabBenchController bench,
            Action onResetTables)
        {
            _style = style;
            _sim = sim;
            _bench = bench;
            _onResetTables = onResetTables;

            _root = _style.CreatePanel("LessonModal", parent, new Color(0.04f, 0.07f, 0.06f, 0.80f));
            ChalkboardStyle.SetRect(_root.GetComponent<RectTransform>(), Vector2.zero, Vector2.one);

            GameObject card = _style.CreateSlicedPanel("ModalCard", _root.transform, _style.BoardSprite, Color.white);
            ChalkboardStyle.SetRect(card.GetComponent<RectTransform>(), new Vector2(0.16f, 0.11f), new Vector2(0.84f, 0.89f));

            _title = _style.CreateText("ModalTitle", card.transform, string.Empty, 21, ChalkboardStyle.ChalkGold, TextAlignmentOptions.Center);
            _title.fontStyle = FontStyles.Bold;
            ChalkboardStyle.SetRect(_title.rectTransform, new Vector2(0.05f, 0.86f), new Vector2(0.95f, 0.95f));

            _body = _style.CreateText("ModalBody", card.transform, string.Empty, 15.5f, ChalkboardStyle.ChalkWhite, TextAlignmentOptions.TopLeft);
            ChalkboardStyle.SetRect(_body.rectTransform, new Vector2(0.06f, 0.66f), new Vector2(0.94f, 0.84f));

            var area = new GameObject("ModalContentArea");
            area.transform.SetParent(card.transform, false);
            ChalkboardStyle.SetRect(area.AddComponent<RectTransform>(), new Vector2(0.04f, 0.05f), new Vector2(0.96f, 0.64f));
            _contentArea = area.transform;
            _root.SetActive(false);
        }

        public void Hide()
        {
            if (_root != null) _root.SetActive(false);
        }

        public void ShowCurrentStage()
        {
            switch (_sim.Stage)
            {
                case LessonStage.EnterClass: ShowIntro(); break;
                case LessonStage.ConfigureParams: ShowParameters(); break;
                case LessonStage.Quiz: ShowQuiz(); break;
                case LessonStage.Results: ShowResults(); break;
                default: Hide(); break;
            }
        }

        public void ShowTeacherQuick(string promptText)
        {
            Open("NHIỆM VỤ HIỆN TẠI – BÀI 25", promptText);
            AddButton("Đóng & Tiếp tục", ChalkboardStyle.AccentBlue, new Vector2(0.35f, 0.08f), new Vector2(0.65f, 0.22f), Hide);
        }

        public void ShowParameters()
        {
            _draftParams = _sim.Params.Clone();
            Open("CẤU HÌNH THAM SỐ THÍ NGHIỆM (BÀI 25)",
                "Chỉnh các tham số của thí nghiệm (chỉ chỉnh được trước Chặng 1):");

            TMP_Text errText = _style.CreateText("ParamError", _contentArea, string.Empty, 16, ChalkboardStyle.ChalkError, TextAlignmentOptions.Center);
            ChalkboardStyle.SetRect(errText.rectTransform, new Vector2(0.04f, 0.14f), new Vector2(0.96f, 0.22f));

            RefreshParamRows(errText);
        }

        private void ShowIntro()
        {
            Open("KHTN 8 – BÀI 25: ĐO CƯỜNG ĐỘ DÒNG ĐIỆN VÀ HIỆU ĐIỆN THẾ",
                "Cô giáo: \"Chào các em. Hôm nay lớp mình thực hành đo cường độ dòng điện và hiệu điện thế. " +
                "Em sẽ qua ba chặng: làm theo hướng dẫn, tự làm, rồi tìm lỗi.\"\n\n" +
                "Phím tắt: WASD di chuyển | E tương tác | Giữ chuột trái kéo/thả | R xoay cực | Tab bật/tắt chuột | H ẩn/hiện bảng | N nhảy chặng.");
            AddButton("Bắt đầu tiết học", ChalkboardStyle.AccentGreen, new Vector2(0.32f, 0.08f), new Vector2(0.68f, 0.22f), _sim.StartClass);
        }

        private void RefreshParamRows(TMP_Text errText)
        {
            ClearChildren(_contentArea, keepName: "ParamError");

            BuildParamRow(0.84f,
                $"Pin U1/U2/U3: {LessonFormat.Volts(_draftParams.BatteryVolts[0])} / {LessonFormat.Volts(_draftParams.BatteryVolts[1])} / {LessonFormat.Volts(_draftParams.BatteryVolts[2])} V",
                "Pin càng lớn thì hiệu điện thế giữa hai cực càng lớn.",
                "U3 -1,5", () => { _draftParams.BatteryVolts[2] = (decimal)Mathf.Max(4.5f, (float)_draftParams.BatteryVolts[2] - 1.5f); RefreshParamRows(errText); },
                "U3 +1,5", () => { _draftParams.BatteryVolts[2] = (decimal)Mathf.Min(9.0f, (float)_draftParams.BatteryVolts[2] + 1.5f); RefreshParamRows(errText); });

            BuildParamRow(0.68f,
                $"Điện trở bóng đèn R = {LessonFormat.Ohms(_draftParams.LampResistanceOhms)} Ω",
                "Với cùng một pin, R càng lớn thì dòng điện càng nhỏ, đèn càng tối.",
                "R -1 Ω", () => { _draftParams.LampResistanceOhms = Math.Max(6m, _draftParams.LampResistanceOhms - 1m); RefreshParamRows(errText); },
                "R +1 Ω", () => { _draftParams.LampResistanceOhms = Math.Min(24m, _draftParams.LampResistanceOhms + 1m); RefreshParamRows(errText); });

            BuildParamRow(0.52f,
                $"Thang Ampe kế: 0 – {LessonFormat.Volts(_draftParams.AmmeterMaxAmps)} A | Vôn kế: 0 – {LessonFormat.Volts(_draftParams.VoltmeterMaxVolts)} V",
                "Chọn thang lớn hơn dòng/áp cần đo; vượt thang sẽ không ghi được.",
                "Đổi thang A", () => { _draftParams.AmmeterMaxAmps = _draftParams.AmmeterMaxAmps == 0.6m ? 3.0m : 0.6m; RefreshParamRows(errText); },
                "Đổi thang V", () => { _draftParams.VoltmeterMaxVolts = _draftParams.VoltmeterMaxVolts == 7.5m ? 15.0m : 7.5m; RefreshParamRows(errText); });

            BuildParamRow(0.42f,
                $"Bảng 25.2 đo: Pin {_draftParams.VoltageBatteryIndexA + 1} & Pin {_draftParams.VoltageBatteryIndexB + 1} | Lời giải: {(_draftParams.SolutionMode == SolutionDisplayMode.AfterEachCell ? "Sau mỗi ô" : "Cuối bài")}",
                "Chọn 2 mức pin để so sánh U nguồn và U đèn; chọn thời điểm hiện Lời giải.",
                "Đổi 2 pin", () =>
                {
                    if (_draftParams.VoltageBatteryIndexB == 1) _draftParams.VoltageBatteryIndexB = 2;
                    else { _draftParams.VoltageBatteryIndexA = 0; _draftParams.VoltageBatteryIndexB = 1; }
                    RefreshParamRows(errText);
                },
                "Chế độ Lời giải", () =>
                {
                    _draftParams.SolutionMode = _draftParams.SolutionMode == SolutionDisplayMode.AfterEachCell
                        ? SolutionDisplayMode.AtEnd : SolutionDisplayMode.AfterEachCell;
                    RefreshParamRows(errText);
                });

            TMP_Text expected = _style.CreateText("ExpectedI", _contentArea, BuildExpectedCurrentsText(), 15, ChalkboardStyle.ChalkWhite, TextAlignmentOptions.Center);
            ChalkboardStyle.SetRect(expected.rectTransform, new Vector2(0.04f, 0.23f), new Vector2(0.96f, 0.30f));

            bool valid = _draftParams.Validate(out string err);
            errText.text = valid ? string.Empty : err;

            Button resetBtn = _style.CreateButton("ResetParamsBtn", _contentArea, "Khôi phục mặc định", ChalkboardStyle.AccentAmber, 16);
            ChalkboardStyle.SetRect(resetBtn.GetComponent<RectTransform>(), new Vector2(0.12f, 0.01f), new Vector2(0.45f, 0.12f));
            resetBtn.onClick.AddListener(() => { _draftParams.ResetDefaults(); RefreshParamRows(errText); });

            Button startBtn = _style.CreateButton("StartExpBtn", _contentArea, "Bắt đầu thí nghiệm", ChalkboardStyle.AccentGreen, 18);
            ChalkboardStyle.SetRect(startBtn.GetComponent<RectTransform>(), new Vector2(0.55f, 0.01f), new Vector2(0.88f, 0.12f));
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
                $"{title}\n<size=13><color=#C6D4CC>{note}</color></size>", 16, ChalkboardStyle.ChalkWhite, TextAlignmentOptions.Left);
            ChalkboardStyle.SetRect(t.rectTransform, new Vector2(0.04f, yTop - 0.13f), new Vector2(0.62f, yTop));

            Button bA = _style.CreateButton("BtnA", _contentArea, btnALabel, ChalkboardStyle.AccentBlue, 14);
            ChalkboardStyle.SetRect(bA.GetComponent<RectTransform>(), new Vector2(0.64f, yTop - 0.11f), new Vector2(0.79f, yTop - 0.02f));
            bA.onClick.AddListener(() => onBtnA());

            Button bB = _style.CreateButton("BtnB", _contentArea, btnBLabel, ChalkboardStyle.AccentBlue, 14);
            ChalkboardStyle.SetRect(bB.GetComponent<RectTransform>(), new Vector2(0.81f, yTop - 0.11f), new Vector2(0.96f, yTop - 0.02f));
            bB.onClick.AddListener(() => onBtnB());
        }

        private void ShowQuiz()
        {
            QuizQuestion q = _sim.GetCurrentQuizQuestion();
            if (q == null) { Hide(); return; }

            _quizAnsweredCurrent = false;
            Open($"CÂU HỎI CUỐI BÀI ({_sim.CurrentQuizIndex + 1}/3)", q.Prompt);

            TMP_Text feedback = _style.CreateText("QuizFeedback", _contentArea, string.Empty, 16, ChalkboardStyle.ChalkGreen, TextAlignmentOptions.Left);
            ChalkboardStyle.SetRect(feedback.rectTransform, new Vector2(0.06f, 0.04f), new Vector2(0.94f, 0.22f));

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
            string praise = score.TotalScore >= 85
                ? "Xuất sắc! Em đã làm đủ hai bảng và sửa hết lỗi."
                : score.TotalScore >= 60
                    ? "Khá tốt! Em đã nắm được cách đo I và U."
                    : "Em đã hoàn thành tiết thực hành. Hãy chơi lại để cải thiện điểm nhé.";

            Open($"KẾT QUẢ BÀI 25: {score.TotalScore}/100 ĐIỂM  ({score.Stars}/3 sao)",
                $"{praise}\n" +
                $"• Điểm: Bảng {score.TableScore}/40 | Tìm lỗi {score.FaultScore}/24 | Trắc nghiệm {score.QuizScore}/18 | Gợi ý {score.NoHintBonus}/10 | Tốc độ {score.SpeedBonus}/8\n" +
                $"• Thời gian: {totalSec / 60:00}:{totalSec % 60:00} | Số lần dùng gợi ý: {score.HintCount}\n" +
                "Nhận xét 1: Trong mạch nối tiếp, I như nhau tại mọi điểm. Nhận xét 2: U nguồn tăng thì I tăng, đèn sáng hơn; U đèn = U nguồn.");

            TMP_Text detail = _style.CreateText("StepsList", _contentArea,
                "Đối chiếu 2 sơ đồ mạch mẫu bên dưới. Bấm \"Lời giải từng bước\" hoặc từng ô bảng phải để xem chi tiết.",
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
                _onResetTables?.Invoke();
                _sim.Replay(keepParams: false, Time.unscaledTime);
            });
            AddButton("Chơi lại (giữ tham số)", ChalkboardStyle.AccentGreen, new Vector2(0.70f, 0.02f), new Vector2(0.96f, 0.14f), () =>
            {
                _onResetTables?.Invoke();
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
                var imgGo = new GameObject("DiagramImg");
                imgGo.transform.SetParent(card.transform, false);
                ChalkboardStyle.SetRect(imgGo.AddComponent<RectTransform>(), new Vector2(0.04f, 0.16f), new Vector2(0.96f, 0.94f));
                var raw = imgGo.AddComponent<RawImage>();
                raw.texture = tex;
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
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            _title.text = title;
            _body.text = body;
        }

        private void AddButton(string label, Color bg, Vector2 min, Vector2 max, Action onClick)
        {
            Button btn = _style.CreateButton("ModalBtn", _contentArea, label, bg, 15);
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
