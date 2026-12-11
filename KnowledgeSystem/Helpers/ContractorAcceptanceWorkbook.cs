using BusinessLayer;
using DataAccessLayer;
using OfficeOpenXml;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;

namespace KnowledgeSystem.Helpers
{
    public static class ContractorAcceptanceWorkbook
    {
        public static List<ContractorAcceptance> Read(string path)
        {
            if (!string.Equals(Path.GetExtension(path), ".xlsx", StringComparison.OrdinalIgnoreCase))
                throw new InvalidDataException("僅支援 .xlsx 檔案。");
            if (!File.Exists(path)) throw new FileNotFoundException("找不到來源檔案：" + Path.GetFileName(path));
            var result = new List<ContractorAcceptance>();
            byte[] bytes;
            using (var file = File.Open(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
            using (var reader = new BinaryReader(file))
            {
                long length = file.Length;
                if (length == 0 || length > ContractorAcceptanceService.MaximumFileBytes)
                    throw new InvalidDataException("來源檔案無效或超過 10 MB。");
                bytes = reader.ReadBytes((int)length);
                if (bytes.Length != length || file.Length != length)
                    throw new InvalidDataException("讀取時來源檔案已變更，請重新匯入。");
            }
            using (var stream = new MemoryStream(bytes))
            using (var package = new ExcelPackage(stream))
            {
                foreach (var sheet in package.Workbook.Worksheets)
                {
                    bool isR1 = Text(sheet, 5, 1).Contains("外包工作驗收") && Text(sheet, 6, 3).Contains("本單編號");
                    bool isAttachment3 = Text(sheet, 2, 1).Contains("外包工作驗收") && Text(sheet, 4, 10).Contains("本單編號")
                        && Text(sheet, 6, 1).Contains("工作項目");
                    if (!isR1 && !isAttachment3) continue;
                    var acceptance = ReadSheet(sheet, Path.GetFullPath(path), isAttachment3);
                    acceptance.SourceContent = bytes;
                    result.Add(acceptance);
                }
            }
            if (result.Count == 0) throw new InvalidDataException("找不到外包工作驗收單 R1 或附件 3，請確認檔案格式。");
            return result;
        }

        private static ContractorAcceptance ReadSheet(ExcelWorksheet sheet, string path, bool isAttachment3)
        {
            var errors = new List<string>();
            var period = Regex.Match(Text(sheet, isAttachment3 ? 2 : 5, 1), @"(?<year>\d{4})年\s*(?<month>\d{1,2})月");
            int year;
            int month;
            if (!period.Success || !int.TryParse(period.Groups["year"].Value, out year) || year == 0
                || !int.TryParse(period.Groups["month"].Value, out month) || month < 1 || month > 12)
                throw new InvalidDataException(sheet.Name + "：驗收年月格式錯誤。");
            int headerRow = isAttachment3 ? 5 : 7;
            var documentNumber = ContractorAcceptanceService.NormalizeNumber(Text(sheet, headerRow, isAttachment3 ? 10 : 3));
            string costCenter;
            DateTime reportDate;
            if (isAttachment3)
            {
                var department = Regex.Match(documentNumber, @"\A[0-9]{4}");
                if (!department.Success)
                    throw new InvalidDataException(sheet.Name + "!J5：本單編號的前四碼須為數字，以取得成本單位。");
                costCenter = "LG" + department.Value;
                reportDate = new DateTime(year, month, DateTime.DaysInMonth(year, month));
            }
            else
            {
                costCenter = Text(sheet, headerRow, 4);
                reportDate = Date(sheet.Cells[headerRow, 1].Value, sheet.Name + "!A7");
            }
            var data = new ContractorAcceptance
            {
                SourcePath = path, SourceFileName = Path.GetFileName(path), SheetName = sheet.Name,
                Period = period.Groups["year"].Value + "-" + month.ToString("00", CultureInfo.InvariantCulture),
                ReportDate = reportDate, DocumentNumber = documentNumber, CostCenter = costCenter,
                ContractNumber = Text(sheet, headerRow, isAttachment3 ? 2 : 5),
                Contractor = Text(sheet, headerRow, isAttachment3 ? 3 : 6)
            };
            if (string.IsNullOrWhiteSpace(data.DocumentNumber) || string.IsNullOrWhiteSpace(data.CostCenter)
                || string.IsNullOrWhiteSpace(data.ContractNumber) || string.IsNullOrWhiteSpace(data.Contractor))
                errors.Add("本單編號、成本單位、合約編號及外包商名稱不可空白");
            int firstWorkRow = isAttachment3 ? 7 : 9;
            int descriptionColumn = isAttachment3 ? 1 : 2;
            int amountColumn = descriptionColumn + 7;
            int adjustmentRow = 0;
            for (int row = firstWorkRow; row <= Math.Min(sheet.Dimension.End.Row, 10000); row++)
            {
                if (Text(sheet, row, 1).Contains("調整金額")) { adjustmentRow = row; break; }
                // 忽略只有序號、金額公式和預設幣別的空白列。
                if (Enumerable.Range(descriptionColumn, 7).All(column => string.IsNullOrWhiteSpace(Text(sheet, row, column)))) continue;
                var line = new ContractorAcceptanceLine
                {
                    ExcelRow = row, Description = Text(sheet, row, descriptionColumn), WorkCode = Text(sheet, row, descriptionColumn + 1),
                    Location = MergedText(sheet, row, descriptionColumn + 2), WorkPeriod = MergedText(sheet, row, descriptionColumn + 3),
                    Unit = Text(sheet, row, descriptionColumn + 4), Quantity = Number(sheet, row, descriptionColumn + 5),
                    UnitPrice = Number(sheet, row, descriptionColumn + 6), Currency = Text(sheet, row, amountColumn + 1)
                };
                if (string.IsNullOrWhiteSpace(line.Description) || string.IsNullOrWhiteSpace(line.Unit)
                    || string.IsNullOrWhiteSpace(line.Currency) || line.Quantity <= 0 || line.UnitPrice < 0)
                    errors.Add("第 " + row + " 列：請檢查工作項目、單位、幣別、數量及單價");
                CheckLiteral(sheet, row, amountColumn, line.Amount, errors);
                data.Lines.Add(line);
            }
            if (adjustmentRow == 0 || !Text(sheet, adjustmentRow + 1, 1).Contains("不含稅額")
                || !Text(sheet, adjustmentRow + 3, 1).Contains("含稅額"))
                throw new InvalidDataException(sheet.Name + "：金額彙總區格式錯誤。");
            if (data.Lines.Count == 0) errors.Add("沒有工作明細");
            if (data.Lines.Select(line => line.Currency).Distinct(StringComparer.OrdinalIgnoreCase).Count() > 1)
                errors.Add("同一張驗收單不可混用幣別");
            data.Adjustment = Number(sheet, adjustmentRow, amountColumn);
            data.BeforeTax = data.Lines.Sum(line => line.Amount) - data.Adjustment;
            var taxCell = sheet.Cells[adjustmentRow + 2, amountColumn];
            if (!string.IsNullOrWhiteSpace(taxCell.Formula))
            {
                const string pattern = @"^\s*(?<amount>\$?[A-Z]{1,3}\$?\d+)\s*\*\s*(?<rate>\d+(?:\.\d+)?)\s*(?<percent>%)?\s*$";
                var taxFormula = Regex.Match(taxCell.Formula, pattern, RegexOptions.IgnoreCase);
                if (!taxFormula.Success || !string.Equals(taxFormula.Groups["amount"].Value.Replace("$", ""),
                    sheet.Cells[adjustmentRow + 1, amountColumn].Address, StringComparison.OrdinalIgnoreCase))
                    throw new InvalidDataException(sheet.Name + "：不支援的稅額公式。");
                decimal rate = decimal.Parse(taxFormula.Groups["rate"].Value, CultureInfo.InvariantCulture);
                if (taxFormula.Groups["percent"].Success) rate /= 100m;
                if (rate > 1) throw new InvalidDataException(sheet.Name + "：稅率超出範圍。");
                data.Tax = data.BeforeTax * rate;
            }
            else data.Tax = Number(sheet, adjustmentRow + 2, amountColumn);
            data.Total = data.BeforeTax + data.Tax;
            if (data.BeforeTax < 0 || data.Tax < 0) errors.Add("未稅金額或稅額不可為負數");
            CheckLiteral(sheet, adjustmentRow + 1, amountColumn, data.BeforeTax, errors);
            CheckLiteral(sheet, adjustmentRow + 3, amountColumn, data.Total, errors);
            data.Validation = errors.Count == 0 ? "檢查通過" : string.Join("；", errors);
            return data;
        }

        private static string Text(ExcelWorksheet sheet, int row, int column)
        {
            return Convert.ToString(sheet.Cells[row, column].Value, CultureInfo.InvariantCulture).Trim();
        }

        private static string MergedText(ExcelWorksheet sheet, int row, int column)
        {
            string address = sheet.MergedCells[row, column];
            if (string.IsNullOrEmpty(address)) return Text(sheet, row, column);
            var anchor = sheet.Cells[address].Start;
            return Text(sheet, anchor.Row, anchor.Column);
        }

        private static DateTime Date(object value, string address)
        {
            if (value is DateTime) return ((DateTime)value).Date;
            if (value is double)
            {
                try { return DateTime.FromOADate((double)value).Date; }
                catch (ArgumentException) { }
            }
            DateTime date;
            if (DateTime.TryParseExact(Convert.ToString(value, CultureInfo.InvariantCulture),
                new[] { "yyyy/MM/dd", "yyyy-MM-dd", "yyyyMMdd" }, CultureInfo.InvariantCulture, DateTimeStyles.None, out date)) return date;
            throw new InvalidDataException(address + "：填報日期無效。");
        }

        private static decimal Number(ExcelWorksheet sheet, int row, int column)
        {
            var cell = sheet.Cells[row, column];
            if (!string.IsNullOrEmpty(cell.Formula)) throw new InvalidDataException(cell.Address + "：輸入欄位不可使用公式。");
            decimal number;
            var value = Convert.ToString(cell.Value, CultureInfo.InvariantCulture).Trim();
            if (cell.Value is string && !Regex.IsMatch(value, @"^[+-]?(?:\d+|\d{1,3}(?:,\d{3})+)(?:\.\d+)?$"))
                throw new InvalidDataException(sheet.Name + "!" + cell.Address + "：數值格式錯誤。");
            if (decimal.TryParse(value, NumberStyles.Number | NumberStyles.AllowExponent, CultureInfo.InvariantCulture, out number))
                return number;
            throw new InvalidDataException(sheet.Name + "!" + cell.Address + "：數值無效或空白。");
        }

        private static void CheckLiteral(ExcelWorksheet sheet, int row, int column, decimal expected, List<string> errors)
        {
            var cell = sheet.Cells[row, column];
            if (string.IsNullOrEmpty(cell.Formula) && Number(sheet, row, column) != expected)
                errors.Add(cell.Address + "：金額與重新計算結果不符");
        }

        public static void Export(string path, IList<ContractorAcceptance> records)
        {
            if (records == null || records.Count == 0) throw new InvalidOperationException("沒有可匯出的資料。");
            if (records.Any(record => string.Equals(Path.GetFullPath(path), record.SourcePath, StringComparison.OrdinalIgnoreCase)))
                throw new InvalidOperationException("不可覆寫來源檔案，請選擇其他檔名。");
            using (var package = new ExcelPackage())
            {
                var header = package.Workbook.Worksheets.Add("驗收資料");
                var detail = package.Workbook.Worksheets.Add("工作明細");
                string[] headings = { "驗收年月", "填報日期", "本單編號", "成本單位", "合約編號", "外包商名稱", "調整金額", "未稅金額", "稅額", "含稅金額", "檢查結果", "來源檔案", "工作表" };
                string[] lines = { "本單編號", "來源列", "工作項目", "工作代號", "位置", "作業時間", "單位", "數量", "單價", "金額", "幣別" };
                for (int i = 0; i < headings.Length; i++) header.Cells[1, i + 1].Value = headings[i];
                for (int i = 0; i < lines.Length; i++) detail.Cells[1, i + 1].Value = lines[i];
                int r = 2, d = 2;
                foreach (var item in records)
                {
                    object[] values = { item.Period, item.ReportDate, item.DocumentNumber, item.CostCenter, item.ContractNumber,
                        item.Contractor, item.Adjustment, item.BeforeTax, item.Tax, item.Total, item.Validation, item.SourceFileName, item.SheetName };
                    for (int i = 0; i < values.Length; i++) header.Cells[r, i + 1].Value = values[i];
                    header.Cells[r++, 2].Style.Numberformat.Format = "yyyy/mm/dd";
                    foreach (var line in item.Lines)
                    {
                        object[] data = { item.DocumentNumber, line.ExcelRow, line.Description, line.WorkCode, line.Location,
                            line.WorkPeriod, line.Unit, line.Quantity, line.UnitPrice, line.Amount, line.Currency };
                        for (int i = 0; i < data.Length; i++) detail.Cells[d, i + 1].Value = data[i];
                        d++;
                    }
                }
                foreach (var sheet in new[] { header, detail })
                {
                    sheet.Cells.Style.Font.Name = "Microsoft JhengHei UI";
                    sheet.Cells.Style.Font.Size = 12;
                    sheet.Cells[1, 1, 1, sheet.Dimension.End.Column].Style.Font.Bold = true;
                    sheet.Cells[sheet.Dimension.Address].AutoFilter = true;
                    sheet.View.FreezePanes(2, 1);
                    for (int col = 1; col <= sheet.Dimension.End.Column; col++) sheet.Column(col).Width = 20;
                }
                header.Column(6).Width = 36;
                header.Column(11).Width = 55;
                header.Column(12).Width = 55;
                detail.Column(3).Width = 36;
                header.Cells[2, 7, r - 1, 10].Style.Numberformat.Format = "#,##0.###";
                if (d > 2) detail.Cells[2, 8, d - 1, 10].Style.Numberformat.Format = "#,##0.###";
                package.SaveAs(new FileInfo(path));
            }
        }
    }
}
