using BusinessLayer;
using DataAccessLayer;
using DevExpress.Utils;
using DevExpress.Utils.Menu;
using DevExpress.Utils.Svg;
using DevExpress.XtraEditors;
using DevExpress.XtraGrid.Views.Grid;
using DevExpress.XtraGrid.Views.Grid.ViewInfo;
using KnowledgeSystem.Helpers;
using KnowledgeSystem.Views._00_Generals;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace KnowledgeSystem.Views._02_StandardsAndTechs._09_ISO14001Docs
{
    public partial class f209_AuditDoc_Info : DevExpress.XtraEditors.XtraForm
    {
        public f209_AuditDoc_Info()
        {
            InitializeComponent();
            InitializeIcon();
            InitializeMenuItems();
        }

        DXMenuItem itemDelDoc;
        DXMenuItem itemEditDoc;
        DXMenuItem itemApprovalHis;

        public dt209_Base currentData = new dt209_Base();
        public dt209_Base parentData = new dt209_Base();

        int idBase = -1;
        dt209_Base baseData;
        bool IsDisable = false;
        bool isCanEdit;
        bool isCanDelete;

        private void InitializeIcon()
        {
            btnReload.ImageOptions.SvgImage = TPSvgimages.Reload;
            btnAdd.ImageOptions.SvgImage = TPSvgimages.Add;
            btnAddMultiFile.ImageOptions.SvgImage = TPSvgimages.Add2;
        }

        DXMenuItem CreateMenuItem(string caption, EventHandler clickEvent, SvgImage svgImage)
        {
            var menuItem = new DXMenuItem(caption, clickEvent, svgImage, DXMenuItemPriority.Normal);
            SetMenuItemProperties(menuItem);
            return menuItem;
        }

        void SetMenuItemProperties(DXMenuItem menuItem)
        {
            menuItem.ImageOptions.SvgImageSize = new Size(24, 24);
            menuItem.AppearanceHovered.ForeColor = Color.Blue;
        }

        private void InitializeMenuItems()
        {
            itemEditDoc = CreateMenuItem("編輯表單", ItemEditDoc_Click, TPSvgimages.Edit);
            itemDelDoc = CreateMenuItem("刪除表單", ItemDelDoc_Click, TPSvgimages.Close);
            itemApprovalHis = CreateMenuItem("核簽歷史", ItemApprovalHis_Click, TPSvgimages.Approval);
        }

        private void ItemApprovalHis_Click(object sender, EventArgs e)
        {
            GridView view = gvData;
            int idForm = Convert.ToInt32(view.GetRowCellValue(view.FocusedRowHandle, gColId));

            f209_SignProg_Detail fDetail = new f209_SignProg_Detail();
            fDetail.idBase = idForm;
            fDetail.ShowDialog();
        }

        private void ItemDelDoc_Click(object sender, EventArgs e)
        {
            if (!Iso209Permission.EnsureCanDeleteCurrentUser()) return;

            var result = XtraInputBox.Show(new XtraInputBoxArgs
            {
                Caption = TPConfigs.SoftNameTW,
                Prompt = "<font='Microsoft JhengHei UI' size=14>請輸入您的工號以確認刪除表單</font>",
                AllowHtmlText = DevExpress.Utils.DefaultBoolean.True,
                DefaultButtonIndex = 0,
                Editor = new TextEdit { Font = new System.Drawing.Font("Microsoft JhengHei UI", 14F) },
                DefaultResponse = ""
            })?.ToString().ToUpper();

            if (string.IsNullOrEmpty(result) || result != TPConfigs.LoginUser.Id.ToUpper()) return;

            GridView view = gvData;
            int idForm = Convert.ToInt32(view.GetRowCellValue(view.FocusedRowHandle, gColId));

            dt209_FormsBUS.Instance.Remove(idForm);
            LoadData();
        }

        private void ItemEditDoc_Click(object sender, EventArgs e)
        {
            if (!Iso209Permission.EnsureCanEditCurrentUser()) return;

            GridView view = gvData;
            int idForm = Convert.ToInt32(view.GetRowCellValue(view.FocusedRowHandle, gColId));

            f209_AddAttachment fAtt = new f209_AddAttachment();
            fAtt.eventInfo = EventFormInfo.Update;
            fAtt.formName = "編輯表單";
            fAtt.baseForm = dt209_FormsBUS.Instance.GetItemById(idForm);
            fAtt.ShowDialog();

            LoadData();
        }

        private void LoadData()
        {
            baseData = dt209_BaseBUS.Instance.GetItemById(idBase);
            parentData = dt209_BaseBUS.Instance.GetParentById(idBase);
            IsDisable = parentData?.IsDisable == true;
            if (IsDisable) btnAdd.Visibility = DevExpress.XtraBars.BarItemVisibility.Never;

            var displayDatas = (from data in dt209_FormsBUS.Instance.GetListByBaseId(idBase)
                                join usr in dm_UserBUS.Instance.GetList() on data.UploadUser equals usr.Id
                                let UsrUploadName = $"{usr.Id.Substring(5)} {usr.DisplayName}"
                                let SuggestedUpdateDate = dt209_FormsBUS.CalculateSuggestedUpdateDate(data.UploadTime, parentData?.NotifyCycle)
                                select new { data, usr, UsrUploadName, SuggestedUpdateDate }).ToList();

            gcData.DataSource = displayDatas;
            gvData.BestFitColumns();
        }

        private void f209_AuditDoc_Info_Load(object sender, EventArgs e)
        {
            idBase = currentData.Id;
            isCanEdit = Iso209Permission.CanEditCurrentUser();
            isCanDelete = Iso209Permission.CanDeleteCurrentUser();

            gvData.ReadOnlyGridView();
            gvData.KeyDown += GridControlHelper.GridViewCopyCellData_KeyDown;

            LoadData();
        }

        private void gvData_PopupMenuShowing(object sender, DevExpress.XtraGrid.Views.Grid.PopupMenuShowingEventArgs e)
        {
            if (e.HitInfo.InRowCell && e.HitInfo.InDataRow && !IsDisable)
            {
                GridView view = sender as GridView;
                var baseForm = (view.GetRow(view.FocusedRowHandle) as dynamic).data as dt209_Forms;

                if (baseForm.DigitalSign == true)
                {
                    e.Menu.Items.Add(itemApprovalHis);
                }

                if (isCanEdit && baseForm.IsProcessing != true)
                {
                    itemEditDoc.BeginGroup = true;
                    e.Menu.Items.Add(itemEditDoc);
                    if (isCanDelete) e.Menu.Items.Add(itemDelDoc);
                }
            }
        }

        private void btnReload_ItemClick(object sender, DevExpress.XtraBars.ItemClickEventArgs e)
        {
            isCanEdit = Iso209Permission.CanEditCurrentUser();
            isCanDelete = Iso209Permission.CanDeleteCurrentUser();
            LoadData();
        }

        private void btnAdd_ItemClick(object sender, DevExpress.XtraBars.ItemClickEventArgs e)
        {
            f209_AddAttachment fAtt = new f209_AddAttachment()
            {
                eventInfo = EventFormInfo.Create,
                formName = "表單",
                currentData = currentData,
                parentData = parentData
            };
            fAtt.ShowDialog();

            LoadData();
        }

        private void gvData_DoubleClick(object sender, EventArgs e)
        {
            DXMouseEventArgs ea = e as DXMouseEventArgs;
            GridView view = sender as GridView;
            GridHitInfo info = view.CalcHitInfo(ea.Location);
            if (!(info.InRow || info.InRowCell)) return;

            bool IsCancel = Convert.ToBoolean(view.GetRowCellValue(view.FocusedRowHandle, gColIsCancel));
            if (IsCancel) return;

            int idForm = Convert.ToInt32(view.GetRowCellValue(view.FocusedRowHandle, gColId));
            dt209_Forms baseForm = dt209_FormsBUS.Instance.GetItemById(idForm);
            if (baseForm.IsProcessing == true) return;

            int idAtt = (int)baseForm.AttId;
            var att = dm_AttachmentBUS.Instance.GetItemById(idAtt);

            string filePath = att.EncryptionName;
            string fileName = att.ActualName;

            string sourcePath = Path.Combine(TPConfigs.Folder209, filePath);
            string destPath = Path.Combine(TPConfigs.TempFolderData, $"{Regex.Replace(baseForm.DisplayName, @"[\\/:*?""<>|]", "")}_{DateTime.Now:yyyyMMddHHmmss}{Path.GetExtension(fileName)}");

            if (!Directory.Exists(TPConfigs.TempFolderData))
                Directory.CreateDirectory(TPConfigs.TempFolderData);

            File.Copy(sourcePath, destPath, true);

            var mainForm = f00_ViewMultiFile.Instance;

            if (!mainForm.Visible)
                mainForm.Show();

            mainForm.OpenFormInDocumentManager(destPath);
        }

        private void btnAddMultiFile_ItemClick(object sender, DevExpress.XtraBars.ItemClickEventArgs e)
        {
            GridView view = gvData;
            int idForm = Convert.ToInt32(view.GetRowCellValue(view.FocusedRowHandle, gColId));

            f209_AddRangeAtts fAdd = new f209_AddRangeAtts();
            fAdd.Text = "上傳多文件";
            fAdd.idBase = currentData.Id;
            fAdd.ShowDialog();

            LoadData();
        }
    }
}
