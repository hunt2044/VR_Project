using System;
using Bai25.Interaction;
using Bai25.Lab;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Bai25.UI
{
    // The paper on the bench and the entry window share a visual identity.
    // All report data and validation remain in Lesson25Simulation.
    internal sealed class LessonReportSheet
    {
        internal static readonly Color Ink = new Color32(22, 62, 66, 255);
        private static readonly Color Paper = new Color32(255, 251, 236, 255);
        private readonly ChalkboardStyle _style;
        private readonly GameObject _overlay;
        private readonly TMP_Text _progress, _stage, _task, _unit;
        private readonly Button _hint, _record, _next;
        private readonly GameObject _entry;
        public readonly TMP_Text Feedback;
        public readonly TMP_InputField Reading;
        public readonly LessonReportTables Tables;
        public Transform Root => _overlay.transform;
        public RectTransform PaperRect { get; }
        public bool IsOpen => _overlay.activeSelf;

        public LessonReportSheet(ChalkboardStyle style, Transform parent, Action close, Action record,
            Action next, Action hint, Action<ReportCellId> review, bool quest)
        {
            _style = style;
            _overlay = Box(parent, "ReportOverlay", new Color(0.02f, 0.06f, 0.09f, 0.70f), 0, 0, 1, 1);
            var paper = Box(_overlay.transform, "ReportSheet", Paper, .10f, .065f, .90f, .935f).transform;
            PaperRect = (RectTransform)paper;
            Box(paper, "Header", Ink, 0, .865f, 1, 1);
            Label(paper, "PHIẾU KẾT QUẢ   /   BÀI 25", 24, Color.white, .035f, .865f, .57f, 1, true);
            _progress = Label(paper, "", 17, ChalkboardStyle.ChalkGold, .61f, .865f, .81f, 1, true);
            MakeButton(paper, quest ? "Đóng" : "Đóng [P]", ChalkboardStyle.AccentBlue, .82f, .895f, .965f, .97f, close);

            Transform grid = Box(paper, "Tables", Paper, .035f, .235f, .558f, .83f).transform;
            Tables = new LessonReportTables(style, grid, review);
            Box(paper, "Divider", new Color32(193, 206, 197, 255), .585f, .24f, .587f, .82f);
            _stage = Label(paper, "", 19, Ink, .615f, .755f, .965f, .835f, true);
            _task = Label(paper, "", 16, Ink, .615f, .545f, .965f, .748f);
            _task.alignment = TextAlignmentOptions.TopLeft;

            _entry = Box(paper, "Reading", Ink, .615f, .405f, .965f, .515f);
            Label(_entry.transform, "Số đọc", 16, Color.white, .045f, 0, .33f, 1, true);
            _unit = Label(_entry.transform, "", 17, Color.white, .88f, 0, 1, 1, true);
            var field = Box(_entry.transform, "ReadingField", Color.white, .335f, .12f, .83f, .88f);
            Reading = field.AddComponent<TMP_InputField>();
            Reading.characterLimit = 8;
            Reading.textViewport = field.GetComponent<RectTransform>();
            Reading.textComponent = Label(field.transform, "", 19, Ink, .07f, 0, .96f, 1);
            Reading.placeholder = Label(field.transform, "Nhập số", 16, Color.gray, .07f, 0, .96f, 1);
            _record = MakeButton(paper, "Ghi số đo", ChalkboardStyle.AccentGreen, .615f, .267f, .825f, .363f, record);
            _hint = MakeButton(paper, "Gợi ý", ChalkboardStyle.AccentBlue, .84f, .267f, .965f, .363f, hint);
            _next = MakeButton(paper, "Tiếp tục chặng 2", ChalkboardStyle.AccentGreen, .615f, .267f, .965f, .363f, next);
            Box(paper, "FeedbackBand", Ink, .035f, .033f, .965f, .20f);
            Feedback = Label(paper, "", 16, Color.white, .055f, .04f, .945f, .195f);
            _overlay.SetActive(false);
        }

        public void AttachToNotebook(Transform bench)
        {
            // Both the saved lab and SceneBuilder provide this book and its box collider.
            Transform book = bench.Find("LabNotebook");
            if (book == null || book.TryGetComponent<InteractableObject>(out _)) return;
            var page = new GameObject("ReportPage", typeof(RectTransform), typeof(Canvas));
            var rect = (RectTransform)page.transform;
            rect.SetParent(book, false);
            rect.sizeDelta = new Vector2(400, 560);
            rect.localPosition = new Vector3(0, .55f, 0);
            rect.localRotation = Quaternion.Euler(90, 0, 0);
            rect.localScale = new Vector3(.91f / 400, .93f / 560, .002f);
            page.GetComponent<Canvas>().renderMode = RenderMode.WorldSpace;
            Box(rect, "Paper", Paper, 0, 0, 1, 1);
            Box(rect, "Header", Ink, 0, .78f, 1, .98f);
            Label(rect, "PHIẾU KẾT QUẢ", 43, Color.white, .04f, .78f, .99f, .98f, true).alignment = TextAlignmentOptions.Center;
            for (int table = 0; table < 2; table++)
            {
                float top = .72f - table * .34f;
                Box(rect, "Rule", Ink, .08f, top - .06f, .92f, top);
                for (int row = 1; row <= 2; row++)
                    Box(rect, "Rule", Color.gray, .08f, top - .10f * row - .06f, .92f, top - .10f * row - .05f);
                for (int col = 0; col <= 3; col++)
                    Box(rect, "Column", Color.gray, .08f + col * .28f, top - .26f, .09f + col * .28f, top - .06f);
            }
            Box(rect, "Tab", ChalkboardStyle.ChalkGold, .78f, -.03f, .93f, .10f);
            book.gameObject.AddComponent<InteractableObject>().Configure(
                LabDeviceKind.ReportSheet, "Phiếu kết quả", false, book.GetComponent<Renderer>());
        }

        public void SetVisible(bool visible)
        {
            if (!visible)
            {
                Reading.DeactivateInputField();
                Reading.SetTextWithoutNotify(string.Empty);
            }
            _overlay.SetActive(visible);
        }

        public void Refresh(Lesson25Simulation sim, string instructions)
        {
            bool pending = sim.IsStage1PendingAdvance && sim.Stage == LessonStage.Stage1Guided;
            bool measuring = !pending && sim.Stage is LessonStage.Stage1Guided or LessonStage.Stage2Independent;
            _progress.text = $"Đã ghi {sim.RecordedValues.Count}/10 ô";
            _stage.text = pending ? "Đã xong chặng 1" : sim.Stage switch
            {
                LessonStage.Stage1Guided => "Chặng 1  /  Đo theo mẫu",
                LessonStage.Stage2Independent => "Chặng 2  /  Tự thực hành",
                _ => "Xem lại kết quả"
            };
            _task.text = pending ? "So sánh hai số đo ở A(1) và A(2), sau đó chuyển sang chặng 2." :
                measuring ? instructions : "Nhấp vào ô đã ghi để xem lời giải.";
            _entry.SetActive(measuring);
            _record.gameObject.SetActive(measuring);
            _hint.gameObject.SetActive(measuring);
            _next.gameObject.SetActive(pending);
            var eval = sim.LatestEvaluation;
            _record.interactable = Reading.interactable = measuring && eval.CanRecord;
            _unit.text = eval.CanRecord ? eval.RecordUnit : "";
            Tables.Highlight(measuring && eval.CanRecord ? eval.TargetCell : ReportCellId.None);
        }

        private GameObject Box(Transform parent, string name, Color color, float x, float y, float right, float top)
        {
            var box = _style.CreatePanel(name, parent, color);
            ChalkboardStyle.SetRect((RectTransform)box.transform, new Vector2(x, y), new Vector2(right, top));
            return box;
        }

        private TMP_Text Label(Transform parent, string text, float size, Color color,
            float x, float y, float right, float top, bool bold = false)
        {
            var label = _style.CreateText("Label", parent, text, size, color, TextAlignmentOptions.Left);
            ChalkboardStyle.SetRect(label.rectTransform, new Vector2(x, y), new Vector2(right, top));
            label.raycastTarget = false;
            if (bold) label.fontStyle = FontStyles.Bold;
            return label;
        }

        private Button MakeButton(Transform parent, string label, Color color,
            float x, float y, float right, float top, Action action)
        {
            var button = _style.CreateButton(label, parent, label, color, 16);
            ChalkboardStyle.SetRect((RectTransform)button.transform, new Vector2(x, y), new Vector2(right, top));
            button.onClick.AddListener(() => action());
            return button;
        }
    }
}
