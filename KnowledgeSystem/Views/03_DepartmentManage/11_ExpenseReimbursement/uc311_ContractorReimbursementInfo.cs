using DataAccessLayer;
using DevExpress.XtraEditors;
using KnowledgeSystem.Helpers;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Forms;

namespace KnowledgeSystem.Views._03_DepartmentManage._11_ExpenseReimbursement
{
    public partial class uc311_ContractorReimbursementInfo : XtraUserControl
    {
        public uc311_ContractorReimbursementInfo()
        {
            InitializeComponent();
            txbSummaryCode.Text = "WW";
            txbEnvironmentCode.Text = "E136";
            txbVoucherCode.Text = "E";
        }

        public uc311_ContractorReimbursementInfo(IEnumerable<dt311_AccountingSubject> accountingSubjects,
            IEnumerable<dm_Departments> departments, string defaultDepartment) : this()
        {
            cbbAccountingSubject.Properties.DataSource = accountingSubjects.OrderBy(subject => subject.Code).ToList();

            var costDepartments = departments.Where(department => ContractorInvoiceErp.IsCostDepartmentCode(department.Id))
                .OrderBy(department => department.Id).ToList();
            cbbCostDepartment.Properties.DataSource = costDepartments;
            if (costDepartments.Any(department => department.Id == defaultDepartment))
                cbbCostDepartment.EditValue = defaultDepartment;
        }

        public DialogResult ShowInput(IWin32Window owner)
        {
            var args = new XtraDialogArgs(owner, this, "外包費用報銷資料",
                new[] { DialogResult.OK, DialogResult.Cancel }, 0);
            args.Showing += (_, e) =>
            {
                e.Buttons[DialogResult.OK].Text = "確定";
                e.Buttons[DialogResult.Cancel].Text = "取消";
            };
            return XtraDialog.Show(args);
        }

        public string RelatedNumber => txbRelatedNumber.Text.Trim();
        public string ContractorPaySummaryNumber => txbContractorPaySummaryNumber.Text.Trim();
        public string Description => txbDescription.Text.Trim();
        public string AccountingSubjectCode => cbbAccountingSubject.EditValue as string ?? "";
        public string CostDepartment => cbbCostDepartment.EditValue as string ?? "";
        public string SummaryCode => txbSummaryCode.Text.Trim();
        public string EnvironmentCode => txbEnvironmentCode.Text.Trim();
        public string VoucherCode => txbVoucherCode.Text.Trim();
        public int WaitSeconds => (int)spinWaitSeconds.Value;
    }
}
