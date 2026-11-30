using DevExpress.XtraEditors;

namespace KnowledgeSystem.Views._03_DepartmentManage._11_ExpenseReimbursement
{
    public partial class uc311_ContractorReimbursementInfo : XtraUserControl
    {
        public uc311_ContractorReimbursementInfo()
        {
            InitializeComponent();
            txbCostDepartment.Text = Helpers.TPConfigs.LoginUser?.IdDepartment ?? "";
            txbSummaryCode.Text = "WW";
            txbEnvironmentCode.Text = "E136";
            txbVoucherCode.Text = "E";
        }

        public string RelatedNumber => txbRelatedNumber.Text.Trim();
        public string Description => txbDescription.Text.Trim();
        public string CostDepartment => txbCostDepartment.Text.Trim();
        public string SummaryCode => txbSummaryCode.Text.Trim();
        public string EnvironmentCode => txbEnvironmentCode.Text.Trim();
        public string VoucherCode => txbVoucherCode.Text.Trim();
    }
}
