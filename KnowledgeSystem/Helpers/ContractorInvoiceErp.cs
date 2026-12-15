using DataAccessLayer;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using static KnowledgeSystem.Views._03_DepartmentManage._11_ExpenseReimbursement.f311_AutoERP;

namespace KnowledgeSystem.Helpers
{
    public static class ContractorInvoiceErp
    {
        internal const int DefaultReimbursementWaitSeconds = 10;
        internal const int MinReimbursementWaitSeconds = 1;
        internal const int MaxReimbursementWaitSeconds = 60;
        private const string StepWaitToken = "{WAIT 1000}";
        private const string ConfirmToken = "{CONFIRM}";

        public static string ExtractContractNumber(string relatedNumber)
        {
            var match = Regex.Match((relatedNumber ?? "").Trim(), @"^(?<contract>[0-9]+)-(?<period>[0-9]{6})$");
            DateTime period;
            if (!match.Success || !DateTime.TryParseExact(match.Groups["period"].Value, "yyyyMM",
                CultureInfo.InvariantCulture, DateTimeStyles.None, out period))
                throw new InvalidOperationException("相關號碼格式不正確，應為外包編號及年月，例如 1002594-202610。");
            return match.Groups["contract"].Value;
        }

        public static List<ErpAction> BuildTestInput(string sequence)
        {
            // Xuống dòng chỉ để trình bày; phím điều hướng phải được viết rõ trong chuỗi.
            sequence = (sequence ?? "").Replace("\r", "").Replace("\n", "").Replace("\t", "{TAB}");
            if (string.IsNullOrWhiteSpace(sequence))
                throw new InvalidOperationException("請輸入測試按鍵字串。");
            if (sequence.Any(char.IsControl))
                throw new InvalidOperationException("測試字串包含不支援的控制字元。");
            var actions = new List<ErpAction>();
            ErpAction actionWithoutWait = null;
            foreach (var chunk in Regex.Split(sequence, @"(\{WAIT [0-9]+\}|\{CONFIRM\})", RegexOptions.IgnoreCase))
            {
                if (chunk.Length == 0) continue;
                if (chunk.StartsWith("{WAIT ", StringComparison.OrdinalIgnoreCase) && chunk.EndsWith("}", StringComparison.Ordinal))
                {
                    if (!int.TryParse(chunk.Substring(6, chunk.Length - 7), NumberStyles.None,
                        CultureInfo.InvariantCulture, out int delayMilliseconds)
                        || delayMilliseconds < 1 || delayMilliseconds > MaxReimbursementWaitSeconds * 1000)
                        throw new InvalidOperationException("等待時間必須介於 1 至 60000 毫秒。");
                    if (actionWithoutWait == null)
                    {
                        actionWithoutWait = new ErpAction();
                        actions.Add(actionWithoutWait);
                    }
                    actionWithoutWait.DelayAfterMilliseconds = delayMilliseconds;
                    actionWithoutWait = null;
                    continue;
                }
                actionWithoutWait = chunk.Equals(ConfirmToken, StringComparison.OrdinalIgnoreCase)
                    ? new ErpAction { IsClick = true, ConfirmDescription = true }
                    : new ErpAction { Text = chunk };
                actions.Add(actionWithoutWait);
            }
            return actions;
        }

        public static string FormatTestInput(IEnumerable<ErpAction> actions)
        {
            var sequence = new StringBuilder();
            ErpAction previous = null;
            foreach (var action in actions)
            {
                if (previous != null && !previous.ConfirmDescription && !action.ConfirmDescription
                    && previous.DelayAfterMilliseconds == DefaultErpDelayMilliseconds)
                    sequence.Append(StepWaitToken);
                sequence.Append(action.ConfirmDescription ? ConfirmToken : action.Text);
                if (action.DelayAfterMilliseconds != DefaultErpDelayMilliseconds)
                    sequence.Append("{WAIT ").Append(action.DelayAfterMilliseconds.ToString(CultureInfo.InvariantCulture)).Append('}');
                previous = action;
            }
            return sequence.ToString();
        }

        public static List<ErpAction> BuildContractorInvoiceInput(IList<dt311_Invoice> invoices, string userId, string productName)
        {
            // Giữ nguyên luồng mục ⑤; mục ④ nhập trực tiếp từ cột 發票字軌.
            ValidateInvoices(invoices, userId);
            if (string.IsNullOrWhiteSpace(productName))
                throw new InvalidOperationException("請輸入品名。");
            const string tab = "{Tab}";
            var rows = invoices.Select(i => string.Join(tab, new[]
            {
                Literal(i.InvoiceCode), Literal(i.InvoiceNumber), i.IssueDate.Value.ToString("yyyyMMdd", CultureInfo.InvariantCulture),
                Literal(productName.Trim()), Literal(i.SellerTax), i.TotalBeforeVAT.Value.ToString("0", CultureInfo.InvariantCulture),
                i.VATAmount.Value.ToString("0", CultureInfo.InvariantCulture), Literal(userId)
            }) + tab);
            return new List<ErpAction> { new ErpAction { Text = string.Concat(rows) } };
        }

        private static void ValidateInvoices(IList<dt311_Invoice> invoices, string userId, bool requireDateAndAmounts = true)
        {
            if (invoices == null || invoices.Count == 0)
                throw new InvalidOperationException("請選取要輸入的發票。");
            if (string.IsNullOrWhiteSpace(userId))
                throw new InvalidOperationException("使用者資訊不完整。");
            if (invoices.Any(i => i == null || string.IsNullOrWhiteSpace(i.InvoiceCode)
                || string.IsNullOrWhiteSpace(i.InvoiceNumber) || string.IsNullOrWhiteSpace(i.SellerTax)))
                throw new InvalidOperationException("發票字軌、號碼及賣方統編不可空白。");
            if (requireDateAndAmounts && invoices.Any(i => !i.IssueDate.HasValue || !i.TotalBeforeVAT.HasValue || !i.VATAmount.HasValue))
                throw new InvalidOperationException("發票日期及金額不可空白。");
        }

        public static List<ErpAction> BuildInvoiceInput(IList<dt311_Invoice> invoices, string userId)
        {
            ValidateInvoices(invoices, userId);
            const string tab = "{Tab}";
            var rows = invoices.Select(i => string.Join(tab, new[]
            {
                Literal(i.InvoiceCode), Literal(i.InvoiceNumber), i.IssueDate.Value.ToString("yyyyMMdd", CultureInfo.InvariantCulture),
                Literal(i.SellerTax), i.TotalBeforeVAT.Value.ToString("0", CultureInfo.InvariantCulture),
                i.VATAmount.Value.ToString("0", CultureInfo.InvariantCulture), Literal(userId), ""
            }));
            return new List<ErpAction>
            {
                new ErpAction { Text = "LG" },
                new ErpAction { Text = string.Join(tab, rows) }
            };
        }

        public static List<ErpAction> BuildReimbursementInput(IList<dt311_Invoice> invoices, string userId,
            string relatedNumber, string description, string costDepartment, string contractorPaySummaryNumber,
            string summaryCode = "WW", string environmentCode = "E136", string voucherCode = "E",
            string accountingSubjectCode = null, int waitSeconds = DefaultReimbursementWaitSeconds)
        {
            if (waitSeconds < MinReimbursementWaitSeconds || waitSeconds > MaxReimbursementWaitSeconds)
                throw new InvalidOperationException("彙總表載入等待時間必須介於 1 至 60 秒。");
            if (string.IsNullOrWhiteSpace(relatedNumber) || string.IsNullOrWhiteSpace(description))
                throw new InvalidOperationException("請填寫相關編號及說明。");
            description = description.Trim();
            if (description.Length > 60)
                throw new InvalidOperationException("說明最多可輸入 60 個字。");
            if (string.IsNullOrWhiteSpace(contractorPaySummaryNumber))
                throw new InvalidOperationException("請填寫外包酬金彙總表號。");
            ValidateInvoices(invoices, userId, requireDateAndAmounts: false);
            if (invoices.Any(i => string.IsNullOrWhiteSpace(i.BuyerTax)))
                throw new InvalidOperationException("買方統編不可空白。");
            if (new[] { costDepartment, summaryCode, environmentCode, voucherCode }.Any(string.IsNullOrWhiteSpace))
                throw new InvalidOperationException("請填寫成本部門、摘要代碼、環境代碼及憑證。");
            costDepartment = costDepartment.Trim();
            if (!IsCostDepartmentCode(costDepartment))
                throw new InvalidOperationException("請選擇四位數的成本部門。");
            var contractNumber = ExtractContractNumber(relatedNumber);
            if (invoices.Select(i => new { i.SellerTax, i.BuyerTax }).Distinct().Count() != 1)
                throw new InvalidOperationException("請選取相同買賣方的發票。");
            const string tab = "{Tab}";
            var first = invoices[0];
            var start = contractNumber + tab + Literal(contractorPaySummaryNumber.Trim()) + tab;
            var header = "{Tab 3}2{Tab}W" + Literal(accountingSubjectCode?.Trim() ?? "")
                + "{Tab 4}" + Literal(first.SellerTax) + "{Tab 2}" + Literal(first.BuyerTax) + "{Tab 2}";
            var rows = invoices.Select(i => string.Join(tab, new[]
            {
                costDepartment, Literal(relatedNumber.Trim()), Literal(summaryCode.Trim()),
                Literal(environmentCode.Trim()), Literal(voucherCode.Trim()), Literal(i.InvoiceCode),
                Literal(i.InvoiceNumber)
            }) + "{Tab 2}");
            return new List<ErpAction>
            {
                new ErpAction { Text = start, DelayAfterMilliseconds = waitSeconds * 1000 },
                new ErpAction { Text = header },
                new ErpAction { Text = Literal(description) },
                new ErpAction { IsClick = true, ConfirmDescription = true },
                new ErpAction { Text = string.Concat(rows) }
            };
        }

        internal static bool IsCostDepartmentCode(string code)
        {
            return Regex.IsMatch(code ?? "", @"\A[0-9]{4}\z");
        }

        private static string Literal(string value)
        {
            if (value.Any(char.IsControl)) throw new InvalidOperationException("ERP 欄位不可包含換行或控制字元。");
            return string.Concat(value.Select(c => "+^%~(){}[]".Contains(c) ? "{" + c + "}" : c.ToString()));
        }
    }
}
