using BusinessLayer;
using DataAccessLayer;
using DevExpress.Utils.Menu;
using DevExpress.XtraEditors;
using DevExpress.XtraGrid.Views.Grid;
using DevExpress.XtraSplashScreen;
using KnowledgeSystem.Helpers;
using KnowledgeSystem.Views._00_Generals;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Windows.Forms;

namespace KnowledgeSystem.Views._03_DepartmentManage._20_AuditManagement
{
    public partial class uc320_mainjihua : XtraUserControl
    {
        private readonly BindingSource sourcePlans = new BindingSource();
        private readonly RefreshHelper helper;
        private readonly string[] detailNames = { "督導單位", "陪集合", "檔案" };
        private List<dt320_PlanDepartment> planDepartments = new List<dt320_PlanDepartment>();
        private List<dt320_PlanUser> planUsers = new List<dt320_PlanUser>();
        private List<dt320_Report> reports = new List<dt320_Report>();
        private List<dt320_ReportFile> reportFiles = new List<dt320_ReportFile>();
        private List<dm_User> users = new List<dm_User>();
        private List<dm_Departments> departments = new List<dm_Departments>();
        private List<dm_JobTitle> jobTitles = new List<dm_JobTitle>();
        private List<dm_Attachment> attachments = new List<dm_Attachment>();

        public uc320_mainjihua()
        {
            InitializeComponent();
            btnAdd.ImageOptions.SvgImage = TPSvgimages.Add;
            btnReload.ImageOptions.SvgImage = TPSvgimages.Reload;
            helper = new RefreshHelper(gvData, "Id");
            btnAdd.ItemClick += btnAdd_ItemClick;
            btnReload.ItemClick += (s, e) => LoadData();
            Load += uc320_mainjihua_Load;
            gvData.MasterRowGetRelationCount += (s, e) => e.RelationCount = detailNames.Length;
            gvData.MasterRowGetRelationName += (s, e) => e.RelationName = detailNames[e.RelationIndex];
            gvData.MasterRowEmpty += (s, e) => e.IsEmpty = false;
            gvData.MasterRowGetChildList += gvData_MasterRowGetChildList;
            gcData.ViewRegistered += (s, e) =>
            {
                var detail = e.View as GridView;
                if (detail == null || detail == gvData) return;
                detail.DataSourceChanged += (sender, args) => FitDetailColumns(detail);
                FitDetailColumns(detail);
            };
            gvData.PopupMenuShowing += gvData_PopupMenuShowing;
            // Font riêng cho tiêu đề ba tab chi tiết của kế hoạch.
            gvData.DetailTabStyle += (s, e) =>
            {
                foreach (var appearance in new[] { e.Appearance.Header, e.Appearance.HeaderActive,
                    e.Appearance.HeaderHotTracked, e.Appearance.HeaderDisabled })
                {
                    appearance.Font = TPConfigs.fontUI14;
                    appearance.Options.UseFont = true;
                }
            };
            gvFiles.DoubleClick += gvFiles_DoubleClick;
            gvData.DoubleClick += (s, e) =>
            {
                var hit = gvData.CalcHitInfo(gcData.PointToClient(Control.MousePosition));
                if (!hit.InRowCell || !gvData.IsDataRow(hit.RowHandle) || hit.Column.FieldName != "PlanFileName") return;
                try
                {
                    int idPlan = Convert.ToInt32(gvData.GetRowCellValue(hit.RowHandle, "Id"));
                    var plan = dt320_PlanBUS.Instance.GetItemById(idPlan);
                    if (plan?.IdAdt != null) OpenAttachment(plan.IdAdt.Value);
                }
                catch (Exception ex) { MsgTP.MsgError("無法開啟檔案：" + ex.Message); }
            };
        }

        private void uc320_mainjihua_Load(object sender, EventArgs e)
        {
            if (DesignMode || LicenseManager.UsageMode == LicenseUsageMode.Designtime) return;
            gvData.ReadOnlyGridView();
            gvSupervising.ReadOnlyGridView();
            gvAccompanying.ReadOnlyGridView();
            gvFiles.ReadOnlyGridView();
            gvData.KeyDown += GridControlHelper.GridViewCopyCellData_KeyDown;
            gvData.OptionsDetail.AllowOnlyOneMasterRowExpanded = true;
            gcData.DataSource = sourcePlans;
            LoadData();
        }

        private void FitDetailColumns(GridView detail)
        {
            if (!gcData.IsHandleCreated || gcData.IsDisposed) return;
            // Đợi bảng chi tiết nhận dữ liệu rồi đo nội dung toàn bộ các dòng.
            gcData.BeginInvoke(new Action(() =>
            {
                if (gcData.IsDisposed || detail.GridControl != gcData) return;
                detail.OptionsView.ColumnAutoWidth = false;
                detail.OptionsView.BestFitMaxRowCount = -1;
                detail.OptionsView.BestFitMode = DevExpress.XtraGrid.Views.Grid.GridBestFitMode.Full;
                detail.BestFitColumns();
            }));
        }

        private void LoadData()
        {
            try
            {
                using (var handle = SplashScreenManager.ShowOverlayForm(gcData))
                {
                    helper.SaveViewInfo();
                    // Nạp một lần qua BUS, không truy vấn CSDL lặp lại khi chuyển tab chi tiết.
                    var plans = dt320_PlanBUS.Instance.GetList();
                    var items = dt320_AuditItemBUS.Instance.GetList().Concat(dt320_AuditItemBUS.Instance.GetListIsRemove()).ToList();
                    planDepartments = dt320_PlanDepartmentBUS.Instance.GetList();
                    planUsers = dt320_PlanUserBUS.Instance.GetList();
                    reports = dt320_ReportBUS.Instance.GetList();
                    reportFiles = dt320_ReportFileBUS.Instance.GetList();
                    users = dm_UserBUS.Instance.GetList();
                    departments = dm_DeptBUS.Instance.GetList();
                    jobTitles = dm_JobTitleBUS.Instance.GetList();
                    attachments = dm_AttachmentBUS.Instance.GetListByThread("320");

                    sourcePlans.DataSource = plans.OrderByDescending(p => p.AuditAt).Select(plan => new
                    {
                        plan.Id,
                        plan.AuditAt,
                        plan.DisplayName,
                        AuditItemName = items.FirstOrDefault(i => i.Id == plan.IdAuditItem)?.DisplayName ?? string.Empty,
                        CycleName = GetCycleName(plan.CycleType),
                        // File kế hoạch được liên kết riêng, không lấy từ file báo cáo.
                        plan.IdAdt,
                        PlanFileName = attachments.FirstOrDefault(a => a.Id == plan.IdAdt)?.ActualName ?? string.Empty
                    }).ToList();
                    helper.LoadViewInfo();
                }
            }
            catch (Exception ex)
            {
                XtraMessageBox.Show(this, "無法載入計劃資料：" + ex.Message, "稽核管理系統",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private static string GetCycleName(string cycle)
        {
            switch (cycle)
            {
                case "M": return "每月";
                case "H": return "每半年";
                case "Q": return "每季";
                case "Y": return "每年";
                default: return cycle;
            }
        }

        private void gvData_MasterRowGetChildList(object sender, MasterRowGetChildListEventArgs e)
        {
            var view = sender as GridView;
            int idPlan = Convert.ToInt32(view.GetRowCellValue(e.RowHandle, "Id"));
            var participatingDepartments = planDepartments.Where(d => d.IdPlan == idPlan).ToList();

            if (e.RelationIndex < 2)
            {
                // Nhóm 1/2 lấy từ đơn vị đã lưu trong kế hoạch, không gán cứng 7810/7820.
                // Left join giữ lại dòng tham gia ngay cả khi danh mục nhân sự đã thay đổi.
                byte type = (byte)(e.RelationIndex + 1);
                e.ChildList = (from dept in participatingDepartments
                               where dept.ParticipationType == type
                               join mapping in planUsers on dept.Id equals mapping.IdPlanDepartment
                               let user = users.FirstOrDefault(u => u.Id == mapping.IdUser)
                               let department = departments.FirstOrDefault(d => d.Id == dept.IdDept)
                               let job = jobTitles.FirstOrDefault(j => j.Id == (user == null ? null : user.JobCode))
                               select new
                               {
                                   DepartmentName = dept.IdDept + " " + department?.DisplayName,
                                   UserId = mapping.IdUser,
                                   UserName = user?.DisplayName ?? string.Empty,
                                   JobTitle = job?.DisplayName ?? string.Empty
                               }).ToList();
            }
            else
            {
                // Tập hợp toàn bộ file báo cáo của các đơn vị thuộc kế hoạch.
                // Người và thời gian tải lấy từ từng ReportFile, không lấy từ báo cáo cha.
                e.ChildList = (from dept in participatingDepartments
                               join report in reports on dept.Id equals report.IdPlanDepartment
                               join file in reportFiles on report.Id equals file.IdReport
                               let attachment = attachments.FirstOrDefault(a => a.Id == file.IdAdt)
                               let uploader = users.FirstOrDefault(u => u.Id == file.CreateBy)
                               select new
                               {
                                   file.IdAdt,
                                   FileName = attachment?.ActualName ?? string.Empty,
                                   UploadedByName = uploader?.DisplayName ?? file.CreateBy,
                                   UploadedAt = file.CreateAt
                               }).ToList();
            }
        }

        private void gvFiles_DoubleClick(object sender, EventArgs e)
        {
            var view = sender as GridView;
            if (view == null) return;
            var hit = view.CalcHitInfo(view.GridControl.PointToClient(Control.MousePosition));
            if (!hit.InRowCell || !view.IsDataRow(hit.RowHandle)) return;

            OpenAttachment(Convert.ToInt32(view.GetRowCellValue(hit.RowHandle, "IdAdt")));
        }

        private void OpenAttachment(int idAttachment)
        {
            try
            {
                var attachment = dm_AttachmentBUS.Instance.GetItemById(idAttachment);
                if (attachment == null) throw new FileNotFoundException("找不到檔案資料。");
                if (string.IsNullOrWhiteSpace(TPConfigs.FolderData))
                    throw new InvalidOperationException("尚未設定檔案儲存路徑。");
                string source = Path.Combine(TPConfigs.FolderData, "320", attachment.EncryptionName);
                if (!File.Exists(source)) throw new FileNotFoundException("找不到實體檔案：" + attachment.ActualName);

                // Như module 302: chép file về thư mục tạm với tên gốc rồi mở form xem chung.
                Directory.CreateDirectory(TPConfigs.TempFolderData);
                string destination = Path.Combine(TPConfigs.TempFolderData,
                    Guid.NewGuid().ToString("N") + "_" + Path.GetFileName(attachment.ActualName));
                File.Copy(source, destination, false);
                using (var form = new f00_VIewFile(destination))
                    form.ShowDialog(FindForm());
            }
            catch (Exception ex)
            {
                // Hộp thông báo chung của hệ thống dùng font Microsoft JhengHei UI 14pt.
                MsgTP.MsgError("無法開啟檔案：" + ex.Message);
            }
        }

        private void gvData_PopupMenuShowing(object sender, PopupMenuShowingEventArgs e)
        {
            if (!e.HitInfo.InDataRow || !e.HitInfo.InRowCell || e.Menu == null) return;
            var view = (GridView)sender;
            view.FocusedRowHandle = e.HitInfo.RowHandle;
            // Chụp Id của dòng bấm chuột phải để upload đúng kế hoạch.
            int idPlan = Convert.ToInt32(view.GetRowCellValue(e.HitInfo.RowHandle, "Id"));
            var item = new DXMenuItem("上傳檔案", (s, args) => UploadFiles(idPlan),
                TPSvgimages.UploadFile, DXMenuItemPriority.Normal);
            item.ImageOptions.SvgImageSize = new System.Drawing.Size(24, 24);
            item.Appearance.Font = TPConfigs.fontUI14;
            item.Appearance.Options.UseFont = true;
            item.AppearanceHovered.Font = TPConfigs.fontUI14;
            item.AppearanceHovered.Options.UseFont = true;
            item.AppearanceHovered.ForeColor = System.Drawing.Color.Blue;
            e.Menu.Items.Add(item);
            // Chỉ thêm mục menu; chức năng đóng kế hoạch sẽ thực hiện khi có yêu cầu tiếp theo.
            var closeItem = new DXMenuItem("結案", null, TPSvgimages.Confirm, DXMenuItemPriority.Normal);
            closeItem.ImageOptions.SvgImageSize = new System.Drawing.Size(24, 24);
            closeItem.Appearance.Font = TPConfigs.fontUI14;
            closeItem.Appearance.Options.UseFont = true;
            closeItem.AppearanceHovered.Font = TPConfigs.fontUI14;
            closeItem.AppearanceHovered.Options.UseFont = true;
            closeItem.AppearanceHovered.ForeColor = System.Drawing.Color.Blue;
            e.Menu.Items.Add(closeItem);
        }

        private void UploadFiles(int idPlan)
        {
            if (TPConfigs.LoginUser == null) return;
            try
            {
                // Chỉ lấy đơn vị của người đăng nhập trong kế hoạch, không chọn đơn vị khác.
                var choices = dt320_PlanDepartmentBUS.Instance.GetListByPlan(idPlan)
                    .Where(d => d.IdDept == TPConfigs.LoginUser.IdDepartment &&
                        (d.ParticipationType == 1 || d.ParticipationType == 2))
                    .GroupBy(d => d.ParticipationType).Select(g => g.First()).ToList();
                if (choices.Count == 0)
                {
                    XtraMessageBox.Show(this, "您的單位未參與此計劃，無法上傳檔案。", "稽核管理系統",
                        MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }

                int idDepartment = choices[0].Id;
                if (choices.Count > 1)
                {
                    // Đơn vị nằm trong cả hai nhóm thì người tải chọn nhóm của báo cáo.
                    using (var editor = new LookUpEdit())
                    {
                        editor.Properties.DataSource = choices.Select(d => new
                        {
                            d.Id,
                            Name = d.ParticipationType == 1 ? "督導單位" : "陪集合"
                        }).ToList();
                        editor.Properties.ValueMember = "Id";
                        editor.Properties.DisplayMember = "Name";
                        editor.Properties.Columns.Add(new DevExpress.XtraEditors.Controls.LookUpColumnInfo("Name", "組別"));
                        editor.Properties.TextEditStyle = DevExpress.XtraEditors.Controls.TextEditStyles.DisableTextEditor;
                        var selected = XtraInputBox.Show(new XtraInputBoxArgs
                        {
                            Caption = "上傳檔案",
                            Prompt = "請選擇報告所屬組別",
                            Editor = editor,
                            DefaultResponse = idDepartment
                        });
                        if (selected == null) return;
                        idDepartment = Convert.ToInt32(selected);
                    }
                }

                using (var dialog = new OpenFileDialog { Filter = TPConfigs.FilterFile, Multiselect = true })
                {
                    if (dialog.ShowDialog(FindForm()) != DialogResult.OK) return;
                    if (string.IsNullOrWhiteSpace(TPConfigs.FolderData))
                        throw new InvalidOperationException("尚未設定檔案儲存路徑。");

                    using (var handle = SplashScreenManager.ShowOverlayForm(gcData))
                    {
                        // Theo module 302: tên gốc trong dm_Attachment, file vật lý dùng tên mã hóa.
                        string folder = Path.Combine(TPConfigs.FolderData, "320");
                        Directory.CreateDirectory(folder);
                        foreach (string file in dialog.FileNames)
                        {
                            var attachment = new dm_Attachment
                            {
                                Thread = "320",
                                ActualName = Path.GetFileName(file),
                                EncryptionName = EncryptionHelper.EncryptionFileName(file)
                            };
                            string destination = Path.Combine(folder, attachment.EncryptionName);
                            File.Copy(file, destination, false);
                            // Ghi tài khoản đăng nhập và thời gian riêng cho từng file; không nhập tay.
                            if (!dt320_ReportBUS.Instance.AddUploadedFile(idDepartment, attachment, TPConfigs.LoginUser.Id))
                            {
                                File.Delete(destination);
                                throw new InvalidOperationException("無法儲存檔案資料：" + attachment.ActualName);
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                XtraMessageBox.Show(this, "上傳失敗：" + ex.Message, "稽核管理系統",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                // Cập nhật tab 檔案, kể cả khi một file sau đó bị lỗi trong lần chọn nhiều file.
                LoadData();
            }
        }

        private void btnAdd_ItemClick(object sender, DevExpress.XtraBars.ItemClickEventArgs e)
        {
            using (var form = new f320_Add())
            {
                if (form.ShowDialog(this.FindForm()) == DialogResult.OK) LoadData();
            }
        }
    }
}
