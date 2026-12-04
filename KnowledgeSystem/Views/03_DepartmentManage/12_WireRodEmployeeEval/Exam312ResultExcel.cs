using BusinessLayer;
using OfficeOpenXml;
using OfficeOpenXml.Style;
using System;
using System.IO;
using System.Drawing;

namespace KnowledgeSystem.Views._03_DepartmentManage._12_WireRodEmployeeEval
{
    public static class Exam312ResultExcel
    {
        public static void Export(string template, string destination, Exam312ExportData data)
        {
            if (Path.GetFullPath(template).Equals(Path.GetFullPath(destination), StringComparison.OrdinalIgnoreCase))
                throw new ArgumentException("不可覆寫原始範本。");
            ExcelPackage.LicenseContext = LicenseContext.NonCommercial;
            string temp = Path.Combine(Path.GetDirectoryName(Path.GetFullPath(destination)), Guid.NewGuid().ToString("N") + ".xlsx");
            try
            {
                using (var book = new ExcelPackage(new FileInfo(template)))
                {
                    var main = book.Workbook.Worksheets["理論考試成績表"];
                    var retakes = book.Workbook.Worksheets["補考成績表"];
                    if (main == null || retakes == null) throw new InvalidOperationException("範本缺少成績工作表。");
                    Prepare(main, data, Math.Max(15, 5 + data.Main.Count), 5);
                    Prepare(retakes, data, Math.Max(6, 5 + data.Retakes.Count), 6);
                    for (int i = 0; i < data.Main.Count; i++)
                    {
                        int r = i + 6; var item = data.Main[i];
                        main.Cells[r, 4, r, 5].Merge = true;
                        main.Cells[r, 1].Value = item.UserId; main.Cells[r, 2].Value = item.UserName;
                        main.Cells[r, 3].Value = item.Score; main.Cells[r, 4].Value = item.RootName;
                    }
                    for (int i = 0; i < data.Retakes.Count; i++)
                    {
                        int r = i + 6; var item = data.Retakes[i];
                        retakes.Cells[r, 1].Value = item.UserId; retakes.Cells[r, 2].Value = item.UserName;
                        retakes.Cells[r, 3].Value = item.RootName; retakes.Cells[r, 4].Value = item.FirstScore;
                        retakes.Cells[r, 5].Value = item.ExamName; retakes.Cells[r, 6].Value = item.Score;
                    }
                    FitTextColumn(main, 2);
                    FitTextColumn(retakes, 2);
                    FitTextColumn(retakes, 3);
                    FitTextColumn(retakes, 5);
                    FitMainExamColumn(main);
                    FitDataRows(main, 5);
                    FitDataRows(retakes, 6);
                    book.SaveAs(new FileInfo(temp));
                }
                if (File.Exists(destination)) File.Replace(temp, destination, null); else File.Move(temp, destination);
            }
            finally { if (File.Exists(temp)) File.Delete(temp); }
        }
        private static void Prepare(ExcelWorksheet sheet, Exam312ExportData data, int last, int columns)
        {
            // Keep the original logo, bilingual headers, widths and merged template cells.
            sheet.Cells[6, 1, Math.Max(last, sheet.Dimension.End.Row), columns].Value = null;
            var area = sheet.Cells[6, 1, last, columns];
            area.Style.Font.Name = "Times New Roman"; area.Style.Font.Size = 14;
            area.Style.WrapText = true; area.Style.VerticalAlignment = ExcelVerticalAlignment.Center;
            area.Style.HorizontalAlignment = ExcelHorizontalAlignment.Center;
            area.Style.Border.Top.Style = area.Style.Border.Bottom.Style = area.Style.Border.Left.Style = area.Style.Border.Right.Style = ExcelBorderStyle.Thin;
            for (int r = 6; r <= last; r++) sheet.Row(r).Height = 48;
            sheet.PrinterSettings.PrintArea = sheet.Cells[1, 1, last, columns];
            sheet.PrinterSettings.RepeatRows = sheet.Cells["5:5"];
            sheet.PrinterSettings.FitToPage = true; sheet.PrinterSettings.FitToWidth = 1; sheet.PrinterSettings.FitToHeight = 0;
            sheet.Row(4).Height = 32;
            // Keep period and export date in separate left/right blocks, as in the supplied layout.
            foreach (string merge in new System.Collections.Generic.List<string>(sheet.MergedCells))
                if (sheet.Cells[merge].Start.Row == 4) sheet.Cells[merge].Merge = false;
            sheet.Cells[4, 1, 4, columns].Value = null;
            sheet.Cells["A4:C4"].Merge = true;
            sheet.Cells[4, 4, 4, columns].Merge = true;
            sheet.Cells["A4"].Value = "Kỳ thi/首次考試: " + data.FromMonth.ToString("MM/yyyy") + " → " + data.ToMonth.ToString("MM/yyyy");
            sheet.Cells["D4"].Value = "Ngày xuất biểu/制定日期: " + data.ExportedAt.ToString("yyyy/MM/dd");
            var header = sheet.Cells[4, 1, 4, columns];
            header.Style.Font.Name = "Times New Roman";
            header.Style.Font.Size = 14;
            header.Style.WrapText = true;
            header.Style.VerticalAlignment = ExcelVerticalAlignment.Center;
            header.Style.HorizontalAlignment = ExcelHorizontalAlignment.Left;
        }

        private static void FitTextColumn(ExcelWorksheet sheet, int column)
        {
            var names = sheet.Cells[6, column, Math.Max(6, sheet.Dimension.End.Row), column];
            // AutoFit ignores wrapped cells, so measure the names before restoring wrap.
            names.Style.WrapText = false;
            names.AutoFitColumns(sheet.Column(column).Width);
            sheet.Column(column).Width = Math.Min(255, sheet.Column(column).Width + 3);
            names.Style.WrapText = true;
        }

        private static void FitMainExamColumn(ExcelWorksheet sheet)
        {
            // The main form uses a merged D:E column, which Excel AutoFit skips.
            double pixels = (sheet.Column(4).Width + sheet.Column(5).Width) * 7 + 10;
            using (var bitmap = new Bitmap(1, 1))
            using (var graphics = Graphics.FromImage(bitmap))
            {
                for (int row = 6; row <= sheet.Dimension.End.Row; row++)
                {
                    var cell = sheet.Cells[row, 4];
                    if (string.IsNullOrEmpty(cell.Text)) continue;
                    using (var font = new Font(cell.Style.Font.Name, cell.Style.Font.Size))
                        pixels = Math.Max(pixels, graphics.MeasureString(cell.Text, font).Width + 24);
                }
            }
            sheet.Column(4).Width = sheet.Column(5).Width = Math.Min(255, (pixels - 10) / 14);
        }

        private static void FitDataRows(ExcelWorksheet sheet, int columns)
        {
            // Excel does not auto-fit merged cells reliably. Measure the wrapped text
            // using the existing column widths, including D:E on the first form.
            using (var bitmap = new Bitmap(1, 1))
            using (var graphics = Graphics.FromImage(bitmap))
            {
                graphics.PageUnit = GraphicsUnit.Pixel;
                for (int row = 6; row <= sheet.Dimension.End.Row; row++)
                {
                    double height = 48;
                    for (int col = 1; col <= columns; col++)
                    {
                        var cell = sheet.Cells[row, col];
                        string text = cell.Text;
                        if (string.IsNullOrEmpty(text)) continue;
                        int end = col;
                        string merged = sheet.MergedCells[row, col];
                        if (merged != null)
                        {
                            var range = sheet.Cells[merged];
                            if (range.Start.Column != col) continue;
                            end = range.End.Column;
                        }
                        double pixels = 0;
                        for (int c = col; c <= end; c++) pixels += sheet.Column(c).Width * 7 + 5;
                        using (var font = new Font(cell.Style.Font.Name, cell.Style.Font.Size))
                        {
                            var size = graphics.MeasureString(text, font, (int)Math.Max(20, pixels - 14));
                            height = Math.Max(height, Math.Ceiling((size.Height + 12) * 72 / graphics.DpiY));
                        }
                    }
                    sheet.Row(row).Height = Math.Min(409, height);
                }
            }
        }
    }
}
