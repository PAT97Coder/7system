using BusinessLayer;
using KnowledgeSystem.Helpers;
using OfficeOpenXml;
using System;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Xml;

namespace KnowledgeSystem.Views._03_DepartmentManage._12_WireRodEmployeeEval
{
    public static class Exam312ResultExcel
    {
        private const int RecognizedPassingRetakeScore = 80;
        private const string SummarySheetName = "工作表1";

        public static void Export(string destination, Exam312ExportData data)
        {
            Export(Path.Combine(TPConfigs.ResourcesPath, "312", "312_Diem_ThiLai.xlsx"), destination, data);
        }

        public static void Export(string template, string destination, Exam312ExportData data)
        {
            string templatePath = Path.GetFullPath(template);
            if (templatePath.Equals(Path.GetFullPath(destination), StringComparison.OrdinalIgnoreCase))
                throw new ArgumentException("不可覆寫原始範本。");
            if (!File.Exists(templatePath))
                throw new InvalidOperationException($"找不到成績匯總範本。\n檔案：{templatePath}\n必要工作表：{SummarySheetName}");

            ExcelPackage.LicenseContext = LicenseContext.NonCommercial;
            string temp = Path.Combine(Path.GetDirectoryName(Path.GetFullPath(destination)), Guid.NewGuid().ToString("N") + ".xlsx");
            try
            {
                using (var book = OpenTemplate(templatePath))
                {
                    var sheet = book.Workbook.Worksheets[SummarySheetName];
                    if (sheet == null)
                        throw new InvalidOperationException($"成績匯總範本缺少必要工作表。\n檔案：{templatePath}\n必要工作表：{SummarySheetName}");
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

        private static ExcelPackage OpenTemplate(string templatePath)
        {
            try
            {
                using (var input = File.OpenRead(templatePath))
                    return new ExcelPackage(input);
            }
            catch (Exception ex) when (ex is IOException || ex is InvalidDataException || ex is InvalidOperationException
                || ex is UnauthorizedAccessException || ex is XmlException || ex is ArgumentException)
            {
                throw new InvalidOperationException($"無法讀取成績匯總範本。\n檔案：{templatePath}\n必要工作表：{SummarySheetName}", ex);
            }
        }

        private static void WriteSummary(ExcelWorksheet sheet, Exam312ExportData data)
        {
            const int firstRow = 7;
            const int footerRow = firstRow + 1;
            const int columns = 12;
            int extraRows = Math.Max(0, data.Main.Count - 1);
            if (extraRows > 0)
            {
                sheet.InsertRow(footerRow, extraRows, firstRow);
                for (int row = footerRow; row < footerRow + extraRows; row++)
                    sheet.Row(row).Height = sheet.Row(firstRow).Height;
            }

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
                    bool? passed = initial.Score is int && initial.IsPass == true ? (bool?)true : null;
                    if (retake != null)
                    {
                        sheet.Cells[rowNumber, 7].Value = retake.ChoiceScore;
                        sheet.Cells[rowNumber, 8].Value = retake.EssayScore;
                        sheet.Cells[rowNumber, 9].Value = retake.Score;
                        passed = null;
                        if (retake.Score is int score && retake.IsPass.HasValue)
                        {
                            passed = retake.IsPass;
                            sheet.Cells[rowNumber, 10].Value = passed.Value ? RecognizedPassingRetakeScore : score;
                        }
                    }
                    sheet.Cells[rowNumber, 11].Value = passed.HasValue ? (passed.Value ? "P" : "F") : null;
                    rowNumber++;
                }
                if (rowNumber - groupStart > 1)
                    sheet.Cells[groupStart, 1, rowNumber - 1, 1].Merge = true;
                sheet.Cells[groupStart, 1].Value = exam.First().RootName;
            }

            sheet.PrinterSettings.PrintArea = sheet.Cells[1, 1, footerRow + 2 + extraRows, columns];
            sheet.PrinterSettings.RepeatRows = sheet.Cells["5:6"];
        }
    }
}
