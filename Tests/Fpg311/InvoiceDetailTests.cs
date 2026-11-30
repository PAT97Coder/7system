using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Windows.Forms;
using DataAccessLayer;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Grid;
using KnowledgeSystem.Views._03_DepartmentManage._11_ExpenseReimbursement;

internal static class InvoiceDetailTests
{
    private static object Field(object target, string name)
    {
        return target.GetType().GetField(name, BindingFlags.NonPublic | BindingFlags.Instance).GetValue(target);
    }

    private static void RemoveHandler(GridView view, object target, string eventName, string methodName)
    {
        var eventInfo = typeof(GridView).GetEvent(eventName);
        var method = target.GetType().GetMethod(methodName, BindingFlags.NonPublic | BindingFlags.Instance);
        eventInfo.RemoveEventHandler(view, Delegate.CreateDelegate(eventInfo.EventHandlerType, target, method));
    }

    [STAThread]
    private static void Main()
    {
        using (var control = new uc311_ExpenseMain())
        using (var form = new DevExpress.XtraEditors.XtraForm())
        {
            var grid = (GridControl)Field(control, "gcData");
            var master = (GridView)Field(control, "gvData");
            RemoveHandler(master, control, "MasterRowGetChildList", "gvData_MasterRowGetChildList");
            master.MasterRowGetChildList += (sender, e) => e.ChildList = new List<dt311_InvoiceItem>
            {
                new dt311_InvoiceItem { Id = 1, IdInvoice = "TEST", LineNumber = "1", DisplayName = "測試服務",
                    Quantity = 1.25m, UnitPrice = 100m, Amount = 125m, VATRate = "8" }
            };
            grid.Parent.Controls.Remove(grid);
            form.Controls.Add(grid);
            grid.Dock = DockStyle.Fill;
            grid.DataSource = new[] { new { data = new dt311_Invoice { TransactionID = "TEST", InvoiceNumber = "1" } } };
            form.Show();
            Application.DoEvents();
            grid.ForceInitialize();
            master.ExpandMasterRow(0);
            Application.DoEvents();
            var detail = master.GetDetailView(0, 0) as GridView;
            if (detail == null) throw new Exception("Detail view did not open");
            var expected = new Dictionary<string, string>
            {
                { "LineNumber", "序號" }, { "DisplayName", "商品、服務名稱" }, { "Unit", "單位" },
                { "Quantity", "數量" }, { "UnitPrice", "單價" }, { "Amount", "金額" },
                { "VATRate", "增值稅率" }, { "VATAmount", "增值稅額" }, { "Note", "備註" }
            };
            if (detail.VisibleColumns.Count != expected.Count || detail.RowCount != 1)
                throw new Exception("Unexpected generated detail columns or missing data");
            foreach (var pair in expected)
                if (detail.Columns[pair.Key] == null || detail.Columns[pair.Key].Caption != pair.Value)
                    throw new Exception("Wrong caption: " + pair.Key);
            if (detail.OptionsBehavior.Editable || detail.OptionsBehavior.AutoPopulateColumns
                || detail.Appearance.HeaderPanel.Font.Name != "Microsoft JhengHei UI"
                || Math.Abs(detail.Appearance.HeaderPanel.Font.Size - 14.25F) > 0.01F)
                throw new Exception("Detail style did not inherit the Designer template");
            Console.WriteLine("PASS: expanded master-detail inherits all 9 Traditional Chinese captions, fonts and read-only settings; no generated English columns.");
            form.Close();
        }
    }
}
