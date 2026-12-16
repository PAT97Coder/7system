using BusinessLayer;
using DataAccessLayer;
using System;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Xml;
using System.Xml.Linq;

internal static class HDonXmlTests
{
    private static void Check(bool value, string message)
    {
        if (!value) throw new Exception(message);
        Console.WriteLine("PASS: " + message);
    }

    private static void Reject<T>(Action action, string message) where T : Exception
    {
        try { action(); }
        catch (T) { Check(true, message); return; }
        throw new Exception(message);
    }

    private static void Main(string[] args)
    {
        string xml = File.ReadAllText(args[0]);
        var source = HDonInvoiceXml.Read(xml);
        var parsed = HDonInvoiceXml.Parse(source);
        var invoice = parsed.Invoice;
        Check(invoice.TransactionID == "A33718D1701721B2", "first provider security code is the invoice ID");
        var replacedCode = new XElement(source);
        replacedCode.Descendants().Single(e => e.Name.LocalName == "TTin"
            && e.Elements().Any(c => c.Name.LocalName == "DLieu" && c.Value == "A33718D1701721B2"))
            .Elements().Single(e => e.Name.LocalName == "DLieu").Value = "3CE1A820B643B379";
        Check(HDonInvoiceXml.Parse(replacedCode).Invoice.TransactionID == "3CE1A820B643B379",
            "lookup code is preserved exactly without an XML prefix");
        var printerInvoice = new XElement(source);
        var lookupField = printerInvoice.Descendants().Single(e => e.Name.LocalName == "TTin"
            && e.Elements().Any(c => c.Name.LocalName == "DLieu" && c.Value == "A33718D1701721B2"));
        lookupField.Elements().Single(e => e.Name.LocalName == "TTruong").Value = "Mã TC";
        lookupField.Elements().Single(e => e.Name.LocalName == "DLieu").Value = "X5HD3JV9M";
        var printed = HDonInvoiceXml.Parse(printerInvoice);
        Check(printed.Invoice.TransactionID == "X5HD3JV9M"
            && printed.Items.All(i => i.IdInvoice == printed.Invoice.TransactionID),
            "printer invoice uses the abbreviated lookup label and links every item");
        var noCode = new XElement(source);
        noCode.Descendants().Where(e => e.Name.LocalName == "TTin"
            && e.Elements().Any(c => c.Name.LocalName == "DLieu" && c.Value == "A33718D1701721B2")).Remove();
        var fallback = HDonInvoiceXml.Parse(noCode);
        Check(fallback.Invoice.TransactionID.StartsWith("XML_")
            && fallback.Items.All(i => i.IdInvoice == fallback.Invoice.TransactionID),
            "missing lookup code falls back to a generated ID, not the tax authority code or QR data");
        noCode.Descendants().Single(e => e.Name.LocalName == "SHDon").Value = "000143";
        Check(HDonInvoiceXml.Parse(noCode).Invoice.TransactionID == fallback.Invoice.TransactionID,
            "fallback identity normalizes leading zeros");
        Check(invoice.InvoiceCode == "1C26TYY" && invoice.InvoiceNumber == "143"
            && invoice.SellerTax == "3001794449" && invoice.BuyerTax == "3000437821"
            && invoice.IssueDate == new DateTime(2026, 4, 3), "sample invoice identity and date");
        Check(invoice.TotalBeforeVAT == 7920000m && invoice.VATAmount == 633600m
            && invoice.TotalAfterVAT == 8553600m, "sample invoice totals");
        var existing = new dt311_Invoice
        {
            TransactionID = invoice.TransactionID, SourceType = "HDon", InvoiceCode = parsed.InvoiceSymbol,
            InvoiceNumber = "000143", IssueDate = invoice.IssueDate, SellerTax = invoice.SellerTax,
            BuyerTax = invoice.BuyerTax, TotalBeforeVAT = invoice.TotalBeforeVAT, VATAmount = invoice.VATAmount,
            TotalAfterVAT = invoice.TotalAfterVAT, IdDept = "78", CreateBy = "VNW0014732", AttId = 123,
            LicensePlate = "38LD-002.16", OdometerReading = 3456
        };
        string updateMessage;
        Check(HDonInvoiceXml.TryUpdateInvoiceCode(existing, parsed, out updateMessage)
            && existing.InvoiceCode == "1C26TYY", "reimport same TransactionID corrects legacy serial");
        Check(existing.TransactionID == invoice.TransactionID && existing.AttId == 123
            && existing.IdDept == "78" && existing.CreateBy == "VNW0014732"
            && existing.InvoiceNumber == "000143" && existing.LicensePlate == "38LD-002.16" && existing.OdometerReading == 3456,
            "correction preserves stored identity, attachment, department and business fields");
        Check(HDonInvoiceXml.TryUpdateInvoiceCode(existing, parsed, out updateMessage)
            && existing.InvoiceCode == "1C26TYY", "repeated reimport is an unchanged success");
        existing.InvoiceCode = parsed.InvoiceSymbol;
        existing.TotalAfterVAT += 1m;
        Check(!HDonInvoiceXml.TryUpdateInvoiceCode(existing, parsed, out updateMessage)
            && existing.InvoiceCode == parsed.InvoiceSymbol, "amount conflict rejects without modifying serial");
        existing.TotalAfterVAT = invoice.TotalAfterVAT;
        existing.BuyerTax = "OTHER";
        Check(!HDonInvoiceXml.TryUpdateInvoiceCode(existing, parsed, out updateMessage), "buyer mismatch rejected");
        existing.BuyerTax = invoice.BuyerTax;
        existing.IssueDate = invoice.IssueDate.Value.AddDays(1);
        Check(!HDonInvoiceXml.TryUpdateInvoiceCode(existing, parsed, out updateMessage), "date mismatch rejected");
        existing.IssueDate = invoice.IssueDate;
        existing.TransactionID = "OTHER";
        Check(!HDonInvoiceXml.TryUpdateInvoiceCode(existing, parsed, out updateMessage), "different lookup ID rejected");
        existing.TransactionID = invoice.TransactionID;
        existing.SourceType = "OTHER";
        Check(!HDonInvoiceXml.TryUpdateInvoiceCode(existing, parsed, out updateMessage), "other import source protected");
        existing.SourceType = "HDon";
        existing.InvoiceCode = "C25THP";
        Check(!HDonInvoiceXml.TryUpdateInvoiceCode(existing, parsed, out updateMessage), "unrelated serial cannot be overwritten");
        Check(parsed.Items.Count == 2 && parsed.Items[0].Amount == 0m
            && parsed.Items[0].VATRate == "KCT" && parsed.Items[0].DisplayName.Contains("1002594"),
            "zero-value descriptive row and non-taxable code preserved");
        Check(parsed.Items[1].Quantity == 1320m && parsed.Items[1].UnitPrice == 6000m
            && parsed.Items[1].Amount == 7920000m && parsed.Items[1].VATRate == "8",
            "quantity, price, amount and VAT rate");
        Check(parsed.Items.All(i => i.IdInvoice == invoice.TransactionID)
            && invoice.TransactionID.Length <= 50 && invoice.LicensePlate == null,
            "detail linkage and non-fuel invoice");
        var namespaced = new XElement(source);
        foreach (var e in namespaced.DescendantsAndSelf()) e.Name = XName.Get(e.Name.LocalName, "urn:test");
        Check(HDonInvoiceXml.Parse(namespaced).Invoice.TransactionID == invoice.TransactionID,
            "namespace independent parsing and stable import key");
        var padded = new XElement(source);
        padded.Descendants().Single(e => e.Name.LocalName == "SHDon").Value = "00000143";
        Check(HDonInvoiceXml.Parse(padded).Invoice.TransactionID == invoice.TransactionID,
            "leading zero invoice numbers share duplicate key");
        var oldCulture = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("vi-VN");
            var decimalInput = new XElement(source);
            decimalInput.Descendants().First(e => e.Name.LocalName == "SLuong").Value = "12.345";
            Check(HDonInvoiceXml.Parse(decimalInput).Items[0].Quantity == 12.345m,
                "XML decimals do not depend on Windows culture");
        }
        finally { CultureInfo.CurrentCulture = oldCulture; }
        var incomplete = new XElement(source);
        incomplete.Descendants().First(e => e.Name.LocalName == "KHMSHDon").Remove();
        Reject<InvalidDataException>(() => HDonInvoiceXml.Parse(incomplete), "missing invoice form number rejected");
        var missingSymbol = new XElement(source);
        missingSymbol.Descendants().First(e => e.Name.LocalName == "KHHDon").Remove();
        Reject<InvalidDataException>(() => HDonInvoiceXml.Parse(missingSymbol), "missing invoice symbol rejected");
        var displaySample = new XElement(source);
        displaySample.Descendants().First(e => e.Name.LocalName == "KHHDon").Value = " C25THP ";
        displaySample.Descendants().First(e => e.Name.LocalName == "KHMSHDon").Value = " 1 ";
        Check(HDonInvoiceXml.Parse(displaySample).Invoice.InvoiceCode == "1C25THP", "printed serial combines form number and trimmed symbol");
        incomplete = new XElement(source);
        incomplete.Descendants().First(e => e.Name.LocalName == "SHDon").Remove();
        Reject<InvalidDataException>(() => HDonInvoiceXml.Parse(incomplete), "missing identity rejected");
        var mismatch = new XElement(source);
        mismatch.Descendants().First(e => e.Name.LocalName == "TgTTTBSo").Value = "1";
        Reject<InvalidDataException>(() => HDonInvoiceXml.Parse(mismatch), "inconsistent totals rejected");
        Reject<XmlException>(() => HDonInvoiceXml.Read("<!DOCTYPE HDon [<!ENTITY x SYSTEM 'file:///invalid'>]><HDon>&x;</HDon>"),
            "DTD and external entities rejected");
        Check(HDonInvoiceXml.Parse(XElement.Parse("<OtherInvoice />")) == null,
            "other providers continue through existing format configuration");
        if (args.Length > 1)
        {
            var second = HDonInvoiceXml.Parse(HDonInvoiceXml.Read(File.ReadAllText(args[1])));
            Check(second.Invoice.TransactionID == "LUE2JZRMT664RE1"
                && second.Items.All(i => i.IdInvoice == second.Invoice.TransactionID),
                "second provider secret code is the invoice and detail ID");
            Check(second.Invoice.SellerTax == "3001761757" && second.Invoice.InvoiceCode == "1C25THP"
                && second.Invoice.InvoiceNumber == "179" && second.Invoice.IssueDate == new DateTime(2025, 12, 16),
                "second provider invoice identity and date");
            Check(second.Invoice.TotalBeforeVAT == 850000m && second.Invoice.VATAmount == 68000m
                && second.Invoice.TotalAfterVAT == 918000m, "second provider invoice totals");
            Check(second.Items.Count == 1 && second.Items[0].Quantity == 1m
                && second.Items[0].UnitPrice == 850000m && second.Items[0].Amount == 850000m
                && second.Items[0].VATRate == "8" && second.Items[0].Unit == "Xe"
                && second.Items[0].DisplayName.Contains("38LD-002.16"),
                "second provider detail, empty optional fields and extra metadata");
        }
        Console.WriteLine("Completed XML parser checks; no database writes.");
    }
}
