using DevExpress.XtraEditors;

namespace KnowledgeSystem.Views._03_DepartmentManage._11_ExpenseReimbursement
{
    public partial class uc311_ContractorReimbursementInfo : XtraUserControl
    {
        public uc311_ContractorReimbursementInfo()
        {
            InitializeComponent();
        }

        public string RelatedNumber => txbRelatedNumber.Text.Trim();
        public string Description => txbDescription.Text.Trim();
    }
}
