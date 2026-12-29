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
        private readonly Dictionary<ReportCellId, BoardSnapshot> _recordedBoards = new();
        private readonly TMP_Text[] _t1Headers = new TMP_Text[3];
        private readonly TMP_Text[] _t2Headers = new TMP_Text[2];

        public LessonReportTables(ChalkboardStyle style, Transform parent, Action<ReportCellId> onCellClicked)
        {
            _style = style;
            _onCellClicked = onCellClicked;

            BuildTable(parent, "Bảng 25.1    Cường độ dòng điện (A)", 1f, _t1Headers,
                new[] { "Vị trí", "A (1)", "A (2)" },
                new[,] {
                    { ReportCellId.I_B0_Pos1, ReportCellId.I_B1_Pos1, ReportCellId.I_B2_Pos1 },
                    { ReportCellId.I_B0_Pos2, ReportCellId.I_B1_Pos2, ReportCellId.I_B2_Pos2 }
                });
            BuildTable(parent, "Bảng 25.2    Hiệu điện thế (V)", 0.47f, _t2Headers,
                new[] { "Điểm đo", "U nguồn", "U đèn" },
                new[,] {
                    { ReportCellId.U_A_Source, ReportCellId.U_B_Source },
                    { ReportCellId.U_A_Lamp, ReportCellId.U_B_Lamp }
                });
        }

        public void Highlight(ReportCellId target)
        {
            foreach (var pair in _cellBgs)
                pair.Value.color = pair.Key == target ? ChalkboardStyle.ChalkGold :
                    _recordedBoards.ContainsKey(pair.Key) ? Completed : Blank;
        }

        private static readonly Color Completed = new Color32(186, 230, 204, 255);
        private static readonly Color Blank = new Color32(228, 233, 230, 255);

        public void RefreshHeaders(Lesson25Simulation lesson, LabBenchController bench)
        {
            LessonParams p = lesson.Params;
            decimal Volts(int i) => bench != null ? bench.GetSourceVoltage(i) : p.BatteryVolts[i];
            for (int i = 0; i < _t1Headers.Length; i++)
                _t1Headers[i].text = $"{LessonFormat.Volts(Volts(i))} V";
            _t2Headers[0].text = _t1Headers[p.VoltageBatteryIndexA].text;
            _t2Headers[1].text = _t1Headers[p.VoltageBatteryIndexB].text;

            // The column follows the adjustable source. Keep earlier readings tied to their original voltage.
            foreach (var pair in _recordedBoards)
            {
                var board = pair.Value;
                string label = FormatReading(pair.Key, lesson.RecordedValues[pair.Key]);
                if (board.BatteryVolts != Volts(board.BatteryIndex))
                    label += $"\n({LessonFormat.Volts(board.BatteryVolts)} V)";
                _cellTexts[pair.Key].text = label;
            }
        }

        private static string FormatReading(ReportCellId cellId, decimal value) =>
            cellId <= ReportCellId.I_B2_Pos2 ? $"{LessonFormat.Amps(value)} A" : $"{LessonFormat.Volts(value)} V";

        public void SetCellValue(ReportCellId cellId, decimal value, BoardSnapshot board)
        {
            _recordedBoards[cellId] = board;
            _cellTexts[cellId].text = FormatReading(cellId, value);
            if (_cellBgs.TryGetValue(cellId, out Image bg))
            {
                bg.color = Completed;
            }
        }

        public void ResetAll()
        {
            _recordedBoards.Clear();
            foreach (var kv in _cellTexts) kv.Value.text = "--";
            foreach (var kv in _cellBgs) kv.Value.color = Blank;
        }

        private void BuildTable(Transform parent, string title, float top, TMP_Text[] headers,
            string[] labels, ReportCellId[,] cells)
        {
            TMP_Text heading = _style.CreateText("TableTitle", parent, title, 18, LessonReportSheet.Ink, TextAlignmentOptions.Left);
            heading.fontStyle = FontStyles.Bold;
            ChalkboardStyle.SetRect(heading.rectTransform, new Vector2(0, top - 0.094f), new Vector2(1, top));
            float width = 1f / (headers.Length + 1);
            for (int row = 0; row < 3; row++)
            {
                float y = top - 0.105f - row * 0.12f;
                for (int col = 0; col <= headers.Length; col++)
                {
                    Vector2 min = new Vector2(width * col, y - 0.109f);
                    Vector2 max = new Vector2(width * (col + 1) - 0.007f, y);
                    if (row > 0 && col > 0)
                    {
                        CreateReportCell(parent, cells[row - 1, col - 1], min, max);
                        continue;
                    }
                    var label = CreateCellBox(parent, col == 0 ? labels[row] : string.Empty, min, max,
                        row == 0 ? LessonReportSheet.Ink : new Color32(67, 102, 103, 255), out _);
                    if (col > 0) headers[col - 1] = label;
                }
            }
        }

        private void CreateReportCell(Transform parent, ReportCellId cellId, Vector2 min, Vector2 max)
        {
            TMP_Text txt = CreateCellBox(parent, "--", min, max, Blank, out GameObject box);
            txt.color = LessonReportSheet.Ink;
            txt.fontStyle = FontStyles.Bold;
            txt.fontSizeMax = txt.fontSize;
            txt.fontSizeMin = 8;
            txt.enableAutoSizing = true;
            _cellTexts[cellId] = txt;
            _cellBgs[cellId] = box.GetComponent<Image>();
            box.AddComponent<Button>().onClick.AddListener(() => _onCellClicked?.Invoke(cellId));
        }

        private TMP_Text CreateCellBox(Transform parent, string label, Vector2 min, Vector2 max, Color bg, out GameObject box)
        {
            box = _style.CreateSlicedPanel("Cell", parent, _style.ButtonSprite, bg);
            ChalkboardStyle.SetRect(box.GetComponent<RectTransform>(), min, max);
            TMP_Text txt = _style.CreateText("Text", box.transform, label, 16f, ChalkboardStyle.ChalkWhite, TextAlignmentOptions.Center);
            ChalkboardStyle.SetRect(txt.rectTransform, Vector2.zero, Vector2.one);
            txt.raycastTarget = false;
            return txt;
        }
    }
}
