using BusinessLayer;
using DataAccessLayer;
using DevExpress.Utils.Menu;
using DevExpress.Utils.Svg;
using DevExpress.XtraEditors;
using DevExpress.XtraGrid.Views.Grid;
using DevExpress.XtraSplashScreen;
using KnowledgeSystem.Helpers;
using KnowledgeSystem.Views._03_DepartmentManage._07_Quiz;
using Newtonsoft.Json;
using Scriban;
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

namespace KnowledgeSystem.Views._03_DepartmentManage._12_WireRodEmployeeEval
{
    public partial class uc312_ExamMgmt : DevExpress.XtraEditors.XtraUserControl
    {
        public uc312_ExamMgmt()
        {
            InitializeComponent();
            InitializeIcon();
            InitializeMenuItems();
            btnExportExcel.ItemClick += ExportResults_Click;

            helper = new RefreshHelper(gvData, "Id");

            Font fontUI12 = new Font("Microsoft JhengHei UI", 12F, FontStyle.Regular, GraphicsUnit.Point, 0);
            DevExpress.Utils.AppearanceObject.DefaultMenuFont = fontUI12;
        }

        RefreshHelper helper;
        private void ExportResults_Click(object sender, DevExpress.XtraBars.ItemClickEventArgs e)
        {
            using (var period = new f312_ExportPeriod())
            {
                if (period.ShowDialog(FindForm()) != DialogResult.OK) return;
                using (var save = new SaveFileDialog { Filter = "Excel (*.xlsx)|*.xlsx", FileName = "312_" + period.FromMonth.ToString("yyyyMM") + "_" + period.ToMonth.ToString("yyyyMM") + ".xlsx" })
                {
                    if (save.ShowDialog(FindForm()) != DialogResult.OK) return;
                    try
                    {
                        using (SplashScreenManager.ShowOverlayForm(gcData))
                        {
                            var data = dt312_ResultExportBUS.GetData(TPConfigs.LoginUser.Id, period.FromMonth, period.ToMonth);
                            Exam312ResultExcel.Export(Path.Combine(TPConfigs.ResourcesPath, "312", "312_Diem_ThiLai.xlsx"), save.FileName, data);
                        }
                        System.Diagnostics.Process.Start(save.FileName);
                    }
                    catch (InvalidOperationException ex) { MsgTP.MsgError(ex.Message); }
                    catch (Exception ex) { MsgTP.MsgError(Exam312Ui.ErrorText(ex)); }
                }
            }
        }
        BindingSource sourceBases = new BindingSource();

        List<dm_User> users = new List<dm_User>();
        List<dm_JobTitle> jobs;

        List<dt312_ExamMgmt> examMgmt;
        List<dt312_ExamUser> examUsers;

        DXMenuItem itemViewInfo;
        DXMenuItem itemGrade;
        DXMenuItem itemStartExam;
        DXMenuItem itemFinishExam;
        DXMenuItem itemExportExam;
        DXMenuItem itemExportStatistical;

        private void InitializeMenuItems()
        {
            itemViewInfo = CreateMenuItem("查看詳情", ItemViewInfo_Click, TPSvgimages.View);
            itemGrade = CreateMenuItem("進行評分", (s, e) => {
                try
                {
                    var view = gcData.FocusedView as GridView;
                    if (view == null || view.FocusedRowHandle < 0) return;
                    int id = Convert.ToInt32(view.GetRowCellValue(view.FocusedRowHandle, gColEmpId));
                    using (var form = new f312_ExamReview(id, true))
                        if (form.ShowDialog(FindForm()) == DialogResult.OK) LoadData();
                }
                catch (Exception ex) { MsgTP.MsgError(Exam312Ui.ErrorText(ex)); }
            }, TPSvgimages.Edit);
            //itemStartExam = CreateMenuItem("開始考試", ItemStartExam_Click, TPSvgimages.Start);
            //itemFinishExam = CreateMenuItem("完成考試", ItemFinishExam_Click, TPSvgimages.Finish);
            //itemExportExam = CreateMenuItem("導出結果", ItemExportExam_Click, TPSvgimages.Print);
            //itemExportStatistical = CreateMenuItem("導出匯總表", ItemExportStatistical_Click, TPSvgimages.Excel);
        }

        private void ItemViewInfo_Click(object sender, EventArgs e)
        {
            GridView activeView = gcData.FocusedView as GridView;
            if (activeView == null) return;
            if (activeView.FocusedRowHandle < 0) return;
            int idEmp = Convert.ToInt32(activeView.GetRowCellValue(activeView.FocusedRowHandle, gColEmpId));

            var examData = dt312_ExamUserBUS.Instance.GetItemById(idEmp);
            var userData = users.First(r => r.Id == examData.UserId);

            if (string.IsNullOrEmpty(examData.ExamData)) return;

            List<f312_DoExam.ExamResult> examResults = JsonConvert.DeserializeObject<List<f312_DoExam.ExamResult>>(examData.ExamData);

            using (var form = new f312_ExamReview(examResults, examData.Score, false)) form.ShowDialog(FindForm());
        }

        DXMenuItem CreateMenuItem(string caption, EventHandler clickEvent, SvgImage svgImage)
        {
            var menuItem = new DXMenuItem(caption, clickEvent, svgImage, DXMenuItemPriority.Normal);
            SetMenuItemProperties(menuItem);
            return menuItem;
        }

        void SetMenuItemProperties(DXMenuItem menuItem)
        {
            menuItem.ImageOptions.SvgImageSize = new System.Drawing.Size(24, 24);
            menuItem.AppearanceHovered.ForeColor = Color.Blue;
        }

        private void InitializeIcon()
        {
            btnAdd.ImageOptions.SvgImage = TPSvgimages.Add;
            btnReload.ImageOptions.SvgImage = TPSvgimages.Reload;
            btnExportExcel.ImageOptions.SvgImage = TPSvgimages.Excel;
        }

        private void CreateRuleGV()
        {
            //gvData.FormatRules.AddExpressionRule(gColStatus, new DevExpress.Utils.AppearanceDefault() { BackColor = Color.Red, BackColor2 = Color.White }, $"IsNullOrEmpty([FinishTime])");
            //gvData.FormatRules.AddExpressionRule(gColStatus, new DevExpress.Utils.AppearanceDefault() { BackColor = Color.LightGreen, BackColor2 = Color.White }, $"IsNullOrEmpty([StartTime])");
        }

        private void LoadData()
        {
            using (var handle = SplashScreenManager.ShowOverlayForm(gcData))
            {
                helper.SaveViewInfo();

                users = dm_UserBUS.Instance.GetList();
                examMgmt = dt312_ExamMgmtBUS.Instance.GetList();
                examUsers = dt312_ExamUserBUS.Instance.GetList().Select(r => new dt312_ExamUser()
                {
                    Id = r.Id,
                    ExamId = r.ExamId,
                    SubmitAt = r.SubmitAt,
                    Score = r.Score,
                    IsPass = r.IsPass,
                    ExamData = null,
                    UserId = $"{r.UserId} {users.FirstOrDefault(x => x.Id == r.UserId)?.DisplayName}"
                }).ToList();

                sourceBases.DataSource = examMgmt;
                helper.LoadViewInfo();

                gvData.BestFitColumns();
            }
        }

        private void uc312_ExamMgmt_Load(object sender, EventArgs e)
        {
            gvData.ReadOnlyGridView();
            gvData.KeyDown += GridControlHelper.GridViewCopyCellData_KeyDown;
            gvData.OptionsDetail.AllowOnlyOneMasterRowExpanded = true;

            gvEmp.ReadOnlyGridView();
            gvEmp.KeyDown += GridControlHelper.GridViewCopyCellData_KeyDown;
            gvEmp.OptionsDetail.AllowOnlyOneMasterRowExpanded = true;

            LoadData();
            CreateRuleGV();
            gcData.DataSource = sourceBases;

            gvData.BestFitColumns();

            gcData.ForceInitialize();
            //gvData.CustomUnboundColumnData += gvData_CustomUnboundColumnData;
        }

        private void gvData_MasterRowGetChildList(object sender, MasterRowGetChildListEventArgs e)
        {
            GridView view = sender as GridView;
            int idBase = (int)view.GetRowCellValue(e.RowHandle, gColId);
            e.ChildList = examUsers.Where(r => r.ExamId == idBase).ToList();
        }

        private void gvData_MasterRowEmpty(object sender, MasterRowEmptyEventArgs e)
        {
            GridView view = sender as GridView;
            if (view == null) return;
            int idBase = Convert.ToInt32(view.GetRowCellValue(e.RowHandle, gColId));
            e.IsEmpty = !examUsers.Any(r => r.ExamId == idBase);
        }

        private void gvData_MasterRowGetRelationCount(object sender, MasterRowGetRelationCountEventArgs e)
        {
            e.RelationCount = 1;
        }

        private void gvData_MasterRowGetRelationName(object sender, MasterRowGetRelationNameEventArgs e)
        {
            e.RelationName = "emp";
        }

        private void gvData_MasterRowExpanded(object sender, CustomMasterRowEventArgs e)
        {
            GridView masterView = sender as GridView;
            int visibleDetailRelationIndex = masterView.GetVisibleDetailRelationIndex(e.RowHandle);
            GridView detailView = masterView.GetDetailView(e.RowHandle, visibleDetailRelationIndex) as GridView;

            detailView.BestFitColumns();
        }

        private void btnReload_ItemClick(object sender, DevExpress.XtraBars.ItemClickEventArgs e)
        {
            LoadData();
        }

        private void gvEmp_PopupMenuShowing(object sender, PopupMenuShowingEventArgs e)
        {
            if (e.HitInfo.InRowCell && e.HitInfo.InDataRow)
            {
                try
                {
                    var view = sender as GridView;
                    if (view == null) return;
                    view.FocusedRowHandle = e.HitInfo.RowHandle;
                    int id = Convert.ToInt32(view.GetRowCellValue(e.HitInfo.RowHandle, gColEmpId));
                    var attempt = dt312_ExamUserBUS.Instance.GetItemById(id);
                    if (attempt == null || !attempt.SubmitAt.HasValue || string.IsNullOrWhiteSpace(attempt.ExamData)) return;
                    if (dt312_ExamScoring.IsGradingComplete(attempt.ExamData))
                        e.Menu.Items.Add(itemViewInfo);
                    else if (dt312_ExamUserBUS.Instance.CanGrade(TPConfigs.LoginUser.Id))
                        e.Menu.Items.Add(itemGrade);
                }
                catch (Exception ex) { MsgTP.MsgError(Exam312Ui.ErrorText(ex)); }
            }
        }
    }
}
