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
    private static void Main(string[] args)
    {
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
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
        const string paySummary = "215427";
        var fifth = ContractorInvoiceErp.BuildReimbursementInput(invoices, "VNW0014732", "1002594-202610", "說明", "7730", paySummary);
        Check(fifth.Count == 3 && fifth[0].Text == "1002594{Tab}215427" && fifth[0].DelayAfterMilliseconds == 10000
            && fifth[1].Text == "{Tab 3}2{Tab}{Tab 4}3001761757{Tab 2}3000437821{Tab 2}",
            "ERP05 pauses at the voucher number and uses the requested Tab counts for the two tax IDs");
        const string detailRow = "77301002594-202610{Tab}WW{Tab}E136EC25THP{Tab}179{Tab 2}";
        Check(fifth[2].Text == "說明{Tab}{Enter}" + detailRow && fifth.All(a => !a.IsClick),
            "ERP05 confirms the description with Tab and Enter and continues to the detail row");
        Check(fifth.All(a => a.Step == 1), "ERP05 runs from the existing one-step auto input window");
        var editableSequence = ContractorInvoiceErp.FormatTestInput(fifth);
        var replay = ContractorInvoiceErp.BuildTestInput(editableSequence);
        Check(replay.Select(a => new { a.Text, a.IsClick, a.DelayAfterMilliseconds })
            .SequenceEqual(fifth.Select(a => new { a.Text, a.IsClick, a.DelayAfterMilliseconds })),
            "ERP test round-trips the key batches, waits, and keyboard confirmation");
        Check(ContractorInvoiceErp.BuildTestInput("說明{CONFIRM}A").Single().Text == "說明{Tab}{Enter}A",
            "legacy confirmation tokens replay with Tab and Enter");
        var customWait = ContractorInvoiceErp.BuildReimbursementInput(invoices, "VNW0014732", "1002594-202610",
            "說明", "7730", paySummary, waitSeconds: 15);
        Check(customWait[0].DelayAfterMilliseconds == 15000
            && ContractorInvoiceErp.BuildTestInput(ContractorInvoiceErp.FormatTestInput(customWait))[0].DelayAfterMilliseconds == 15000,
            "ERP05 uses the entered wait and preserves it in the test sequence");
        Check(ContractorInvoiceErp.BuildTestInput("A{WAIT 5000}B")[0].DelayAfterMilliseconds == 5000,
            "existing five-second wait tokens still work");
        Check(ContractorInvoiceErp.BuildReimbursementInput(invoices, "VNW0014732", "1002594-202610", "X%{Y}", "7730", paySummary)[2].Text
            == "X{%}{{}Y{}}{Tab}{Enter}" + detailRow, "typed values escape SendKeys special characters");
        var customized = ContractorInvoiceErp.BuildReimbursementInput(invoices, "VNW0014732", "1002594-202610", "說明",
            "7820", paySummary, "XX", "E999", "F");
        Check(customized[2].Text.StartsWith("說明{Tab}{Enter}78201002594-202610{Tab}XX{Tab}E999FC25THP{Tab}"),
            "department and three detail codes can be changed without rebuilding");
        var withSubject = ContractorInvoiceErp.BuildReimbursementInput(invoices, "VNW0014732", "1002594-202610",
            "說明", "7820", paySummary, "XX", "E999", "F", "6321AB");
        Check(withSubject[1].Text == "{Tab 3}2{Tab}6321AB{Tab 4}3001761757{Tab 2}3000437821{Tab 2}"
            && withSubject[2].Text == customized[2].Text,
            "the accounting subject is entered as selected");
        Reject(() => ContractorInvoiceErp.BuildReimbursementInput(invoices, "VNW0014732",
            "1002594-202610", "說明", "78A0", paySummary), "cost department must contain four digits");
        var multiple = ContractorInvoiceErp.BuildReimbursementInput(new List<dt311_Invoice> { invoice, invoice },
            "VNW0014732", "1002594-202610", "說明", "7730", paySummary);
        Check(multiple[2].Text == "說明{Tab}{Enter}" + detailRow + detailRow,
            "multiple detail rows use exactly two Tabs after each invoice number");
        Reject(() => ContractorInvoiceErp.BuildReimbursementInput(invoices, "VNW0014732", "", "說明", "7730", paySummary), "missing related number rejected");
        Reject(() => ContractorInvoiceErp.BuildReimbursementInput(invoices, "VNW0014732", "1002594-202610", "", "7730", paySummary), "missing description rejected");
        Reject(() => ContractorInvoiceErp.BuildReimbursementInput(invoices, "VNW0014732", "1002594-202610", new string('A', 61), "7730", paySummary),
            "a description over the ERP dialog's 60-character limit is rejected");
        Reject(() => ContractorInvoiceErp.BuildReimbursementInput(invoices, "VNW0014732", "1002594-202610", "說明", "7730", " "),
            "missing contractor pay summary number rejected");
        Reject(() => ContractorInvoiceErp.BuildReimbursementInput(invoices, "VNW0014732", "1002594-202610", "X\nY", "7730", paySummary), "control characters rejected");
        Reject(() => ContractorInvoiceErp.BuildInvoiceInput(new List<dt311_Invoice>(), "VNW0014732"), "empty selection rejected");
        invoice.IssueDate = null;
        Reject(() => ContractorInvoiceErp.BuildInvoiceInput(invoices, "VNW0014732"), "incomplete invoice rejected");
        invoice.TotalBeforeVAT = null;
        invoice.VATAmount = null;
        Check(ContractorInvoiceErp.BuildReimbursementInput(invoices, "VNW0014732", "1002594-202610", "說明", "7730", paySummary)[2].Text
            == fifth[2].Text, "ERP05 does not require the date and amounts that it skips");
        invoice.BuyerTax = null;
        Reject(() => ContractorInvoiceErp.BuildReimbursementInput(invoices, "VNW0014732", "1002594-202610", "說明", "7730", paySummary),
            "ERP05 requires the buyer tax ID from the invoice");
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
        var subjects = new[]
        {
            new dt311_AccountingSubject { Code = "5201", DisplayName = "外包服務費" }
        };
        var departments = new[]
        {
            new dm_Departments { Id = "7730", DisplayName = "設備維護部" },
            new dm_Departments { Id = "7820", DisplayName = "行政管理部" },
            new dm_Departments { Id = "78", DisplayName = "管理單位" },
            new dm_Departments { Id = "78A0", DisplayName = "測試部門" }
        };
        using (var info = new uc311_ContractorReimbursementInfo(subjects, departments, "7730"))
        using (var timer = new Timer { Interval = 200 })
        {
            var department = (LookUpEdit)Field(info, "cbbCostDepartment");
            var subject = (LookUpEdit)Field(info, "cbbAccountingSubject");
            Check(info.CostDepartment == "7730" && ((List<dm_Departments>)department.Properties.DataSource).Count == 2
                && info.AccountingSubjectCode == "", "department defaults to the login department and lists only four-digit codes");
            department.EditValue = "7820";
            subject.EditValue = "5201";
            ((TextEdit)Field(info, "txbSummaryCode")).Text = "XX";
            ((TextEdit)Field(info, "txbEnvironmentCode")).Text = "E999";
            ((TextEdit)Field(info, "txbVoucherCode")).Text = "F";
            Check(info.CostDepartment == "7820" && info.AccountingSubjectCode == "5201"
                && info.SummaryCode == "XX" && info.EnvironmentCode == "E999" && info.VoucherCode == "F",
                "both dropdown selections and all editable codes are read from the dialog");
            ((TextEdit)Field(info, "txbSummaryCode")).Text = "WW";
            ((TextEdit)Field(info, "txbEnvironmentCode")).Text = "E136";
            ((TextEdit)Field(info, "txbVoucherCode")).Text = "E";
            var related = (TextEdit)Field(info, "txbRelatedNumber");
            var paySummaryEditor = (TextEdit)Field(info, "txbContractorPaySummaryNumber");
            var description = (TextEdit)Field(info, "txbDescription");
            var summary = (TextEdit)Field(info, "txbSummaryCode");
            var environment = (TextEdit)Field(info, "txbEnvironmentCode");
            var voucher = (TextEdit)Field(info, "txbVoucherCode");
            var wait = (SpinEdit)Field(info, "spinWaitSeconds");
            Check(info.WaitSeconds == 10, "ERP05 dialog defaults to ten seconds");
            wait.Value = 15;
            Check(info.WaitSeconds == 15, "ERP05 dialog exposes the edited wait");
            wait.Value = 10;
            related.Text = "1002594-202610";
            Check(info.ContractorPaySummaryNumber == "", "the contractor pay summary number starts blank");
            paySummaryEditor.Text = " " + paySummary + " ";
            Check(info.ContractorPaySummaryNumber == paySummary, "the contractor pay summary number is editable and trimmed");
            paySummaryEditor.Text = paySummary;
            description.Text = "廢棄物清運費用";
            bool laidOut = false;
            Exception captureError = null;
            timer.Tick += (_, e) =>
            {
                var form = info.FindForm();
                if (form == null || !form.Visible) return;
                timer.Stop();
                try
                {
                    laidOut = department.Visible && related.Visible && department.Top == related.Top && department.Right < related.Left
                        && paySummaryEditor.Visible && subject.Visible && paySummaryEditor.Top == subject.Top
                        && paySummaryEditor.Top > department.Bottom && paySummaryEditor.Right < subject.Left
                        && description.Visible && description.Top > paySummaryEditor.Bottom
                        && summary.Visible && environment.Visible && voucher.Visible && summary.Top > description.Bottom
                        && summary.Top == environment.Top && environment.Top == voucher.Top
                        && summary.Right < environment.Left && environment.Right < voucher.Left
                        && wait.Visible && wait.Top == related.Top && related.Right < wait.Left
                        && department.Width < subject.Width;
                    using (var bitmap = new Bitmap(form.Width, form.Height))
                    {
                        form.DrawToBitmap(bitmap, new Rectangle(Point.Empty, bitmap.Size));
                        bitmap.Save(args.Length > 0 ? args[0] : Path.Combine(Path.GetTempPath(), "311-ContractorReimbursementInfo.png"));
                    }
                }
                catch (Exception ex)
                {
                    captureError = ex;
                }
                finally
                {
                    form.Close();
                }
            };
            timer.Start();
            info.ShowInput(null);
            if (captureError != null) throw captureError;
            Check(laidOut, "the ERP05 dialog places the wait beside the related number and narrows the department field");
        }
        Console.WriteLine("Completed checks without sending input to ERP or writing business data.");
    }
}
