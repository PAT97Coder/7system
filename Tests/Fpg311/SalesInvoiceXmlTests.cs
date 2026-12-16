using BusinessLayer;
using System;
using System.IO;
using System.Linq;
using System.Xml.Linq;

internal static class SalesInvoiceXmlTests
{
    private static void Check(bool condition, string message)
    {
        if (!condition) throw new Exception(message);
        Console.WriteLine("PASS: " + message);
    }

    private static void Reject(XElement root, string message)
    {
        try { HDonInvoiceXml.Parse(root); }
        catch (InvalidDataException) { Check(true, message); return; }
        throw new Exception(message);
    }

    private static XElement Field(XElement root, string name)
    {
        return root.Descendants().Single(e => e.Name.LocalName == name);
    }

    private static void Main(string[] args)
    {
        var source = HDonInvoiceXml.Read(File.ReadAllText(args[0]));
        var parsed = HDonInvoiceXml.Parse(source);
        Check(parsed.Invoice.InvoiceCode == "2C26TKS" && parsed.Invoice.InvoiceNumber == "812"
            && parsed.Invoice.TotalBeforeVAT == 1170000m && parsed.Invoice.VATAmount == 0m
            && parsed.Invoice.TotalAfterVAT == 1170000m, "sales invoice identity and totals");
        Check(parsed.Items.Count == 1 && parsed.Items[0].Amount == 1170000m
            && parsed.Items[0].VATRate == null && parsed.Items[0].IdInvoice == parsed.Invoice.TransactionID,
            "detail preserved without inventing a VAT rate");
        Check(HDonInvoiceXml.Parse(source).Invoice.TransactionID == parsed.Invoice.TransactionID,
            "stable identity on repeated parsing");
        var missingTotal = new XElement(source);
        Field(missingTotal, "TgTTTBSo").Remove();
        Reject(missingTotal, "missing total rejected");
        var vat = new XElement(source);
        Field(vat, "KHMSHDon").Value = "1";
        Reject(vat, "VAT invoice missing tax totals still rejected");
        Field(vat, "TToan").Add(new XElement("TgTCThue", "1000000"), new XElement("TgTThue", "170000"));
        Check(HDonInvoiceXml.Parse(vat).Invoice.VATAmount == 170000m, "explicit VAT totals preserved");
        Field(vat, "TgTTTBSo").Value = "1";
        Reject(vat, "inconsistent VAT totals rejected");
        var partial = new XElement(source);
        Field(partial, "TToan").Add(new XElement("TgTThue", "170000"));
        Reject(partial, "partial tax totals not silently replaced");
        var mismatch = new XElement(source);
        Field(mismatch, "TToan").Add(new XElement("TgTCThue", "1"), new XElement("TgTThue", "0"));
        Reject(mismatch, "explicit inconsistent sales totals rejected");
    }
}
