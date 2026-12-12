using DevExpress.XtraBars;
using DevExpress.XtraEditors;
using KnowledgeSystem.Helpers;
using System;
using System.Windows.Forms;

namespace KnowledgeSystem.Views._03_DepartmentManage._12_WireRodEmployeeEval
{
    public sealed partial class f312_ExportPeriod : XtraForm
    {
        public DateTime FromMonth => new DateTime(startMonthEdit.DateTime.Year, startMonthEdit.DateTime.Month, 1);
        public DateTime ToMonth => new DateTime(endMonthEdit.DateTime.Year, endMonthEdit.DateTime.Month, 1);

        public f312_ExportPeriod()
        {
            InitializeComponent();

            var today = DateTime.Today;
            startMonthEdit.DateTime = new DateTime(today.Year, 1, 1);
            endMonthEdit.DateTime = new DateTime(today.Year, today.Month, 1);
        }

        private void Export_ItemClick(object sender, ItemClickEventArgs e)
        {
            Confirm();
        }

        private void Cancel_ItemClick(object sender, ItemClickEventArgs e)
        {
            CancelExport();
        }

        private void Confirm()
        {
            if (!ValidateChildren()) return;

            if (startMonthEdit.EditValue == null || endMonthEdit.EditValue == null || FromMonth > ToMonth)
            {
                MsgTP.MsgError("請選擇有效月份，起始月份不可晚於結束月份。");
                startMonthEdit.Focus();
                return;
            }

            DialogResult = DialogResult.OK;
            Close();
        }

        private void CancelExport()
        {
            DialogResult = DialogResult.Cancel;
            Close();
        }

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            if (!startMonthEdit.IsPopupOpen && !endMonthEdit.IsPopupOpen)
            {
                if (keyData == Keys.Escape)
                {
                    CancelExport();
                    return true;
                }

                if (keyData == Keys.Enter)
                {
                    Confirm();
                    return true;
                }
            }

            return base.ProcessCmdKey(ref msg, keyData);
        }
    }
}
