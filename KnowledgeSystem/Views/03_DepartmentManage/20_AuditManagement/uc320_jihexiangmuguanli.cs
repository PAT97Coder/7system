using BusinessLayer;
using DataAccessLayer;
using DevExpress.Utils.Menu;
using DevExpress.XtraEditors;
using DevExpress.XtraSplashScreen;
using KnowledgeSystem.Helpers;
using System;
using System.ComponentModel;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace KnowledgeSystem.Views._03_DepartmentManage._20_AuditManagement
{
    public partial class uc320_jihexiangmuguanli : XtraUserControl
    {
        private readonly BindingSource sourceBases = new BindingSource();
        private readonly RefreshHelper helper;
        private static readonly string[] Codes = { "M", "H", "Q", "Y" };
        private static readonly string[] Names = { "每月", "每半年", "每季", "每年" };

        public uc320_jihexiangmuguanli()
        {
            InitializeComponent();
            btnAdd.ImageOptions.SvgImage = TPSvgimages.Add;
            btnReload.ImageOptions.SvgImage = TPSvgimages.Reload;
            helper = new RefreshHelper(gvData, "Id");
        }

        private void uc320_jihexiangmuguanli_Load(object sender, EventArgs e)
        {
            if (DesignMode || LicenseManager.UsageMode == LicenseUsageMode.Designtime) return;
            gvData.ReadOnlyGridView();
            gvData.KeyDown += GridControlHelper.GridViewCopyCellData_KeyDown;
            gvData.OptionsDetail.AllowOnlyOneMasterRowExpanded = true;
            gcData.DataSource = sourceBases;
            LoadData();
        }

        private void LoadData()
        {
            try
            {
                using (var handle = SplashScreenManager.ShowOverlayForm(gcData))
                {
                    helper.SaveViewInfo();
                    sourceBases.DataSource = dt320_AuditItemBUS.Instance.GetList().Select(i => new {
                        i.Id, i.DisplayName,
                        CycleName = Array.IndexOf(Codes, i.CycleType) >= 0 ? Names[Array.IndexOf(Codes, i.CycleType)] : i.CycleType
                    }).ToList();
                    helper.LoadViewInfo();
                    gvData.BestFitColumns();
                    gvData.CollapseAllDetails();
                }
            }
            catch (Exception ex) { XtraMessageBox.Show(this, "載入失敗：" + ex.Message); }
        }

        private void btnAdd_ItemClick(object sender, DevExpress.XtraBars.ItemClickEventArgs e) { EditItem(null); }
        private void btnReload_ItemClick(object sender, DevExpress.XtraBars.ItemClickEventArgs e) { LoadData(); }

        private void EditSelectedItem(int id)
        {
            try
            {
                var item = dt320_AuditItemBUS.Instance.GetItemById(id);
                if (item != null && item.RemoveAt == null) EditItem(item);
            }
            catch (Exception ex) { XtraMessageBox.Show(this, "載入失敗：" + ex.Message); }
        }

        private void gvData_DoubleClick(object sender, EventArgs e)
        {
            var hit = gvData.CalcHitInfo(gcData.PointToClient(Control.MousePosition));
            if (hit.InRowCell && gvData.IsDataRow(hit.RowHandle))
                EditSelectedItem(Convert.ToInt32(gvData.GetRowCellValue(hit.RowHandle, gColId)));
        }

        private void gvData_PopupMenuShowing(object sender, DevExpress.XtraGrid.Views.Grid.PopupMenuShowingEventArgs e)
        {
            if (!e.HitInfo.InRowCell || !e.HitInfo.InDataRow || e.Menu == null) return;
            gvData.FocusedRowHandle = e.HitInfo.RowHandle;
            int id = Convert.ToInt32(gvData.GetRowCellValue(e.HitInfo.RowHandle, gColId));
            var edit = new DXMenuItem("修改稽核項目", (s, args) => EditSelectedItem(id), TPSvgimages.Edit, DXMenuItemPriority.Normal);
            var remove = new DXMenuItem("刪除稽核項目", (s, args) =>
            {
                if (XtraMessageBox.Show(this, "確定刪除此稽核項目？既有計劃仍會保留。", "確認", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
                if (TPConfigs.LoginUser == null) return;
                if (!dt320_AuditItemBUS.Instance.SoftRemoveById(id, TPConfigs.LoginUser.Id))
                    XtraMessageBox.Show(this, "刪除失敗。");
                LoadData();
            }, TPSvgimages.Remove, DXMenuItemPriority.Normal);
            foreach (var item in new[] { edit, remove })
            {
                item.ImageOptions.SvgImageSize = new Size(24, 24);
                item.Appearance.Font = TPConfigs.fontUI14;
                item.Appearance.Options.UseFont = true;
                item.AppearanceHovered.Font = TPConfigs.fontUI14;
                item.AppearanceHovered.Options.UseFont = true;
                item.AppearanceHovered.ForeColor = Color.Blue;
                item.AppearanceHovered.Options.UseForeColor = true;
                e.Menu.Items.Add(item);
            }
        }

        private void EditItem(dt320_AuditItem item)
        {
            using (var form = new f320_AuditItemInfo(item))
                if (form.ShowDialog(FindForm()) == DialogResult.OK) LoadData();
        }
    }
}
