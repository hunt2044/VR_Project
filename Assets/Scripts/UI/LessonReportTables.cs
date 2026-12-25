using System;
using System.Collections.Generic;
using Bai25.Lab;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Bai25.UI
{
    public sealed class LessonReportTables
    {
        private readonly ChalkboardStyle _style;
        private readonly Action<ReportCellId> _onCellClicked;
        private readonly Dictionary<ReportCellId, TMP_Text> _cellTexts = new Dictionary<ReportCellId, TMP_Text>();
        private readonly Dictionary<ReportCellId, Image> _cellBgs = new Dictionary<ReportCellId, Image>();
        private readonly TMP_Text[] _t1Headers = new TMP_Text[3];
        private readonly TMP_Text[] _t2Headers = new TMP_Text[2];

        public LessonReportTables(ChalkboardStyle style, Transform parent, Action<ReportCellId> onCellClicked)
        {
            _style = style;
            _onCellClicked = onCellClicked;

            TMP_Text t1Title = _style.CreateText("T1Title", parent, "Bảng 25.1: Cường độ dòng điện I (A)", 12.5f, ChalkboardStyle.ChalkGold, TextAlignmentOptions.Left);
            t1Title.fontStyle = FontStyles.Bold;
            ChalkboardStyle.SetRect(t1Title.rectTransform, new Vector2(0.05f, 0.440f), new Vector2(0.95f, 0.482f));
            BuildTable251(parent);

            TMP_Text t2Title = _style.CreateText("T2Title", parent, "Bảng 25.2: Hiệu điện thế U (V)", 12.5f, ChalkboardStyle.ChalkGold, TextAlignmentOptions.Left);
            t2Title.fontStyle = FontStyles.Bold;
            ChalkboardStyle.SetRect(t2Title.rectTransform, new Vector2(0.05f, 0.235f), new Vector2(0.95f, 0.275f));
            BuildTable252(parent);
        }

        public void RefreshHeaders(LessonParams p)
        {
            for (int i = 0; i < 3; i++)
            {
                if (_t1Headers[i] != null) _t1Headers[i].text = $"{LessonFormat.Volts(p.BatteryVolts[i])} V";
            }
            if (_t2Headers[0] != null) _t2Headers[0].text = $"{LessonFormat.Volts(p.BatteryVolts[p.VoltageBatteryIndexA])} V";
            if (_t2Headers[1] != null) _t2Headers[1].text = $"{LessonFormat.Volts(p.BatteryVolts[p.VoltageBatteryIndexB])} V";
        }

        public void SetCellValue(ReportCellId cellId, decimal value)
        {
            if (_cellTexts.TryGetValue(cellId, out TMP_Text txt))
            {
                bool isCurrent = cellId <= ReportCellId.I_B2_Pos2;
                txt.text = isCurrent ? $"{LessonFormat.Amps(value)} A" : $"{LessonFormat.Volts(value)} V";
            }
            if (_cellBgs.TryGetValue(cellId, out Image bg))
            {
                bg.color = ChalkboardStyle.CellDone;
            }
        }

        public void ResetAll()
        {
            foreach (var kv in _cellTexts) kv.Value.text = "--";
            foreach (var kv in _cellBgs) kv.Value.color = ChalkboardStyle.CellMissing;
        }

        private void BuildTable251(Transform parent)
        {
            string[] cols = { "Vị trí", "1,5 V", "3,0 V", "6,0 V" };
            for (int c = 0; c < 4; c++)
            {
                float xMin = 0.05f + c * 0.228f;
                TMP_Text h = CreateCellBox(parent, cols[c], new Vector2(xMin, 0.39f), new Vector2(xMin + 0.218f, 0.435f), ChalkboardStyle.AccentBlue, out _);
                if (c > 0) _t1Headers[c - 1] = h;
            }

            CreateCellBox(parent, "Vị trí (1)", new Vector2(0.05f, 0.335f), new Vector2(0.268f, 0.382f), ChalkboardStyle.RowLabelBg, out _);
            CreateReportCell(parent, ReportCellId.I_B0_Pos1, new Vector2(0.278f, 0.335f), new Vector2(0.496f, 0.382f));
            CreateReportCell(parent, ReportCellId.I_B1_Pos1, new Vector2(0.506f, 0.335f), new Vector2(0.724f, 0.382f));
            CreateReportCell(parent, ReportCellId.I_B2_Pos1, new Vector2(0.734f, 0.335f), new Vector2(0.952f, 0.382f));

            CreateCellBox(parent, "Vị trí (2)", new Vector2(0.05f, 0.280f), new Vector2(0.268f, 0.327f), ChalkboardStyle.RowLabelBg, out _);
            CreateReportCell(parent, ReportCellId.I_B0_Pos2, new Vector2(0.278f, 0.280f), new Vector2(0.496f, 0.327f));
            CreateReportCell(parent, ReportCellId.I_B1_Pos2, new Vector2(0.506f, 0.280f), new Vector2(0.724f, 0.327f));
            CreateReportCell(parent, ReportCellId.I_B2_Pos2, new Vector2(0.734f, 0.280f), new Vector2(0.952f, 0.327f));
        }

        private void BuildTable252(Transform parent)
        {
            string[] cols = { "Điểm đo", "1,5 V", "3,0 V" };
            for (int c = 0; c < 3; c++)
            {
                float xMin = 0.05f + c * 0.302f;
                TMP_Text h = CreateCellBox(parent, cols[c], new Vector2(xMin, 0.182f), new Vector2(xMin + 0.292f, 0.228f), ChalkboardStyle.AccentBlue, out _);
                if (c > 0) _t2Headers[c - 1] = h;
            }

            CreateCellBox(parent, "U nguồn", new Vector2(0.05f, 0.118f), new Vector2(0.342f, 0.172f), ChalkboardStyle.RowLabelBg, out _);
            CreateReportCell(parent, ReportCellId.U_A_Source, new Vector2(0.352f, 0.118f), new Vector2(0.644f, 0.172f));
            CreateReportCell(parent, ReportCellId.U_B_Source, new Vector2(0.654f, 0.118f), new Vector2(0.946f, 0.172f));

            CreateCellBox(parent, "U đèn", new Vector2(0.05f, 0.054f), new Vector2(0.342f, 0.108f), ChalkboardStyle.RowLabelBg, out _);
            CreateReportCell(parent, ReportCellId.U_A_Lamp, new Vector2(0.352f, 0.054f), new Vector2(0.644f, 0.108f));
            CreateReportCell(parent, ReportCellId.U_B_Lamp, new Vector2(0.654f, 0.054f), new Vector2(0.946f, 0.108f));
        }

        private void CreateReportCell(Transform parent, ReportCellId cellId, Vector2 min, Vector2 max)
        {
            TMP_Text txt = CreateCellBox(parent, "--", min, max, ChalkboardStyle.CellMissing, out GameObject box);
            _cellTexts[cellId] = txt;
            _cellBgs[cellId] = box.GetComponent<Image>();
            box.AddComponent<Button>().onClick.AddListener(() => _onCellClicked?.Invoke(cellId));
        }

        private TMP_Text CreateCellBox(Transform parent, string label, Vector2 min, Vector2 max, Color bg, out GameObject box)
        {
            box = _style.CreateSlicedPanel("Cell", parent, _style.ButtonSprite, bg);
            ChalkboardStyle.SetRect(box.GetComponent<RectTransform>(), min, max);
            TMP_Text txt = _style.CreateText("Text", box.transform, label, 11.5f, ChalkboardStyle.ChalkWhite, TextAlignmentOptions.Center);
            ChalkboardStyle.SetRect(txt.rectTransform, Vector2.zero, Vector2.one);
            txt.raycastTarget = false;
            return txt;
        }
    }
}
