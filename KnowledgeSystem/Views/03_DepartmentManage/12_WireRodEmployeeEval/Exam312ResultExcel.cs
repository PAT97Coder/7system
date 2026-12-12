using BusinessLayer;
using OfficeOpenXml;
using System;
using System.Globalization;
using System.IO;
using System.Linq;

namespace KnowledgeSystem.Views._03_DepartmentManage._12_WireRodEmployeeEval
{
    public static class Exam312ResultExcel
    {
        private const int RecognizedPassingRetakeScore = 80;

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
                    var sheet = book.Workbook.Worksheets["工作表1"];
                    if (sheet == null) throw new InvalidOperationException("範本缺少成績匯總表。");
                    WriteSummary(sheet, data);
                    book.SaveAs(new FileInfo(temp));
                }
                if (File.Exists(destination)) File.Replace(temp, destination, null);
                else File.Move(temp, destination);
            }
            finally
            {
                if (File.Exists(temp)) File.Delete(temp);
            }
        }

        private static void WriteSummary(ExcelWorksheet sheet, Exam312ExportData data)
        {
            const int firstRow = 7;
            const int footerRow = 15;
            const int columns = 12;
            sheet.Cells["A7:A9"].Merge = false;
            var sampleRows = sheet.Cells[firstRow, 1, footerRow - 1, columns];
            sampleRows.Formula = null;
            sampleRows.Value = null;

            int extraRows = Math.Max(0, data.Main.Count - (footerRow - firstRow));
            if (extraRows > 0)
                sheet.InsertRow(footerRow, extraRows, footerRow - 1);

            const string dateFormat = "yyyy/MM/dd";
            var endDate = new DateTime(data.ToMonth.Year, data.ToMonth.Month,
                DateTime.DaysInMonth(data.ToMonth.Year, data.ToMonth.Month));
            sheet.Cells["A4"].Value = "Thời gian thi/考試期間: " + data.FromMonth.ToString(dateFormat, CultureInfo.InvariantCulture)
                + "-" + endDate.ToString(dateFormat, CultureInfo.InvariantCulture);
            sheet.Cells["J4"].Value = "Ngày xuất biểu/出表日期：" + data.ExportedAt.ToString(dateFormat, CultureInfo.InvariantCulture);

            var retakes = data.Retakes.Where(row => row.RetakeNumber == 1)
                .ToDictionary(row => new { row.RootExamId, row.UserId });
            int rowNumber = firstRow;
            foreach (var exam in data.Main.GroupBy(row => row.RootExamId))
            {
                int groupStart = rowNumber;
                foreach (var initial in exam)
                {
                    retakes.TryGetValue(new { initial.RootExamId, initial.UserId }, out var retake);
                    sheet.Cells[rowNumber, 2].Value = initial.UserId;
                    sheet.Cells[rowNumber, 3].Value = initial.UserName;
                    sheet.Cells[rowNumber, 4].Value = initial.ChoiceScore;
                    sheet.Cells[rowNumber, 5].Value = initial.EssayScore;
                    sheet.Cells[rowNumber, 6].Value = initial.Score;
                    bool? passed = initial.IsPass;
                    if (retake != null)
                    {
                        sheet.Cells[rowNumber, 7].Value = retake.ChoiceScore;
                        sheet.Cells[rowNumber, 8].Value = retake.EssayScore;
                        sheet.Cells[rowNumber, 9].Value = retake.Score;
                        if (retake.Score is int score && retake.IsPass.HasValue)
                            sheet.Cells[rowNumber, 10].Value = retake.IsPass.Value ? RecognizedPassingRetakeScore : score;
                        passed = retake.IsPass;
                    }
                    sheet.Cells[rowNumber, 11].Value = passed.HasValue ? (passed.Value ? "P" : "F") : null;
                    rowNumber++;
                }
                if (rowNumber - groupStart > 1)
                    sheet.Cells[groupStart, 1, rowNumber - 1, 1].Merge = true;
                sheet.Cells[groupStart, 1].Value = exam.First().RootName;
            }

            for (int row = footerRow; row < footerRow + extraRows; row++)
                sheet.Row(row).Height = sheet.Row(footerRow - 1).Height;
            sheet.PrinterSettings.PrintArea = sheet.Cells[1, 1, 17 + extraRows, columns];
            sheet.PrinterSettings.RepeatRows = sheet.Cells["5:6"];
        }
    }
}
