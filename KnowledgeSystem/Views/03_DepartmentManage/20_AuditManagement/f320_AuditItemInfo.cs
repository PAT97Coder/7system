using BusinessLayer;
using DataAccessLayer;
using DevExpress.XtraEditors;
using KnowledgeSystem.Helpers;
using System;
using System.Linq;
using System.Windows.Forms;

namespace KnowledgeSystem.Views._03_DepartmentManage._20_AuditManagement
{
    public partial class f320_AuditItemInfo : XtraForm
    {
        private readonly dt320_AuditItem auditItem;
        private static readonly string[] Codes = { "M", "H", "Q", "Y" };

        public f320_AuditItemInfo() : this(null) { }

        public f320_AuditItemInfo(dt320_AuditItem item)
        {
            InitializeComponent();
            auditItem = item;
            btnConfirm.ImageOptions.SvgImage = TPSvgimages.Confirm;
        }

        private void f320_AuditItemInfo_Load(object sender, EventArgs e)
        {
            Text = auditItem == null ? "新增稽核項目" : "修改稽核項目";
            txbName.Text = auditItem?.DisplayName ?? string.Empty;
            cbbCycle.SelectedIndex = auditItem == null ? 0 : Array.IndexOf(Codes, auditItem.CycleType);
        }

        private void btnConfirm_ItemClick(object sender, DevExpress.XtraBars.ItemClickEventArgs e)
        {
            btnConfirm.Enabled = false;
            try
            {
                string itemName = txbName.Text.Trim();
                if (string.IsNullOrEmpty(itemName) || itemName.Length > 200 || cbbCycle.SelectedIndex < 0)
                { XtraMessageBox.Show(this, "請填寫稽核項目及週期。"); return; }
                if (TPConfigs.LoginUser == null)
                { XtraMessageBox.Show(this, "請先登入。"); return; }
                var items = dt320_AuditItemBUS.Instance.GetList();
                if (items.Any(i => i.Id != (auditItem?.Id ?? 0) &&
                    string.Equals(i.DisplayName.Trim(), itemName, StringComparison.OrdinalIgnoreCase)))
                { XtraMessageBox.Show(this, "稽核項目已存在。"); return; }
                if (auditItem != null && !items.Any(i => i.Id == auditItem.Id))
                { XtraMessageBox.Show(this, "稽核項目已刪除，請重新整理。"); return; }
                var record = auditItem ?? new dt320_AuditItem {
                    CreateAt = DateTime.Now, CreateBy = TPConfigs.LoginUser.Id, IsActive = true
                };
                record.DisplayName = itemName;
                record.CycleType = Codes[cbbCycle.SelectedIndex];
                bool saved = auditItem == null ? dt320_AuditItemBUS.Instance.Add(record) > 0 :
                    dt320_AuditItemBUS.Instance.AddOrUpdate(record);
                if (!saved) { XtraMessageBox.Show(this, "儲存失敗。"); return; }
                DialogResult = DialogResult.OK;
                Close();
            }
            catch (Exception ex) { XtraMessageBox.Show(this, "儲存失敗：" + ex.Message); }
            finally { btnConfirm.Enabled = true; }
        }
    }
}
