using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Windows.Forms;
using DataAccessLayer;
using DevExpress.Utils.Menu;
using DevExpress.XtraEditors;
using KnowledgeSystem.Helpers;
using KnowledgeSystem.Views._03_DepartmentManage._11_ExpenseReimbursement;

internal static class ContractorInvoiceErpTests
{
    private static void Check(bool condition, string message)
    {
        if (!condition) throw new Exception(message);
        Console.WriteLine("PASS: " + message);
    }

    private static void Reject(Action action, string message)
    {
        try { action(); }
        catch (InvalidOperationException) { Check(true, message); return; }
        throw new Exception(message);
    }

    private static object Field(object target, string name)
    {
        return target.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic).GetValue(target);
    }

    [STAThread]
    private static void Main()
    {
        CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("vi-VN");
        Check(ContractorInvoiceErp.ExtractContractNumber("1002594-202610") == "1002594",
            "header contract number comes from the part before the related-number hyphen");
        Reject(() => ContractorInvoiceErp.ExtractContractNumber("1002594-202613"), "invalid related-number month rejected");
        const string rawTest = "C26TYY{TAB}335{TAB}20260804{TAB}品名{TAB}3001794449{TAB}2070000{TAB}165600{TAB}VNW0003688{TAB}";
        var testActions = ContractorInvoiceErp.BuildTestInput(rawTest);
        Check(testActions.Count == 1 && testActions[0].Text == rawTest && testActions[0].Step == 1,
            "test input preserves user-authored SendKeys and final tab exactly");
        Check(ContractorInvoiceErp.BuildTestInput("A\tB{TAB}\r\nC{ENTER}")[0].Text == "A{TAB}B{TAB}C{ENTER}",
            "pasted tabs become Tab keys and formatting newlines do not alter navigation");
        Reject(() => ContractorInvoiceErp.BuildTestInput(" \r\n "), "empty test sequence rejected");
        var invoice = new dt311_Invoice { InvoiceCode = "C25THP", InvoiceNumber = "179", SellerTax = "3001761757",
            BuyerTax = "3000437821", IssueDate = new DateTime(2025, 12, 16), TotalBeforeVAT = 850000m, VATAmount = 68000m };
        var invoices = new List<dt311_Invoice> { invoice };
        var contractor = ContractorInvoiceErp.BuildContractorInvoiceInput(invoices, "VNW0014732", "廢棄物清運處理合約");
        const string contractorRow = "C25THP{Tab}179{Tab}20251216{Tab}廢棄物清運處理合約{Tab}3001761757{Tab}850000{Tab}68000{Tab}VNW0014732{Tab}";
        Check(contractor.Count == 1 && contractor[0].Text == contractorRow,
            "fourth input starts at invoice code and tabs through all eight fields including product name");
        var twoInvoices = new List<dt311_Invoice> { invoice, new dt311_Invoice
        {
            InvoiceCode = "C26TYY", InvoiceNumber = "143", SellerTax = "3001794449",
            IssueDate = new DateTime(2026, 4, 3), TotalBeforeVAT = 7920000m, VATAmount = 633600m
        } };
        var twoRows = ContractorInvoiceErp.BuildContractorInvoiceInput(twoInvoices, "VNW0014732", "廢棄物清運處理合約")[0].Text;
        Check(twoRows == contractorRow + "C26TYY{Tab}143{Tab}20260403{Tab}廢棄物清運處理合約{Tab}3001794449{Tab}7920000{Tab}633600{Tab}VNW0014732{Tab}"
            && twoRows.Split(new[] { "{Tab}" }, StringSplitOptions.None).Length - 1 == 16,
            "two invoices send exactly eight tabs per row with one tab after each employee ID");
        Reject(() => ContractorInvoiceErp.BuildContractorInvoiceInput(invoices, "VNW0014732", " "), "missing product name rejected");
        Reject(() => ContractorInvoiceErp.BuildContractorInvoiceInput(invoices, "VNW0014732", "X\nY"), "product name cannot inject navigation keys");
        var fourth = ContractorInvoiceErp.BuildInvoiceInput(invoices, "VNW0014732");
        Check(fourth.Count == 2 && fourth[0].Text == "LG"
            && fourth[1].Text == "C25THP{Tab}179{Tab}20251216{Tab}3001761757{Tab}850000{Tab}68000{Tab}VNW0014732{Tab}",
            "existing reimbursement invoice sequence is unchanged");
        var fifth = ContractorInvoiceErp.BuildReimbursementInput(invoices, "VNW0014732", "1002594-202610", "說明", "7730");
        Check(fifth.Count == 4 && fifth[0].Text == "1002594{Tab}"
            && fifth[1].Text.Contains("LG{Tab}{Tab}7730{Tab}")
            && fifth[2].Text == "說明{ENTER}"
            && fifth[3].Text == "7730{Tab}1002594-202610{Tab}WW{Tab}E136{Tab}E{Tab}C25THP{Tab}179{Tab}3001761757{Tab}850000{Tab}68000{Tab}{Tab}{Tab}{Tab}",
            "fifth fills contract header, confirms description with Enter, then sends the outsourced detail columns");
        Check(fifth.All(a => a.Step == 1 && !a.IsClick), "both new entries use the existing one-step auto input window");
        Check(ContractorInvoiceErp.BuildReimbursementInput(invoices, "VNW0014732", "1002594-202610", "X%{Y}", "7730")[2].Text
            == "X{%}{{}Y{}}{ENTER}", "typed values escape SendKeys special characters");
        var customized = ContractorInvoiceErp.BuildReimbursementInput(invoices, "VNW0014732", "1002594-202610", "說明", "7820", "XX", "E999", "F");
        Check(customized[3].Text.StartsWith("7820{Tab}1002594-202610{Tab}XX{Tab}E999{Tab}F{Tab}"),
            "department and three detail codes can be changed without rebuilding");
        var multiple = ContractorInvoiceErp.BuildReimbursementInput(new List<dt311_Invoice> { invoice, invoice },
            "VNW0014732", "1002594-202610", "說明", "7730");
        Check(multiple[3].Text == fifth[3].Text + fifth[3].Text,
            "multiple invoice rows traverse all thirteen detail fields without extra row separators");
        Reject(() => ContractorInvoiceErp.BuildReimbursementInput(invoices, "VNW0014732", "", "說明", "7730"), "missing related number rejected");
        Reject(() => ContractorInvoiceErp.BuildReimbursementInput(invoices, "VNW0014732", "1002594-202610", "", "7730"), "missing description rejected");
        Reject(() => ContractorInvoiceErp.BuildReimbursementInput(invoices, "VNW0014732", "1002594-202610", "X\nY", "7730"), "control characters rejected");
        Reject(() => ContractorInvoiceErp.BuildInvoiceInput(new List<dt311_Invoice>(), "VNW0014732"), "empty selection rejected");
        invoice.IssueDate = null;
        Reject(() => ContractorInvoiceErp.BuildInvoiceInput(invoices, "VNW0014732"), "incomplete invoice rejected");
        using (var screen = new uc311_ExpenseMain())
        {
            var menu4 = (DXMenuItem)Field(screen, "itemERP04");
            var menu5 = (DXMenuItem)Field(screen, "itemERP05");
            var testButton = (DevExpress.XtraBars.BarButtonItem)Field(screen, "btnErpTest");
            Check(testButton.Caption == "ERP 測試" && testButton.Alignment == DevExpress.XtraBars.BarItemLinkAlignment.Right
                && testButton.Visibility == DevExpress.XtraBars.BarItemVisibility.Never,
                "ERP test button is right-aligned and hidden until permission initialization");
            Check(menu4.Caption == "ERP：外包發票資料輸入" && menu4.BeginGroup
                && menu5.Caption == "ERP：外包費用報銷資料輸入" && !menu5.BeginGroup,
                "menu 4 begins a separate group followed by menu 5");
        }
        using (var form = new XtraForm())
        using (var info = new uc311_ContractorReimbursementInfo())
        {
            form.ClientSize = info.Size;
            form.Controls.Add(info);
            info.Dock = DockStyle.Fill;
            form.Show();
            Application.DoEvents();
            var related = (TextEdit)Field(info, "txbRelatedNumber");
            var description = (TextEdit)Field(info, "txbDescription");
            related.Text = "7700-202611";
            description.Text = "外包費用測試";
            Check(info.RelatedNumber == "7700-202611" && info.Description == "外包費用測試"
                && related.Visible && description.Visible && description.Top > related.Bottom
                && related.Width > 300 && description.Width > 300, "both required inputs are visible and correctly arranged");
            using (var bitmap = new Bitmap(form.Width, form.Height))
            {
                form.DrawToBitmap(bitmap, new Rectangle(Point.Empty, bitmap.Size));
                bitmap.Save(Path.Combine(Path.GetTempPath(), "311-ContractorReimbursementInfo.png"));
            }
            form.Close();
        }
        Console.WriteLine("Completed checks without sending input to ERP or writing business data.");
    }
}
