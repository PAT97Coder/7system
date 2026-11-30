using DataAccessLayer;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using static KnowledgeSystem.Views._03_DepartmentManage._11_ExpenseReimbursement.f311_AutoERP;

namespace KnowledgeSystem.Helpers
{
    public static class ContractorInvoiceErp
    {
        public static List<ErpAction> BuildTestInput(string sequence)
        {
            // Xuống dòng chỉ để trình bày; phím điều hướng phải được viết rõ trong chuỗi.
            sequence = (sequence ?? "").Replace("\r", "").Replace("\n", "").Replace("\t", "{TAB}");
            if (string.IsNullOrWhiteSpace(sequence))
                throw new InvalidOperationException("請輸入測試按鍵字串。");
            if (sequence.Any(char.IsControl))
                throw new InvalidOperationException("測試字串包含不支援的控制字元。");
            return new List<ErpAction> { new ErpAction { Text = sequence } };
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

        private static void ValidateInvoices(IList<dt311_Invoice> invoices, string userId)
        {
            if (invoices == null || invoices.Count == 0)
                throw new InvalidOperationException("請選取要輸入的發票。");
            if (string.IsNullOrWhiteSpace(userId))
                throw new InvalidOperationException("使用者資訊不完整。");
            if (invoices.Any(i => i == null || string.IsNullOrWhiteSpace(i.InvoiceCode)
                || string.IsNullOrWhiteSpace(i.InvoiceNumber) || string.IsNullOrWhiteSpace(i.SellerTax)
                || !i.IssueDate.HasValue || !i.TotalBeforeVAT.HasValue || !i.VATAmount.HasValue))
                throw new InvalidOperationException("發票字軌、號碼、日期、賣方統編及金額不可空白。");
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
            string relatedNumber, string description)
        {
            if (string.IsNullOrWhiteSpace(relatedNumber) || string.IsNullOrWhiteSpace(description))
                throw new InvalidOperationException("請填寫相關編號及說明。");
            var actions = BuildInvoiceInput(invoices, userId);
            if (invoices.Select(i => new { i.SellerTax, i.BuyerTax }).Distinct().Count() != 1)
                throw new InvalidOperationException("請選取相同買賣方的發票。");
            actions.Insert(0, new ErpAction
            {
                Text = Literal(relatedNumber.Trim()) + "{Tab}" + Literal(description.Trim()) + "{Tab}"
            });
            return actions;
        }

        private static string Literal(string value)
        {
            if (value.Any(char.IsControl)) throw new InvalidOperationException("ERP 欄位不可包含換行或控制字元。");
            return string.Concat(value.Select(c => "+^%~(){}[]".Contains(c) ? "{" + c + "}" : c.ToString()));
        }
    }
}
