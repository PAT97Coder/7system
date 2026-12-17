using DevExpress.XtraEditors;

namespace KnowledgeSystem.Views._03_DepartmentManage._20_AuditManagement
{
    // The root menu can be auto-opened by f00_FluentFrame; keep that entry usable.
    public class uc320_AuditManagementGroup : XtraUserControl
    {
        public uc320_AuditManagementGroup()
        {
            Controls.Add(new uc320_mainjihua { Dock = System.Windows.Forms.DockStyle.Fill });
        }
    }
}
