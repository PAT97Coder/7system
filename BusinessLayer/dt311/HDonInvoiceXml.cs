using DataAccessLayer;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Xml;
using System.Xml.Linq;

namespace BusinessLayer
{
    public sealed class HDonInvoiceData
    {
        public dt311_Invoice Invoice { get; set; }
        public List<dt311_InvoiceItem> Items { get; set; }
        public dt311_SellerBuyer Seller { get; set; }
        public dt311_SellerBuyer Buyer { get; set; }
        public string InvoiceSymbol { get; set; }
    }

    public static class HDonInvoiceXml
    {
        public static XElement Read(string xml)
        {
            var settings = new XmlReaderSettings
            {
                DtdProcessing = DtdProcessing.Prohibit,
                XmlResolver = null,
                MaxCharactersInDocument = 10 * 1024 * 1024
            };
            using (var text = new StringReader(xml))
            using (var reader = XmlReader.Create(text, settings))
                return XElement.Load(reader);
        }

        private static XElement Child(XElement parent, string name)
        {
            return parent?.Elements().SingleOrDefault(e => e.Name.LocalName == name);
        }

        private static string Text(XElement parent, string name)
        {
            return Child(parent, name)?.Value.Trim();
        }

        private static decimal? Number(XElement parent, string name)
        {
            var value = Text(parent, name);
            if (string.IsNullOrWhiteSpace(value)) return null;
            decimal number;
            if (!decimal.TryParse(value, NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint,
                CultureInfo.InvariantCulture, out number))
                throw new InvalidDataException("發票數值格式不正確：" + name);
            return number;
        }

        public static HDonInvoiceData Parse(XElement root)
        {
            if (root.Name.LocalName != "HDon") return null;
            var data = Child(root, "DLHDon");
            var header = Child(data, "TTChung");
            var content = Child(data, "NDHDon");
            var seller = Child(content, "NBan");
            var buyer = Child(content, "NMua");
            var totals = Child(content, "TToan");
            DateTime issueDate;
            if (header == null || content == null || seller == null || buyer == null || totals == null
                || !DateTime.TryParseExact(Text(header, "NLap"), "yyyy-MM-dd", CultureInfo.InvariantCulture,
                    DateTimeStyles.None, out issueDate))
                throw new InvalidDataException("發票 XML 缺少必要資訊或日期格式不正確。");

            var invoice = new dt311_Invoice
            {
                SourceType = "HDon",
                InvoiceCode = string.IsNullOrWhiteSpace(Text(header, "KHMSHDon")) || string.IsNullOrWhiteSpace(Text(header, "KHHDon"))
                    ? null : Text(header, "KHMSHDon") + Text(header, "KHHDon"),
                InvoiceNumber = Text(header, "SHDon"),
                IssueDate = issueDate,
                SellerTax = Text(seller, "MST"),
                BuyerTax = Text(buyer, "MST"),
                TotalBeforeVAT = Number(totals, "TgTCThue"),
                VATAmount = Number(totals, "TgTThue"),
                TotalAfterVAT = Number(totals, "TgTTTBSo")
            };
            // Hóa đơn bán hàng không tách riêng tiền thuế; không áp dụng cho hóa đơn GTGT.
            if (Text(header, "KHMSHDon") == "2"
                && !invoice.TotalBeforeVAT.HasValue && !invoice.VATAmount.HasValue
                && invoice.TotalAfterVAT.HasValue)
            {
                invoice.TotalBeforeVAT = invoice.TotalAfterVAT;
                invoice.VATAmount = 0m;
            }
            if (new[] { invoice.InvoiceCode, invoice.InvoiceNumber, invoice.SellerTax, invoice.BuyerTax,
                Text(seller, "Ten"), Text(buyer, "Ten") }.Any(string.IsNullOrWhiteSpace)
                || !invoice.TotalBeforeVAT.HasValue || !invoice.VATAmount.HasValue || !invoice.TotalAfterVAT.HasValue)
                throw new InvalidDataException("發票 XML 缺少號碼、買賣方或金額資訊。");
            if (Math.Abs(invoice.TotalBeforeVAT.Value + invoice.VATAmount.Value - invoice.TotalAfterVAT.Value) > 1m)
                throw new InvalidDataException("發票未稅金額、稅額與總金額不一致。");

            invoice.TransactionID = LookupCode(data);
            if (string.IsNullOrEmpty(invoice.TransactionID))
            {
                using (var sha = SHA256.Create())
                {
                    var key = invoice.SellerTax + "|" + invoice.InvoiceCode + "|" + NormalizeNumber(invoice.InvoiceNumber);
                    invoice.TransactionID = "XML_" + BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes(key)))
                        .Replace("-", "").Substring(0, 40);
                }
            }
            var items = (Child(content, "DSHHDVu")?.Elements() ?? Enumerable.Empty<XElement>())
                .Where(e => e.Name.LocalName == "HHDVu").Select(e => new dt311_InvoiceItem
                {
                    IdInvoice = invoice.TransactionID,
                    LineNumber = Text(e, "STT"),
                    Code = Text(e, "MHHDVu"),
                    DisplayName = Text(e, "THHDVu"),
                    Unit = Text(e, "DVTinh"),
                    Quantity = Number(e, "SLuong"),
                    UnitPrice = Number(e, "DGia"),
                    Amount = Number(e, "ThTien"),
                    VATRate = Text(e, "TSuat")?.TrimEnd('%').Trim(),
                    VATAmount = Number(e, "TThue")
                }).ToList();
            if (items.Count == 0 || items.Any(i => string.IsNullOrWhiteSpace(i.DisplayName)))
                throw new InvalidDataException("發票 XML 沒有有效的明細資料。");

            return new HDonInvoiceData
            {
                Invoice = invoice, Items = items, InvoiceSymbol = Text(header, "KHHDon"),
                Seller = new dt311_SellerBuyer { Tax = invoice.SellerTax, DisplayName = Text(seller, "Ten") },
                Buyer = new dt311_SellerBuyer { Tax = invoice.BuyerTax, DisplayName = Text(buyer, "Ten") }
            };
        }

        private static string NormalizeLabel(string value)
        {
            var text = (value ?? "").Normalize(NormalizationForm.FormD);
            return new string(text.Where(c => CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark
                && char.IsLetterOrDigit(c)).ToArray()).ToLowerInvariant();
        }

        private static string LookupCode(XElement data)
        {
            var labels = new HashSet<string>
            {
                "sobaomat", "masobaomat", "mabaomat", "masobimat", "mabimat", "matracuu", "matracuuhoadon", "matc"
            };
            var directNames = new HashSet<string> { "matracuu", "mtcuu", "transactionid" };
            var codes = data.Descendants().Where(e => directNames.Contains(NormalizeLabel(e.Name.LocalName)))
                .Select(e => e.Value.Trim())
                .Concat(data.Descendants().Where(e => e.Name.LocalName == "TTin"
                    && e.Parent?.Name.LocalName == "TTKhac"
                    && labels.Contains(NormalizeLabel(Text(e, "TTruong"))))
                    .Select(e => Text(e, "DLieu")))
                .Where(code => !string.IsNullOrWhiteSpace(code)).Distinct(StringComparer.Ordinal).ToList();
            if (codes.Count > 1)
                throw new InvalidDataException("發票 XML 包含不同的查詢碼，請確認來源資料。");
            var result = codes.SingleOrDefault();
            if (result != null && (result.Length > 50 || result.Any(char.IsControl)))
                throw new InvalidDataException("發票查詢碼格式不正確。");
            return result;
        }

        // Chỉ hiệu chỉnh ký hiệu, giữ khóa và toàn bộ dữ liệu nghiệp vụ của hóa đơn đã nhập.
        public static bool TryUpdateInvoiceCode(dt311_Invoice existing, HDonInvoiceData parsed, out string message)
        {
            var incoming = parsed?.Invoice;
            if (existing == null || incoming == null || string.IsNullOrWhiteSpace(incoming.TransactionID)
                || existing.TransactionID != incoming.TransactionID || existing.SourceType != "HDon")
            {
                message = "發票識別碼或來源不一致，無法更新。";
                return false;
            }
            if (existing.SellerTax != incoming.SellerTax || existing.BuyerTax != incoming.BuyerTax
                || NormalizeNumber(existing.InvoiceNumber) != NormalizeNumber(incoming.InvoiceNumber)
                || existing.IssueDate?.Date != incoming.IssueDate?.Date
                || existing.TotalBeforeVAT != incoming.TotalBeforeVAT || existing.VATAmount != incoming.VATAmount
                || existing.TotalAfterVAT != incoming.TotalAfterVAT
                || string.IsNullOrWhiteSpace(incoming.InvoiceCode)
                || (existing.InvoiceCode != incoming.InvoiceCode && existing.InvoiceCode != parsed.InvoiceSymbol))
            {
                message = "此識別碼的發票資料與原紀錄不一致，請確認買賣方、字軌、號碼、日期與金額；原資料未變更。";
                return false;
            }
            if (existing.InvoiceCode == incoming.InvoiceCode)
                message = "發票已存在且字軌一致，無須更新。";
            else
            {
                existing.InvoiceCode = incoming.InvoiceCode;
                message = "發票字軌已更新，原有明細與業務關聯保持不變。";
            }
            return true;
        }

        public static string NormalizeNumber(string value)
        {
            var normalized = (value ?? "").Trim().TrimStart('0');
            return normalized.Length == 0 ? "0" : normalized;
        }
    }
}
