using BusinessLayer;
using DataAccessLayer;
using DevExpress.Office.Utils;
using DevExpress.XtraEditors;
using DevExpress.XtraGrid.Views.Grid;
using DevExpress.XtraGrid.Views.Grid.ViewInfo;
using DocumentFormat.OpenXml.Spreadsheet;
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
using System.Threading.Tasks;
using System.Windows.Forms;

namespace KnowledgeSystem.Views._03_DepartmentManage._06_Signature
{
    public partial class f306_SignDocInfo : DevExpress.XtraEditors.XtraForm
    {
        public f306_SignDocInfo()
        {
            InitializeComponent();
            InitializeIcon();
        }

        public EventFormInfo eventInfo = EventFormInfo.Create;
        public string formName = "";
        public int idBase = -1;
        string idDept2word = TPConfigs.LoginUser.IdDepartment.Substring(0, 2);

        int idRoleConfirm = -1;

        List<dm_JobTitle> jobTitles;
        List<dt306_SignRole> roleConfirms;

        List<dt306_ProgInfo> progInfos;
        List<dt306_Progress> progress;

        BindingSource sourceAtts = new BindingSource();
        List<Attachment> baseAtts;

        private class Attachment : dt306_BaseAtts
        {
            public string EncryptName { get; set; }
            public dt306_BaseAtts BaseAtt { get; set; }
            public bool IsProcessed { get; set; }
        }

        private void InitializeIcon()
        {
            btnCancel.ImageOptions.SvgImage = TPSvgimages.Cancel;
            btnApproval.ImageOptions.SvgImage = TPSvgimages.EmailSend;
            btnConfirm.ImageOptions.SvgImage = TPSvgimages.EmailSend;
        }

        private void f306_SignDocInfo_Load(object sender, EventArgs e)
        {
            var baseData = dt306_BaseBUS.Instance.GetItemById(idBase);
            if (baseData == null)
            {
                MsgTP.MsgShowInfomation("找不到核簽文件，請重新載入清單。");
                Close();
                return;
            }

            Text = $"核簽文件 | {baseData.Code} | {baseData.DisplayName}";
            tabbedControlGroup1.SelectedTabPageIndex = 0;

            jobTitles = dm_JobTitleBUS.Instance.GetList();
            roleConfirms = dt306_SignRoleBUS.Instance.GetList();

            var users = dm_UserBUS.Instance.GetList();
            progress = dt306_ProgressBUS.Instance.GetListByIdBase(idBase);

            var progressInfo = (from data in progress
                                join usr in users on data.IdUsr equals usr.Id
                                select new { data, usr }).ToList();

            // Thêm danh sách các bước vào StepProgressBar
            foreach (var item in progressInfo)
            {
                var barItem = new StepProgressBarItem();
                barItem.ContentBlock1.Caption = $"{item.usr.IdDepartment} {item.usr.DisplayName}";
                barItem.ContentBlock1.Description = $"{item.usr.Id}\r\n{jobTitles.FirstOrDefault(r => r.Id == item.usr.JobCode).DisplayName}";
                barItem.ContentBlock2.Caption = roleConfirms.FirstOrDefault(r => r.Id == item.data.IdRole)?.DisplayName;
                stepProgressDoc.Items.Add(barItem);
            }
            stepProgressDoc.ItemOptions.Indicator.Width = 40;

            progInfos = dt306_ProgInfoBUS.Instance.GetListByIdBase(idBase).Where(r => r.IdUsr != "VNW0000000").ToList();
            int nextStepIndex = progressInfo.FindIndex(r => r.data.IdUsr == baseData.NextStepProg);
            var latestHistory = progInfos.OrderByDescending(r => r.Id).FirstOrDefault();
            stepProgressDoc.SelectedItemIndex = nextStepIndex >= 0
                ? nextStepIndex - 1
                : progressInfo.FindIndex(r => r.data.IdUsr == latestHistory?.IdUsr);

            // Thêm lịch sử trình ký vào gridProcess
            var lsHistoryProcess = (from data in progInfos
                                    join usr in users on data.IdUsr equals usr.Id
                                    join job in jobTitles on usr.JobCode equals job.Id
                                    select new
                                    {
                                        data,
                                        usr,
                                        job,
                                        DisplayName = $"{usr.Id} LG{usr.IdDepartment}/{usr.DisplayName}"
                                    }).ToList();

            gcHistoryProcess.DataSource = lsHistoryProcess;

            gvHistoryProcess.ReadOnlyGridView();

            if (baseData.IsProcess && !baseData.IsCancel && baseData.NextStepProg == TPConfigs.LoginUser.Id)
                idRoleConfirm = progress.FirstOrDefault(r => r.IdUsr == baseData.NextStepProg)?.IdRole ?? -1;

            btnApproval.Visibility = DevExpress.XtraBars.BarItemVisibility.Never;
            btnConfirm.Visibility = DevExpress.XtraBars.BarItemVisibility.Never;
            btnCancel.Visibility = DevExpress.XtraBars.BarItemVisibility.Never;

            // Thêm các file vào gvDocs
            baseAtts = dt306_BaseAttsBUS.Instance.GetListByIdBase(idBase).Where(r => r.IsCancel != true).Select(r => new Attachment() { BaseAtt = r }).ToList();
            sourceAtts.DataSource = baseAtts;
            gcDocs.DataSource = sourceAtts;
            gvDocs.ReadOnlyGridView();

            if (idRoleConfirm == 1 || idRoleConfirm == 2)
                btnCancel.Visibility = DevExpress.XtraBars.BarItemVisibility.Always;
        }

        private void gvDocs_DoubleClick(object sender, EventArgs e)
        {
            if (idRoleConfirm != 1 && idRoleConfirm != 2)
                return;

            GridView view = sender as GridView;
            var pt = view.GridControl.PointToClient(System.Windows.Forms.Control.MousePosition);
            GridHitInfo hitInfo = view.CalcHitInfo(pt);
            if (!hitInfo.InRowCell) return;

            int idAtt = Convert.ToInt32(view.GetRowCellValue(hitInfo.RowHandle, gColIdAtt));
            var attProgress = dm_AttachmentBUS.Instance.GetItemById(idAtt);
            string fileName = attProgress?.EncryptionName ?? "";

            string sourceFolder = Path.Combine(TPConfigs.Folder306, idBase.ToString());
            string sourcePath = Path.Combine(sourceFolder, fileName);
            string destPath = Path.Combine(TPConfigs.TempFolderData, $"sign_{DateTime.Now:yyyyMMddHHmmss}.pdf");

            if (!Directory.Exists(TPConfigs.TempFolderData))
                Directory.CreateDirectory(TPConfigs.TempFolderData);

            File.Copy(sourcePath, destPath, true);

            switch (idRoleConfirm)
            {
                case 1:
                    f00_PdfTools pdfTools = new f00_PdfTools(destPath, sourceFolder);
                    pdfTools.ShowDialog();

                    // Truy cập giá trị chuỗi trả về sau khi Form đã đóng
                    string encrytFileName = pdfTools.OutFileName;
                    string describe = pdfTools.Describe;
                    if (string.IsNullOrEmpty(encrytFileName) && string.IsNullOrWhiteSpace(describe))
                        return;

                    Attachment itemToUpdate = baseAtts.SingleOrDefault(item => item.BaseAtt.IdAtt == idAtt);
                    itemToUpdate.IsProcessed = true;
                    if (string.IsNullOrEmpty(encrytFileName))
                    {
                        itemToUpdate.BaseAtt.Desc = describe;
                        itemToUpdate.BaseAtt.UsrCancel = TPConfigs.LoginUser.Id;
                        itemToUpdate.BaseAtt.IsCancel = true;
                        itemToUpdate.EncryptName = null;
                    }
                    else
                    {
                        itemToUpdate.BaseAtt.Desc = "已簽名";
                        itemToUpdate.BaseAtt.IsCancel = false;
                        itemToUpdate.BaseAtt.UsrCancel = null;
                        itemToUpdate.EncryptName = encrytFileName;
                    }

                    gvDocs.RefreshData();

                    // Kiểm tra xem có văn kiện nào được đi tiếp không, Nếu có mới hiện nút Approval
                    bool CanConfirm = baseAtts.Any(r => r.EncryptName != null);
                    btnApproval.Visibility = CanConfirm ? DevExpress.XtraBars.BarItemVisibility.Always : DevExpress.XtraBars.BarItemVisibility.Never;
                    break;
                case 2:
                    f00_VIewFile fView = new f00_VIewFile(destPath, false, true);
                    fView.ShowDialog();

                    // Truy cập giá trị chuỗi trả về sau khi Form đã đóng
                    bool IsConfirm = fView.IsConfirm;
                    describe = fView.Describe;

                    if (IsConfirm != true) return;// Kiểm tra xem đã xác nhận hay chưa

                    itemToUpdate = baseAtts.SingleOrDefault(item => item.BaseAtt.IdAtt == idAtt);
                    itemToUpdate.IsProcessed = true;
                    if (string.IsNullOrEmpty(describe))
                    {
                        itemToUpdate.BaseAtt.Desc = "已確認";
                        itemToUpdate.BaseAtt.IsCancel = false;
                        itemToUpdate.BaseAtt.UsrCancel = null;
                    }
                    else
                    {
                        itemToUpdate.BaseAtt.Desc = describe;
                        itemToUpdate.BaseAtt.UsrCancel = TPConfigs.LoginUser.Id;
                        itemToUpdate.BaseAtt.IsCancel = true;
                        itemToUpdate.EncryptName = null;
                    }

                    gvDocs.RefreshData();

                    // Kiểm tra xem có văn kiện nào được đi tiếp không, Nếu có mới hiện nút Approval
                    CanConfirm = baseAtts.Any(r => r.IsProcessed && !r.BaseAtt.IsCancel);
                    btnConfirm.Visibility = CanConfirm ? DevExpress.XtraBars.BarItemVisibility.Always : DevExpress.XtraBars.BarItemVisibility.Never;
                    break;
            }
        }

        private void btnApproval_ItemClick(object sender, DevExpress.XtraBars.ItemClickEventArgs e)
        {
            SaveApprovalStep(1);
        }

        private void btnCancel_ItemClick(object sender, DevExpress.XtraBars.ItemClickEventArgs e)
        {
            XtraInputBoxArgs args = new XtraInputBoxArgs
            {
                Caption = TPConfigs.SoftNameTW,
                Prompt = "退回文件原因",
                DefaultButtonIndex = 0,
                Editor = new MemoEdit(),
                DefaultResponse = ""
            };

            var result = XtraInputBox.Show(args);
            if (result == null) return;
            string describe = result?.ToString() ?? "";

            var baseData = dt306_BaseBUS.Instance.GetItemById(idBase);
            baseData.NextStepProg = "";
            baseData.IsProcess = false;
            baseData.IsCancel = true;
            baseData.Desc = $"被{TPConfigs.LoginUser.DisplayName}退回，說明：{describe}";

            dt306_BaseBUS.Instance.AddOrUpdate(baseData);

            // Đưa tất cả các file ra ngoài folder để sau này xem lại vì sao bị trả về
            foreach (var item in baseAtts)
            {
                item.UsrCancel = TPConfigs.LoginUser.Id;
                dt306_BaseAttsBUS.Instance.AddOrUpdate(item.BaseAtt);
            }

            var allAtts = dt306_BaseAttsBUS.Instance.GetListByIdBase(idBase);
            foreach (var item in allAtts)
            {
                var att = dm_AttachmentBUS.Instance.GetItemById(item.IdAtt);
                string sourceFile = Path.Combine(TPConfigs.Folder306, idBase.ToString(), att.EncryptionName);
                string destFile = Path.Combine(TPConfigs.Folder306, att.EncryptionName);

                File.Copy(sourceFile, destFile, true);
            }

            // Các bước trước nếu chưa gửi note thì khỏi gửi luôn
            var progInfoSendNote = dt306_ProgInfoBUS.Instance.GetListByIdBase(idBase)
                .Where(r => string.IsNullOrEmpty(r.SendNoteTime.ToString())).ToList();
            foreach (var item in progInfoSendNote)
            {
                item.SendNoteTime = DateTime.Now;
                dt306_ProgInfoBUS.Instance.AddOrUpdate(item);
            }

            // Gửi bước cuối cùng
            dt306_ProgInfo info = new dt306_ProgInfo()
            {
                IdBase = idBase,
                IdUsr = TPConfigs.LoginUser.Id,
                RespTime = DateTime.Now,
                Desc = "退回"
            };

            dt306_ProgInfoBUS.Instance.Add(info);

            Close();
        }

        private void btnConfirm_ItemClick(object sender, DevExpress.XtraBars.ItemClickEventArgs e)
        {
            SaveApprovalStep(2);
        }

        private void SaveApprovalStep(int roleId)
        {
            if (baseAtts.Any(r => !r.IsProcessed))
            {
                MsgTP.MsgShowInfomation("請處理所有文件！");
                return;
            }

            var signedFiles = baseAtts.Where(r => !string.IsNullOrEmpty(r.EncryptName))
                .ToDictionary(r => r.BaseAtt.Id, r => r.EncryptName);
            var rejectedFiles = baseAtts.Where(r => r.BaseAtt.IsCancel)
                .ToDictionary(r => r.BaseAtt.Id, r => r.BaseAtt.Desc);

            try
            {
                if (dt306_BaseBUS.Instance.SaveApprovalStep(idBase, TPConfigs.LoginUser.Id, roleId,
                    TPConfigs.Folder306, signedFiles, rejectedFiles))
                {
                    Close();
                    return;
                }

                MsgTP.MsgShowInfomation("核簽狀態已變更，請重新載入文件。");
                Close();
            }
            catch (Exception ex)
            {
                var logger = new Logger.TPLogger(nameof(f306_SignDocInfo), TPConfigs.LoginUser.Id);
                logger.Error(nameof(SaveApprovalStep), $"IdBase={idBase}{Environment.NewLine}{ex}");
                MsgTP.MsgShowInfomation("無法儲存核簽結果，請重試。");
            }
        }
    }
}
