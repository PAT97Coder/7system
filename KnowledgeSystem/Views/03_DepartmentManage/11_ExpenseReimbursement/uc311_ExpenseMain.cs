using BusinessLayer;
using DataAccessLayer;
using DevExpress.CodeParser.VB;
using DevExpress.Utils;
using DevExpress.Utils.Menu;
using DevExpress.Utils.Svg;
using DevExpress.XtraEditors;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Columns;
using DevExpress.XtraGrid.Views.Grid;
using DevExpress.XtraGrid.Views.Grid.ViewInfo;
using DevExpress.XtraGrid.Views.Items.ViewInfo;
using DevExpress.XtraLayout.Customization;
using DevExpress.XtraPrinting.Native;
using DevExpress.XtraReports.Native.ExpressionEditor;
using DevExpress.XtraSplashScreen;
using DevExpress.XtraTreeList;
using DevExpress.XtraTreeList.Columns;
using DevExpress.XtraTreeList.Data;
using DevExpress.XtraTreeList.Nodes;
using DevExpress.XtraTreeList.StyleFormatConditions;
using ExcelDataReader;
using KAutoHelper;
using KnowledgeSystem.Helpers;
using KnowledgeSystem.Views._00_Generals;
using KnowledgeSystem.Views._02_StandardsAndTechs._05_IATF16949;
using MiniSoftware;
using Newtonsoft.Json.Linq;
using OfficeOpenXml;
using OfficeOpenXml.Drawing.Chart;
using OfficeOpenXml.Style;
using Spire.Pdf;
using Spire.Pdf.Graphics;
using Spire.Presentation;
using System;
using System.Collections.Generic;
using System.Data;
using System.Diagnostics;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Net.Mail;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Xml.Linq;
using static DevExpress.XtraEditors.Mask.MaskSettings;
using static KnowledgeSystem.Views._03_DepartmentManage._11_ExpenseReimbursement.f311_AutoERP;
using static System.Windows.Forms.VisualStyles.VisualStyleElement;
using GridView = DevExpress.XtraGrid.Views.Grid.GridView;
using Path = System.IO.Path;

namespace KnowledgeSystem.Views._03_DepartmentManage._11_ExpenseReimbursement
{
    public partial class uc311_ExpenseMain : XtraUserControl
    {
        private static readonly string URL = "https://www.meinvoice.vn/tra-cuu/GetInvoiceDataByTransactionID";
        private static readonly string URL_INVOICE_PDF = "https://www.meinvoice.vn/tra-cuu/DownloadHandler.ashx?Type=pdf&Viewer=1&ext=XZ28Q9E6&Code=";
        private const string InvoiceAttachmentThread = "311";
        private const string FuelPhotoAttachmentThread = "311_FUEL_PHOTO";
        private const string PdfLatinFontName = "Times New Roman";

        private sealed class FuelPhotoReportRow
        {
            public string DeptDisplay { get; set; }
            public string DepartmentCode { get; set; }
            public int? OdometerReading { get; set; }
            public string LicensePlate { get; set; }
            public string VehicleTypeDisplay { get; set; }
            public string FuelTypeDisplay { get; set; }
            public DateTime IssueDate { get; set; }
            public decimal Quantity { get; set; }
            public int? FuelPhotoAttId { get; set; }
        }

        private sealed class FuelUsageStatisticRow
        {
            public string FuelCategory { get; set; }
            public int Year { get; set; }
            public int Month { get; set; }
            public decimal Amount { get; set; }
            public decimal Quantity { get; set; }
        }

        private sealed class FpgFuelImportRow
        {
            public int ExcelRow { get; set; }
            public string DocId { get; set; }
            public DateTime? FuelDate { get; set; }
            public string LicensePlate { get; set; }
            public string FuelFilledBy { get; set; }
            public int? OdometerReading { get; set; }
            public string InvoiceDisplay { get; set; }
            public string Status { get; set; }
            public bool CanUpdate { get; set; }
            public dt311_Invoice MatchedInvoice { get; set; }
        }

        public uc311_ExpenseMain()
        {
            InitializeComponent();
            TraditionalGridLocalizer.Install();
            InitializeMenuItems();


            helper = new RefreshHelper(gvData, "Id");
            DevExpress.Utils.AppearanceObject.DefaultMenuFont = new System.Drawing.Font("Microsoft JhengHei UI", 12F, FontStyle.Regular, GraphicsUnit.Point, 0);
        }

        RefreshHelper helper;
        List<dt311_Invoice> invoiceDatas;
        BindingSource sourceData = new BindingSource();
        List<dm_Group> groups;
        List<dm_Departments> depts;
        List<dm_User> users;
        List<dt311_SellerBuyer> sellerBuyers;
        private static string idDept2Word = TPConfigs.idDept2word;
        private bool canDeleteInvoices;

        DXMenuItem itemERP01;
        DXMenuItem itemERP02;
        DXMenuItem itemERP03;
        DXMenuItem itemERP04;
        DXMenuItem itemERP05;
        DXMenuItem itemUpdateAddFuel;
        DXMenuItem itemViewFile;
        DXMenuItem itemAddFile;
        DXMenuItem itemViewFuelPhoto;
        DXMenuItem itemAddFuelPhoto;
        DXMenuItem itemDeleteInvoice;

        DXMenuItem CreateMenuItem(string caption, EventHandler clickEvent, SvgImage svgImage)
        {
            var menuItem = new DXMenuItem(caption, clickEvent, svgImage, DXMenuItemPriority.Normal);
            SetMenuItemProperties(menuItem);
            return menuItem;
        }

        void SetMenuItemProperties(DXMenuItem menuItem)
        {
            menuItem.ImageOptions.SvgImageSize = new Size(24, 24);
            menuItem.AppearanceHovered.ForeColor = System.Drawing.Color.Blue;
        }

        private void InitializeMenuItems()
        {
            itemERP01 = CreateMenuItem("ERP：一般費用發票輸入", ItemERP01_Click, TPSvgimages.Num1);
            itemERP02 = CreateMenuItem("ERP：車輛稅費繳納管理", ItemERP02_Click, TPSvgimages.Num2);
            itemERP03 = CreateMenuItem("ERP：一般費用報銷輸入", ItemERP03_Click, TPSvgimages.Num3);
            itemERP04 = CreateMenuItem("ERP：外包發票資料輸入", ItemERP04_Click, TPSvgimages.Num4);
            itemERP04.BeginGroup = true;
            itemERP05 = CreateMenuItem("ERP：外包費用報銷資料輸入", ItemERP05_Click, TPSvgimages.Num5);
            itemUpdateAddFuel = CreateMenuItem("車輛：加油資料", ItemUpdateAddFuel_Click, TPSvgimages.UpLevel);

            itemAddFile = CreateMenuItem("上傳發票PDF", ItemAddFile_Click, TPSvgimages.UploadFile);
            itemViewFile = CreateMenuItem("查看發票PDF", ItemViewFile_Click, TPSvgimages.View);
            itemAddFuelPhoto = CreateMenuItem("上傳加油照片", ItemAddFuelPhoto_Click, TPSvgimages.UploadFile);
            itemViewFuelPhoto = CreateMenuItem("查看加油照片", ItemViewFuelPhoto_Click, TPSvgimages.View);
            itemDeleteInvoice = CreateMenuItem("刪除發票", ItemDeleteInvoice_Click, TPSvgimages.Remove);
            itemDeleteInvoice.BeginGroup = true;
        }

        private void ItemDeleteInvoice_Click(object sender, EventArgs e)
        {
            if (!canDeleteInvoices)
                return;

            var invoice = GetFocusedInvoice();
            if (invoice == null)
            {
                MsgTP.MsgError("找不到發票，請重新載入清單。");
                return;
            }

            string invoiceNumber = System.Net.WebUtility.HtmlEncode(invoice.InvoiceNumber ?? invoice.TransactionID);
            string confirmation;
            using (var editor = new TextEdit { Font = new Font("Microsoft JhengHei UI", 14.25F) })
            {
                confirmation = XtraInputBox.Show(new XtraInputBoxArgs
                {
                    Caption = "刪除發票",
                    AllowHtmlText = DefaultBoolean.True,
                    Prompt = $"<font='Microsoft JhengHei UI' size=14>請輸入您的工號，以刪除發票 {invoiceNumber} 及其明細。</font>",
                    DefaultButtonIndex = 0,
                    Editor = editor,
                    DefaultResponse = ""
                }) as string;
            }

            if (confirmation == null)
                return;

            int visibleIndex = gvData.GetVisibleIndex(gvData.FocusedRowHandle);
            if (!dt311_InvoiceBUS.Instance.DeleteInvoice(invoice.TransactionID, TPConfigs.LoginUser?.Id, confirmation, out string message))
            {
                MsgTP.MsgError(message);
                return;
            }

            LoadData();
            int nextRow = gvData.GetVisibleRowHandle(visibleIndex);
            if (nextRow == GridControl.InvalidRowHandle && visibleIndex > 0)
                nextRow = gvData.GetVisibleRowHandle(visibleIndex - 1);
            if (gvData.IsDataRow(nextRow))
                gvData.FocusedRowHandle = nextRow;

            MsgTP.MsgShowInfomation(message);
        }

        private void ItemViewFile_Click(object sender, EventArgs e)
        {
            OpenAttachmentFromGrid(gColAttId, "未上傳發票PDF。");
        }

        private void ItemViewFuelPhoto_Click(object sender, EventArgs e)
        {
            OpenAttachmentFromGrid(gColFuelPhotoAttId, "未上傳加油照片。");
        }

        private void ItemAddFile_Click(object sender, EventArgs e)
        {
            UploadAttachmentForFocusedInvoice(
                "PDF 檔案 (*.pdf)|*.pdf",
                InvoiceAttachmentThread,
                invoice => invoice.AttId,
                (invoice, attachmentId) => invoice.AttId = attachmentId,
                "已上傳發票PDF。");
        }

        private void ItemAddFuelPhoto_Click(object sender, EventArgs e)
        {
            UploadAttachmentForFocusedInvoice(
                "圖片檔案 (*.jpg;*.jpeg;*.png)|*.jpg;*.jpeg;*.png",
                FuelPhotoAttachmentThread,
                invoice => invoice.FuelPhotoAttId,
                (invoice, attachmentId) => invoice.FuelPhotoAttId = attachmentId,
                "已上傳加油照片。");
        }

        private void OpenAttachmentFromGrid(GridColumn attachmentColumn, string emptyMessage)
        {
            int attachmentId = GetFocusedIntValue(attachmentColumn);
            if (attachmentId <= 0)
            {
                XtraMessageBox.Show(emptyMessage, "提示", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            OpenAttachment(attachmentId);
        }

        private void OpenAttachment(int attachmentId)
        {
            var attachment = dm_AttachmentBUS.Instance.GetItemById(attachmentId);
            if (attachment == null)
            {
                XtraMessageBox.Show("找不到附件資料。", "錯誤", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            string sourcePath = BuildAttachmentPath(attachment);
            if (!File.Exists(sourcePath))
            {
                XtraMessageBox.Show("找不到附件檔案。", "錯誤", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            if (!Directory.Exists(TPConfigs.TempFolderData))
            {
                Directory.CreateDirectory(TPConfigs.TempFolderData);
            }

            string safeFileName = Regex.Replace(attachment.ActualName ?? "file", @"[\\/:*?""<>|]", "");
            string destPath = Path.Combine(
                TPConfigs.TempFolderData,
                $"{safeFileName}_{DateTime.Now:yyyyMMddHHmmss}{Path.GetExtension(attachment.ActualName)}");

            File.Copy(sourcePath, destPath, true);

            var mainForm = f00_ViewMultiFile.Instance;
            if (!mainForm.Visible)
            {
                mainForm.Show();
            }

            mainForm.OpenFormInDocumentManager(destPath);
        }

        private void UploadAttachmentForFocusedInvoice(
            string dialogFilter,
            string attachmentThread,
            Func<dt311_Invoice, int?> getAttachmentId,
            Action<dt311_Invoice, int?> setAttachmentId,
            string successMessage)
        {
            dt311_Invoice invoice = GetFocusedInvoice();
            if (invoice == null)
            {
                XtraMessageBox.Show("找不到選取的發票資料。", "錯誤", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            using (var openFileDialog = new OpenFileDialog { Filter = dialogFilter })
            {
                if (openFileDialog.ShowDialog() != DialogResult.OK)
                {
                    return;
                }

                string sourceFilePath = openFileDialog.FileName;
                string actualName = Path.GetFileName(sourceFilePath);
                string encryptionName = EncryptionHelper.EncryptionFileName(actualName);
                string destPath = Path.Combine(TPConfigs.Folder311, encryptionName);

                DirectoryInfo parentDir = Directory.GetParent(destPath);
                if (parentDir != null && !Directory.Exists(parentDir.FullName))
                {
                    Directory.CreateDirectory(parentDir.FullName);
                }

                File.Copy(sourceFilePath, destPath, true);

                var attachment = new dm_Attachment
                {
                    Thread = attachmentThread,
                    EncryptionName = encryptionName,
                    ActualName = actualName
                };

                int newAttachmentId = dm_AttachmentBUS.Instance.Add(attachment);
                if (newAttachmentId <= 0)
                {
                    if (File.Exists(destPath))
                    {
                        File.Delete(destPath);
                    }

                    XtraMessageBox.Show("附件上傳失敗。", "錯誤", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return;
                }

                int? oldAttachmentId = getAttachmentId(invoice);
                setAttachmentId(invoice, newAttachmentId);
                string invoiceId = dt311_InvoiceBUS.Instance.UpdateExisting(invoice);
                if (string.IsNullOrWhiteSpace(invoiceId))
                {
                    RemoveAttachment(newAttachmentId);
                    XtraMessageBox.Show("發票附件關聯失敗。", "錯誤", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return;
                }

                if (oldAttachmentId.HasValue && oldAttachmentId.Value > 0 && oldAttachmentId.Value != newAttachmentId)
                {
                    RemoveAttachment(oldAttachmentId.Value);
                }

                LoadData();
                XtraMessageBox.Show(successMessage, "成功", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
        }

        private void RemoveAttachment(int attachmentId)
        {
            var attachment = dm_AttachmentBUS.Instance.GetItemById(attachmentId);
            if (attachment == null)
            {
                return;
            }

            string sourcePath = BuildAttachmentPath(attachment);
            if (File.Exists(sourcePath))
            {
                File.Delete(sourcePath);
            }

            dm_AttachmentBUS.Instance.RemoveById(attachmentId);
        }

        private string BuildAttachmentPath(dm_Attachment attachment)
        {
            return Path.Combine(TPConfigs.Folder311, attachment.EncryptionName);
        }

        private dt311_Invoice GetFocusedInvoice()
        {
            GridView view = gvData;
            string invoiceId = view.GetRowCellValue(view.FocusedRowHandle, gColId)?.ToString();
            return string.IsNullOrWhiteSpace(invoiceId)
                ? null
                : dt311_InvoiceBUS.Instance.GetItemById(invoiceId);
        }

        private int GetFocusedIntValue(GridColumn column)
        {
            object value = gvData.GetRowCellValue(gvData.FocusedRowHandle, column);
            return value == null || value == DBNull.Value ? -1 : Convert.ToInt32(value);
        }

        private void ItemUpdateAddFuel_Click(object sender, EventArgs e)
        {
            GridView view = gvData;
            //string typeOfSeller = view.GetRowCellValue(view.FocusedRowHandle, "seller.Type")?.ToString();
            string idBase = view.GetRowCellValue(view.FocusedRowHandle, "data.TransactionID")?.ToString();

            //if (typeOfSeller != "xang_dau")
            //    return;

            using (f311_AddFuel_Info fuel_Info = new f311_AddFuel_Info(idBase))
            {
                fuel_Info.ShowDialog();
            }

            LoadData();
        }

        private void btnImportFpgFuel_ItemClick(object sender, DevExpress.XtraBars.ItemClickEventArgs e)
        {
            if (!dt311_InvoiceBUS.Instance.CanImportFpgFuel(TPConfigs.LoginUser?.Id))
            {
                btnImportFpgFuel.Visibility = DevExpress.XtraBars.BarItemVisibility.Never;
                XtraMessageBox.Show("您沒有匯入加油資料的權限。", "提示", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            using (var dialog = new OpenFileDialog())
            {
                dialog.Title = "選擇 FPG 加油資料檔案";
                dialog.Filter = "Excel 檔案 (*.xls;*.xlsx)|*.xls;*.xlsx";
                dialog.Multiselect = false;

                if (dialog.ShowDialog() != DialogResult.OK)
                    return;

                try
                {
                    List<FpgFuelImportRow> rows;
                    using (var handle = SplashScreenManager.ShowOverlayForm(this))
                    {
                        rows = BuildFpgFuelImportRows(dialog.FileName);
                    }

                    if (rows.Count == 0)
                    {
                        XtraMessageBox.Show(
                            "檔案中沒有「加油」資料。",
                            "FPG 加油資料",
                            MessageBoxButtons.OK,
                            MessageBoxIcon.Information);
                        return;
                    }

                    if (ShowFpgFuelImportPreview(rows) != DialogResult.OK)
                        return;

                    var updates = rows
                        .Where(row => row.CanUpdate && row.MatchedInvoice != null)
                        .Select(row => new dt311_Invoice
                        {
                            TransactionID = row.MatchedInvoice.TransactionID,
                            LicensePlate = row.LicensePlate,
                            OdometerReading = row.OdometerReading,
                            FuelFilledBy = row.FuelFilledBy
                        })
                        .ToList();

                    string message;
                    if (!dt311_InvoiceBUS.Instance.UpdateFuelInfoBatch(TPConfigs.LoginUser?.Id, updates, out message))
                    {
                        XtraMessageBox.Show(message, "更新失敗", MessageBoxButtons.OK, MessageBoxIcon.Error);
                        return;
                    }

                    LoadData();
                    XtraMessageBox.Show(
                        string.Format("已更新 {0} 筆；略過 {1} 筆。", updates.Count, rows.Count - updates.Count),
                        "完成",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Information);
                }
                catch (Exception ex)
                {
                    XtraMessageBox.Show(
                        "無法匯入 FPG 檔案：\n" + ex.Message,
                        "匯入失敗",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Error);
                }
            }
        }

        private List<FpgFuelImportRow> BuildFpgFuelImportRows(string filePath)
        {
            DataTable table = ReadFpgWorksheet(filePath);
            DataColumn vehicleColumn = FindFpgColumn(table, "車輛", "車牌");
            DataColumn borrowerColumn = FindFpgColumn(table, "借用人", "使用人");
            DataColumn departmentColumn = FindFpgColumn(table, "部門廠處", "部門", "部門代碼");
            DataColumn purposeColumn = FindFpgColumn(table, "借用目的", "目的");
            DataColumn odometerColumn = FindFpgColumn(table, "結程哩程", "結束哩程", "結束里程");
            DataColumn dateColumn = FindFpgColumn(table, "結程時間", "結束時間", "起始時間");
            DataColumn docIdColumn = FindFpgColumn(table, false, "DocId", "DocID");

            var vehicles = dt311_VehicleManagementBUS.Instance.GetList();
            var activeUsers = dm_UserBUS.Instance.GetList()
                .Where(user => user.Status == 0)
                .ToDictionary(user => user.Id, StringComparer.OrdinalIgnoreCase);
            var fuelSellerTaxes = new HashSet<string>(
                dt311_SellerBuyerBUS.Instance.GetList()
                    .Where(item => string.Equals(item.Type, "xang_dau", StringComparison.OrdinalIgnoreCase))
                    .Select(item => item.Tax)
                    .Where(tax => !string.IsNullOrWhiteSpace(tax)),
                StringComparer.OrdinalIgnoreCase);
            var scopedInvoices = dt311_InvoiceBUS.Instance.GetListByStartDeptId(idDept2Word)
                .Where(invoice => !string.IsNullOrWhiteSpace(invoice.SellerTax)
                    && fuelSellerTaxes.Contains(invoice.SellerTax))
                .ToList();

            var vehicleGroups = vehicles
                .Where(vehicle => !string.IsNullOrWhiteSpace(vehicle.LicensePlate))
                .GroupBy(vehicle => NormalizeLicensePlate(vehicle.LicensePlate), StringComparer.OrdinalIgnoreCase)
                .ToDictionary(group => group.Key, group => group.ToList(), StringComparer.OrdinalIgnoreCase);

            var result = new List<FpgFuelImportRow>();
            for (int index = 0; index < table.Rows.Count; index++)
            {
                DataRow dataRow = table.Rows[index];
                string purpose = GetFpgCellText(dataRow, purposeColumn);
                if (purpose.IndexOf("加油", StringComparison.OrdinalIgnoreCase) < 0)
                    continue;

                var row = new FpgFuelImportRow
                {
                    ExcelRow = index + 2,
                    DocId = GetFpgCellText(dataRow, docIdColumn),
                    FuelDate = ParseFpgDate(dataRow[dateColumn]),
                    OdometerReading = ParseFpgOdometer(dataRow[odometerColumn]),
                    FuelFilledBy = ExtractFpgUserId(GetFpgCellText(dataRow, borrowerColumn)),
                    LicensePlate = GetFpgCellText(dataRow, vehicleColumn)
                };

                string normalizedPlate = NormalizeLicensePlate(row.LicensePlate);
                List<dt311_VehicleManagement> matchedVehicles = null;
                if (string.IsNullOrEmpty(normalizedPlate)
                    || !vehicleGroups.TryGetValue(normalizedPlate, out matchedVehicles)
                    || matchedVehicles.Count != 1)
                {
                    row.Status = matchedVehicles != null && matchedVehicles.Count > 1
                        ? "車牌在車輛主檔中重複"
                        : "車牌未登記";
                    result.Add(row);
                    continue;
                }

                dt311_VehicleManagement vehicle = matchedVehicles[0];
                row.LicensePlate = vehicle.LicensePlate;

                if (string.IsNullOrWhiteSpace(row.FuelFilledBy) || !activeUsers.ContainsKey(row.FuelFilledBy))
                {
                    row.Status = "加油人員不存在或已停用";
                    result.Add(row);
                    continue;
                }

                if (!row.FuelDate.HasValue)
                {
                    row.Status = "日期格式不正確";
                    result.Add(row);
                    continue;
                }

                if (!row.OdometerReading.HasValue)
                {
                    row.Status = "結束哩程格式不正確";
                    result.Add(row);
                    continue;
                }

                string fpgDepartment = NormalizeDepartment(GetFpgCellText(dataRow, departmentColumn));
                var candidates = scopedInvoices
                    .Where(invoice => invoice.IssueDate.HasValue
                        && invoice.IssueDate.Value.Date == row.FuelDate.Value.Date
                        && DepartmentsMatch(invoice.IdDept, fpgDepartment))
                    .ToList();

                dt311_Invoice matchedInvoice = SelectFpgInvoice(candidates, normalizedPlate);
                if (matchedInvoice == null)
                {
                    row.Status = candidates.Count == 0 ? "未找到對應的加油發票" : "找到多筆可能的加油發票";
                    result.Add(row);
                    continue;
                }

                row.MatchedInvoice = matchedInvoice;
                row.InvoiceDisplay = FormatInvoiceDisplay(matchedInvoice);
                string conflict = GetFpgConflict(matchedInvoice, row);
                if (!string.IsNullOrEmpty(conflict))
                {
                    row.Status = "資料衝突：" + conflict;
                    result.Add(row);
                    continue;
                }

                bool alreadyUpdated = string.Equals(
                        NormalizeLicensePlate(matchedInvoice.LicensePlate),
                        NormalizeLicensePlate(row.LicensePlate),
                        StringComparison.OrdinalIgnoreCase)
                    && matchedInvoice.OdometerReading == row.OdometerReading
                    && string.Equals(matchedInvoice.FuelFilledBy, row.FuelFilledBy, StringComparison.OrdinalIgnoreCase);

                row.CanUpdate = !alreadyUpdated;
                row.Status = alreadyUpdated ? "已是最新資料" : "待更新";
                result.Add(row);
            }

            foreach (var duplicateGroup in result
                .Where(row => row.CanUpdate && row.MatchedInvoice != null)
                .GroupBy(row => row.MatchedInvoice.TransactionID)
                .Where(group => group.Count() > 1))
            {
                foreach (FpgFuelImportRow duplicate in duplicateGroup)
                {
                    duplicate.CanUpdate = false;
                    duplicate.Status = "同一發票被多筆 FPG 資料匹配";
                }
            }

            return result;
        }

        private static DataTable ReadFpgWorksheet(string filePath)
        {
            using (var stream = File.Open(filePath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
            using (IExcelDataReader reader = ExcelReaderFactory.CreateReader(stream))
            {
                var dataSet = reader.AsDataSet(new ExcelDataSetConfiguration
                {
                    ConfigureDataTable = tableReader => new ExcelDataTableConfiguration
                    {
                        UseHeaderRow = true
                    }
                });

                DataTable table = dataSet.Tables.Cast<DataTable>()
                    .FirstOrDefault(item => item.Columns.Cast<DataColumn>()
                        .Any(column => NormalizeFpgHeader(column.ColumnName) == NormalizeFpgHeader("借用目的")
                            || NormalizeFpgHeader(column.ColumnName) == NormalizeFpgHeader("目的")));
                if (table == null)
                    throw new InvalidDataException("找不到包含「借用目的」或「目的」欄位的工作表。");

                return table;
            }
        }

        private static DataColumn FindFpgColumn(DataTable table, params string[] aliases)
        {
            return FindFpgColumn(table, true, aliases);
        }

        private static DataColumn FindFpgColumn(DataTable table, bool required, params string[] aliases)
        {
            DataColumn column = aliases.Select(alias => table.Columns.Cast<DataColumn>()
                    .FirstOrDefault(item => string.Equals(NormalizeFpgHeader(item.ColumnName),
                        NormalizeFpgHeader(alias), StringComparison.OrdinalIgnoreCase)))
                .FirstOrDefault(item => item != null);

            if (column == null && required)
                throw new InvalidDataException("缺少必要欄位：「" + string.Join(" / ", aliases) + "」。");

            return column;
        }

        private static string NormalizeFpgHeader(string value)
        {
            return Regex.Replace(value ?? string.Empty, @"[\s\uFEFF]+", string.Empty).Trim();
        }

        private static string GetFpgCellText(DataRow row, DataColumn column)
        {
            if (column == null || row[column] == null || row[column] == DBNull.Value)
                return string.Empty;

            return Convert.ToString(row[column], CultureInfo.InvariantCulture).Trim();
        }

        private static DateTime? ParseFpgDate(object value)
        {
            if (value == null || value == DBNull.Value)
                return null;
            if (value is DateTime)
                return (DateTime)value;

            double serialDate;
            if (!(value is string)
                && double.TryParse(Convert.ToString(value, CultureInfo.InvariantCulture), NumberStyles.Any,
                    CultureInfo.InvariantCulture, out serialDate)
                && serialDate > 0 && serialDate < 2958466)
            {
                return DateTime.FromOADate(serialDate);
            }

            string text = Convert.ToString(value, CultureInfo.InvariantCulture).Trim();
            string[] formats =
            {
                "yyyyMMddHHmmss", "yyyyMMddHHmm", "yyyyMMdd",
                "yyyy/MM/dd HH:mm:ss", "yyyy/MM/dd HH:mm", "yyyy/MM/dd",
                "yyyy-MM-dd HH:mm:ss", "yyyy-MM-dd HH:mm", "yyyy-MM-dd"
            };
            DateTime parsed;
            if (DateTime.TryParseExact(text, formats, CultureInfo.InvariantCulture,
                DateTimeStyles.AllowWhiteSpaces, out parsed))
                return parsed;
            if (DateTime.TryParse(text, CultureInfo.CurrentCulture, DateTimeStyles.AllowWhiteSpaces, out parsed))
                return parsed;

            return null;
        }

        private static int? ParseFpgOdometer(object value)
        {
            if (value == null || value == DBNull.Value)
                return null;

            decimal parsed;
            string text = Convert.ToString(value, CultureInfo.InvariantCulture).Trim();
            if (!decimal.TryParse(text, NumberStyles.Any, CultureInfo.InvariantCulture, out parsed)
                || parsed < 0 || parsed > int.MaxValue || decimal.Truncate(parsed) != parsed)
                return null;

            return decimal.ToInt32(parsed);
        }

        private static string ExtractFpgUserId(string value)
        {
            Match match = Regex.Match(value ?? string.Empty, @"VNW\d{7}", RegexOptions.IgnoreCase);
            return match.Success ? match.Value.ToUpperInvariant() : string.Empty;
        }

        private static string NormalizeLicensePlate(string value)
        {
            return Regex.Replace((value ?? string.Empty).ToUpperInvariant(), @"[^A-Z0-9]", string.Empty);
        }

        private static string NormalizeDepartment(string value)
        {
            return string.Concat(Regex.Matches(value ?? string.Empty, @"\d")
                .Cast<Match>()
                .Select(match => match.Value));
        }

        private static bool DepartmentsMatch(string invoiceDepartment, string fpgDepartment)
        {
            string invoice = NormalizeDepartment(invoiceDepartment);
            if (string.IsNullOrEmpty(invoice) || string.IsNullOrEmpty(fpgDepartment))
                return false;

            return invoice.StartsWith(fpgDepartment, StringComparison.OrdinalIgnoreCase)
                || fpgDepartment.StartsWith(invoice, StringComparison.OrdinalIgnoreCase);
        }

        private static dt311_Invoice SelectFpgInvoice(List<dt311_Invoice> candidates, string normalizedPlate)
        {
            var samePlate = candidates
                .Where(invoice => string.Equals(NormalizeLicensePlate(invoice.LicensePlate), normalizedPlate,
                    StringComparison.OrdinalIgnoreCase))
                .ToList();
            if (samePlate.Count == 1)
                return samePlate[0];
            if (samePlate.Count > 1)
                return null;

            var withoutPlate = candidates.Where(invoice => string.IsNullOrWhiteSpace(invoice.LicensePlate)).ToList();
            if (withoutPlate.Count == 1)
                return withoutPlate[0];

            return candidates.Count == 1 ? candidates[0] : null;
        }

        private static string GetFpgConflict(dt311_Invoice invoice, FpgFuelImportRow row)
        {
            var conflicts = new List<string>();
            if (!string.IsNullOrWhiteSpace(invoice.LicensePlate)
                && !string.Equals(NormalizeLicensePlate(invoice.LicensePlate), NormalizeLicensePlate(row.LicensePlate),
                    StringComparison.OrdinalIgnoreCase))
                conflicts.Add("車牌");
            if (invoice.OdometerReading.HasValue && invoice.OdometerReading != row.OdometerReading)
                conflicts.Add("哩程");
            if (!string.IsNullOrWhiteSpace(invoice.FuelFilledBy)
                && !string.Equals(invoice.FuelFilledBy, row.FuelFilledBy, StringComparison.OrdinalIgnoreCase))
                conflicts.Add("加油人員");

            return string.Join("、", conflicts);
        }

        private static string FormatInvoiceDisplay(dt311_Invoice invoice)
        {
            if (invoice == null)
                return string.Empty;

            return string.Format("{0} {1} ({2:yyyy/MM/dd})",
                invoice.InvoiceCode, invoice.InvoiceNumber, invoice.IssueDate).Trim();
        }

        private DialogResult ShowFpgFuelImportPreview(List<FpgFuelImportRow> rows)
        {
            using (var form = new f311_FpgFuelImportPreview())
            {
                int updateCount = rows.Count(row => row.CanUpdate);
                form.SetPreview(rows.Select(row => new
                {
                    row.ExcelRow,
                    row.DocId,
                    row.FuelDate,
                    row.LicensePlate,
                    row.FuelFilledBy,
                    row.OdometerReading,
                    row.InvoiceDisplay,
                    row.Status
                }).ToList(), updateCount, rows.Count - updateCount);
                return form.ShowDialog(this);
            }
        }

        private void ItemERP03_Click(object sender, EventArgs e)
        {
            GridView view = gvData;
            if (view == null || view.FocusedRowHandle < 0)
                return;

            if (!KeyboardHelper.IsEnglishAndCapsOff())
                return;

            // 🔹 Lấy danh sách hóa đơn được chọn / 取得所選發票
            var selectedInvoices = view.GetSelectedRows()
                .Select(rowHandle => view.GetRow(rowHandle) as dynamic)
                .Select(row => row != null ? row.data as dt311_Invoice : null)
                .Where(invoice => invoice != null)
                .ToList();

            if (selectedInvoices.Count == 0)
            {
                XtraMessageBox.Show(
                    "請選取要輸入的資料列。",
                    "提示",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning
                );
                return;
            }

            // 🔹 Kiểm tra cùng nhà thầu & phương tiện / 檢查是否相同承包商與車輛
            bool isSameContractorGroup = selectedInvoices
                .Select(r => new { r.SellerTax, r.BuyerTax })
                .Distinct()
                .Count() == 1;

            if (!isSameContractorGroup)
            {
                XtraMessageBox.Show(
                    "非同一承包商！",
                    "錯誤",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error
                );
                return;
            }

            //====== 輸入說明 / Input Description ======
            uc311_MoreInfo ucInfo = new uc311_MoreInfo();

            // Hiển thị dialog
            if (XtraDialog.Show(ucInfo, "輸入資訊", MessageBoxButtons.OKCancel) != DialogResult.OK)
                return;

            // Lấy dữ liệu từ control uc311_MoreInfo
            string description = ucInfo.Desc;
            string code = ucInfo.Code ?? "";
            string costDept = ucInfo.Dept ?? TPConfigs.LoginUser.IdDepartment;

            // Kiểm tra dữ liệu hợp lệ (ví dụ)
            if (string.IsNullOrWhiteSpace(description))
            {
                XtraMessageBox.Show("請輸入說明內容。", "錯誤", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            //====== 組合前綴資料 / Build Prefix Key ======
            const string TAB = "{Tab}";

            dt311_Invoice firstInvoice = selectedInvoices.First();
            string sellerTax = firstInvoice.SellerTax;
            string buyerTax = firstInvoice.BuyerTax;

            string prefixKey = string.Join(TAB, new string[]
            {
                "LG", "",
                costDept, "",
                "2",
                $"W{code}", "", "", "", "", "",
                sellerTax,
                buyerTax,
                "A1", "",
                description,
            });

            //====== 組合發票資料字串 / Build Invoice Data String ======
            IEnumerable<string> invoiceDataStrings = selectedInvoices.Select(invoice =>
            {
                //var vehicleInfo = dt311_VehicleManagementBUS.Instance.GetItemById(invoice.LicensePlate);
                //string deptSub = vehicleInfo != null ? vehicleInfo.IdDept : TPConfigs.LoginUser.IdDepartment;

                return string.Join(TAB, new string[]
                {
                    costDept, "",
                    "NN",
                    "E" + invoice.SellerTax,
                    invoice.InvoiceCode,
                    invoice.InvoiceNumber, "", "", "", ""
                });
            });
            // 🔹 Ghép toàn bộ chuỗi hóa đơn / 合併所有發票資料字串
            string invoiceDataCombined = string.Join(TAB, invoiceDataStrings);

            invoiceDataStrings = selectedInvoices.Select(invoice =>
            {
                return string.Join(TAB, new string[]
                {
                    "", "",
                    invoice.IssueDate?.ToString("yyyyMMdd"),
                    description,
                });
            });
            string invoiceSubDataCombined = string.Join(TAB, invoiceDataStrings);

            // 🔹 Gom dữ liệu gửi đi ERP / 整合發送至ERP資料
            List<ErpAction> erpDataPayload = new List<ErpAction>();
            erpDataPayload.Add(new ErpAction() { Text = prefixKey });

            var subBitmap = ImageScanOpenCV.GetImage(Path.Combine(TPConfigs.Folder311_Template, DescriptionConfirmationTemplateFile));
            erpDataPayload.Add(new ErpAction() { IsClick = true, TempImage = subBitmap });
            erpDataPayload.Add(new ErpAction() { Text = invoiceDataCombined });
            erpDataPayload.Add(new ErpAction() { Step = 2, Text = "%a" });
            erpDataPayload.Add(new ErpAction() { Step = 2, Text = "s" });
            erpDataPayload.Add(new ErpAction() { Step = 2, Text = "{ENTER}" });
            erpDataPayload.Add(new ErpAction() { Step = 2, Text = invoiceSubDataCombined });

            // Hiển thị cảnh báo trước khi mở form ERP / 顯示警告訊息
            MsgBoxAlert();

            // 🔹 Mở form AutoERP / 開啟 AutoERP 視窗
            using (f311_AutoERP formAutoERP = new f311_AutoERP(erpDataPayload))
            {
                formAutoERP.ShowDialog();
            }
        }

        private string GetCostDept()
        {
            var editor = new TextEdit
            {
                Font = new System.Drawing.Font("Microsoft JhengHei UI", 14.25F),
            };

            var args = new XtraInputBoxArgs
            {
                Caption = "輸入成本部門",
                Prompt = "請輸入成本部門 (範例：7820)",
                Editor = editor,
                DefaultButtonIndex = 0,
                DefaultResponse = editor.EditValue?.ToString() ?? ""
            };

            object result = XtraInputBox.Show(args);

            // Nếu người dùng nhấn Cancel
            if (result == null)
                return TPConfigs.LoginUser.IdDepartment;

            return result.ToString().Trim();
        }

        private void ItemERP02_Click(object sender, EventArgs e)
        {
            string costDept = GetCostDept();

            GridView gridView = gvData;
            if (gridView == null || gridView.FocusedRowHandle < 0)
                return;

            if (!KeyboardHelper.IsEnglishAndCapsOff())
                return;

            // 🔹 Lấy danh sách hóa đơn được chọn
            var selectedInvoices = gridView.GetSelectedRows()
                .Select(rowHandle => gvData.GetRow(rowHandle) as dynamic)
                .Select(row => row?.data as dt311_Invoice)
                .Where(invoice => invoice != null)
                .ToList();

            if (selectedInvoices.Count == 0)
            {
                XtraMessageBox.Show(
                    "請選取要輸入的資料列。",
                    "提示",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning
                );
                return;
            }

            // 🔹 Kiểm tra cùng nhà thầu & phương tiện
            bool sameGroup = selectedInvoices
                .Select(r => new { r.SellerTax, r.BuyerTax, r.LicensePlate })
                .Distinct()
                .Count() == 1;

            if (!sameGroup)
            {
                XtraMessageBox.Show("所選資料的承包商或車輛不一致！", "錯誤",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            // 🔹 Dữ liệu đầu tiên để lấy thông tin xe
            var firstItem = selectedInvoices.First();
            var vehicle = dt311_VehicleManagementBUS.Instance.GetItemById(firstItem.LicensePlate);

            if (vehicle == null)
            {
                XtraMessageBox.Show("找不到車輛資料！", "錯誤",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            string desc = string.Format("冶金技術部{0}加{2}油費用報銷。",
                vehicle.VehicleType.Split('/')[1],
                vehicle.VehicleType.Split('/')[0],
                vehicle.FuelType.Split('/')[1],
                vehicle.FuelType.Split('/')[0]);

            // 🔹 Cấu hình và chuỗi prefix
            const string tabDelimiter = "{Tab}";

            string prefixKey = string.Join(tabDelimiter, new[]
            {
                "LG",
                costDept, "",
                "0", "",
                "W", "",
                "2",
                "LG",
                firstItem.SellerTax ?? "",
                firstItem.BuyerTax ?? "", "",
                desc ?? "", ""
            });

            // 🔹 Ghép chuỗi dữ liệu hóa đơn
            var invoiceStrings = selectedInvoices.Select(invoice =>
            {
                // Cộng các dòng hàng; nếu hóa đơn cũ thiếu số lượng thì suy ra từ thành tiền / đơn giá.
                var quantity = CalculateInvoiceFuelQuantity(
                    dt311_InvoiceItemBUS.Instance.GetListByInvoiceId(invoice.TransactionID)) ?? 0m;

                string vehicleTypeCode = (vehicle?.FuelType == "xăng/汽") ? "O" : "B";

                return string.Join(tabDelimiter, new[]
                {
                    invoice.LicensePlate ?? "",
                    "",
                    vehicleTypeCode,
                    "8",
                    invoice.SellerTax ?? "", "",
                    invoice.InvoiceCode ?? "",
                    invoice.InvoiceNumber ?? "",
                    quantity.ToString("0.###"),
                    invoice.TotalBeforeVAT?.ToString("0") ?? "0",
                    /*invoice.VATAmount?.ToString("0") ??*/ ""
                });
            });

            // 🔹 Nối tất cả hóa đơn (tab giữa các item)
            string invoiceDataString = string.Join(tabDelimiter, invoiceStrings);

            // 🔹 Gom dữ liệu thành danh sách gửi đi
            List<ErpAction> erpDataList = new List<ErpAction> { new ErpAction() { Text = prefixKey }, new ErpAction() { Text = invoiceDataString } };

            MsgBoxAlert();

            // Mở form AutoERP
            using (var autoErpForm = new f311_AutoERP(erpDataList))
            {
                autoErpForm.ShowDialog();
            }
        }

        private string lastErpTestSequence = "";

        private void btnErpTest_ItemClick(object sender, DevExpress.XtraBars.ItemClickEventArgs e)
        {
            if (!dt311_InvoiceBUS.Instance.CanImportFpgFuel(TPConfigs.LoginUser?.Id))
            {
                btnErpTest.Visibility = DevExpress.XtraBars.BarItemVisibility.Never;
                return;
            }
            using (var editor = new MemoEdit())
            {
                editor.Properties.Appearance.Font = new Font("Microsoft JhengHei UI", 14.25F);
                editor.Properties.Appearance.ForeColor = Color.Black;
                editor.Properties.Appearance.Options.UseFont = true;
                editor.Properties.Appearance.Options.UseForeColor = true;
                editor.Properties.MaxLength = 100000;
                editor.Size = new Size(700, 180);
                var input = XtraInputBox.Show(new XtraInputBoxArgs
                {
                    Caption = "ERP 按鍵字串測試",
                    Prompt = "輸入按鍵字串。{TAB 3} 按三次 Tab，{WAIT 10000} 等十秒，{TAB}{ENTER} 確認摘要說明。\n換行僅供排版。",
                    Editor = editor,
                    DefaultResponse = lastErpTestSequence,
                    DefaultButtonIndex = 0
                });
                if (input == null) return;
                lastErpTestSequence = input.ToString();
                try
                {
                    var actions = ContractorInvoiceErp.BuildTestInput(lastErpTestSequence);
                    MsgBoxAlert();
                    using (var autoErp = new f311_AutoERP(actions)) autoErp.ShowDialog();
                }
                catch (InvalidOperationException ex)
                {
                    XtraMessageBox.Show(ex.Message, "提示", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
            }
        }

        private void ItemERP04_Click(object sender, EventArgs e)
        {
            ShowContractorInvoiceErp(false);
        }

        private void ItemERP05_Click(object sender, EventArgs e)
        {
            ShowContractorInvoiceErp(true);
        }

        private void ShowContractorInvoiceErp(bool reimbursement)
        {
            if (gvData.FocusedRowHandle < 0 || !KeyboardHelper.IsEnglishAndCapsOff()) return;
            var invoices = gvData.GetSelectedRows()
                .Select(handle => gvData.GetRow(handle) as dynamic)
                .Select(row => row != null ? row.data as dt311_Invoice : null)
                .Where(invoice => invoice != null).ToList();
            try
            {
                List<ErpAction> actions;
                if (reimbursement)
                {
                    if (invoices.Count == 0)
                        throw new InvalidOperationException("請選取要輸入的發票。");
                    using (var info = new uc311_ContractorReimbursementInfo(
                        dt311_AccountingSubjectBUS.Instance.GetList(),
                        dm_DeptBUS.Instance.GetActiveList(),
                        TPConfigs.LoginUser?.IdDepartment?.Trim()))
                    {
                        if (info.ShowInput(this) != DialogResult.OK) return;
                        actions = ContractorInvoiceErp.BuildReimbursementInput(invoices, TPConfigs.LoginUser?.Id,
                            info.RelatedNumber, info.Description, info.CostDepartment, info.ContractorPaySummaryNumber,
                            info.SummaryCode, info.EnvironmentCode, info.VoucherCode, info.AccountingSubjectCode, info.WaitSeconds);
                    }
                }
                else
                {
                    if (invoices.Count == 0)
                        throw new InvalidOperationException("請選取要輸入的發票。");
                    using (var editor = new TextEdit())
                    {
                        editor.Properties.Appearance.Font = new Font("Microsoft JhengHei UI", 14.25F);
                        editor.Properties.Appearance.ForeColor = Color.Black;
                        editor.Properties.Appearance.Options.UseFont = true;
                        editor.Properties.Appearance.Options.UseForeColor = true;
                        editor.Properties.MaxLength = 255;
                        var input = XtraInputBox.Show(new XtraInputBoxArgs
                        {
                            Caption = "外包發票資料",
                            Prompt = "品名",
                            Editor = editor,
                            DefaultButtonIndex = 0
                        });
                        if (input == null) return;
                        actions = ContractorInvoiceErp.BuildContractorInvoiceInput(invoices, TPConfigs.LoginUser?.Id, input.ToString());
                    }
                }

                lastErpTestSequence = ContractorInvoiceErp.FormatTestInput(actions);
                MsgBoxAlert();
                using (var autoErp = new f311_AutoERP(actions)) autoErp.ShowDialog();
            }
            catch (System.Data.Entity.Core.EntityException)
            {
                XtraMessageBox.Show("無法載入會計科目及成本部門。", "提示", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
            catch (InvalidOperationException ex)
            {
                XtraMessageBox.Show(ex.Message, "提示", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private void ItemERP01_Click(object sender, EventArgs e)
        {
            GridView gridView = gvData;
            if (gridView == null || gridView.FocusedRowHandle < 0)
                return;

            if (!KeyboardHelper.IsEnglishAndCapsOff())
                return;

            // Các giá trị khởi tạo
            const string tabDelimiter = "{Tab}";
            const string prefixKey = "LG";

            // Lấy danh sách hóa đơn được chọn
            var selectedInvoices = gridView.GetSelectedRows()
                .Select(rowHandle => gvData.GetRow(rowHandle) as dynamic)
                .Select(row => row?.data as dt311_Invoice)
                .Where(invoice => invoice != null)
                .ToList();

            if (selectedInvoices.Count == 0)
            {
                XtraMessageBox.Show(
                    "請選取要輸入的資料列。",
                    "提示",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning
                );
                return;
            }

            // Ghép chuỗi dữ liệu hóa đơn
            var invoiceStrings = selectedInvoices.Select(invoice => string.Join(tabDelimiter, new string[]
            {
                invoice.InvoiceCode ?? "",
                invoice.InvoiceNumber ?? "",
                invoice.IssueDate?.ToString("yyyyMMdd") ?? "",
                invoice.SellerTax?.ToString()?? "",
                invoice.TotalBeforeVAT?.ToString("0")?? "",
                invoice.VATAmount?.ToString("0")?? "",
                TPConfigs.LoginUser.Id ?? "",
                ""
            }));

            // Ghép tất cả hóa đơn (tab giữa các hóa đơn)
            string invoiceDataString = string.Join(tabDelimiter, invoiceStrings);

            // Gom dữ liệu thành danh sách
            List<ErpAction> erpDataList = new List<ErpAction> { new ErpAction() { Text = prefixKey }, new ErpAction() { Text = invoiceDataString } };

            MsgBoxAlert();

            // Mở form AutoERP
            using (var autoErpForm = new f311_AutoERP(erpDataList))
            {
                autoErpForm.ShowDialog();
            }
        }

        private void MsgBoxAlert()
        {
            string msg =
                "1. 請勿在程式自動輸入時操作鍵盤或滑鼠。";

            if (KeyboardHelper.IsUnikeyRunning())
            {
                msg += "\n\n" +
                       "2. 偵測到 UniKey 正在執行，請關閉或切換至英文輸入模式 (ENG)。";
            }

            XtraMessageBox.Show(
                msg,
                "警告",
                MessageBoxButtons.OK,
                MessageBoxIcon.Warning
            );
        }

        private void LoadData()
        {
            using (var handle = SplashScreenManager.ShowOverlayForm(gcData))
            {
                helper.SaveViewInfo();

                invoiceDatas = dt311_InvoiceBUS.Instance.GetListByStartDeptId(idDept2Word);
                sellerBuyers = dt311_SellerBuyerBUS.Instance.GetList();
                var itemsByInvoice = dt311_InvoiceItemBUS.Instance.GetListByStartDeptId(idDept2Word)
                    .GroupBy(item => item.IdInvoice).ToDictionary(group => group.Key, group => group.ToList());
                var sellerTypeByTax = sellerBuyers.Where(seller => !string.IsNullOrWhiteSpace(seller.Tax))
                    .GroupBy(seller => seller.Tax).ToDictionary(group => group.Key, group => group.First().Type);

                var displayDatas = (from data in invoiceDatas
                                    join seller in sellerBuyers on data.SellerTax equals seller.Tax
                                    select new
                                    {
                                        data,
                                        seller,
                                        SellerName = seller.DisplayName,
                                        FuelQuantity = IsFuelInvoiceForPdf(data, sellerTypeByTax, itemsByInvoice)
                                            && itemsByInvoice.TryGetValue(data.TransactionID, out List<dt311_InvoiceItem> items)
                                            ? CalculateInvoiceFuelQuantity(items) : null,
                                    }).ToList();

                sourceData.DataSource = displayDatas;
                helper.LoadViewInfo();

                gvData.BestFitColumns();
                gvData.CollapseAllDetails();

                gvData.FocusedRowHandle = GridControl.AutoFilterRowHandle;
            }
        }

        // ========== MAIN FUNCTION ==========
        private static async Task<bool> ParseInvoiceAsync(string transactionId = null, string xmlFilePath = null)
        {
            try
            {
                string xmlString = "";
                int attId = -1;

                if (!string.IsNullOrEmpty(xmlFilePath))
                {
                    xmlString = File.ReadAllText(xmlFilePath);
                }
                else
                {
                    using (var client = new HttpClient())
                    {
                        var formData = new FormUrlEncodedContent(new Dictionary<string, string> {
                        { "transactionID", transactionId }
                    });

                        var response = await client.PostAsync(URL, formData);
                        if (!response.IsSuccessStatusCode)
                        {
                            XtraMessageBox.Show($"無法連線至 MISA API。錯誤碼：{response.StatusCode}",
                                "連線錯誤", MessageBoxButtons.OK, MessageBoxIcon.Error);
                            return false;
                        }

                        var jsonText = await response.Content.ReadAsStringAsync();
                        var json = JObject.Parse(jsonText);
                        xmlString = json.Value<string>("data");
                    }

                    attId = await DownloadInvoice(transactionId);
                }

                if (string.IsNullOrEmpty(xmlString))
                {
                    XtraMessageBox.Show("回應中沒有 XML 資料！", "資料錯誤",
                        MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return false;
                }

                var root = HDonInvoiceXml.Read(xmlString);
                var hdon = !string.IsNullOrEmpty(xmlFilePath) ? HDonInvoiceXml.Parse(root) : null;
                if (hdon != null)
                {
                    var invoice = hdon.Invoice;
                    string preview = $"發票識別碼：{invoice.TransactionID}\n發票字軌：{invoice.InvoiceCode}\n發票號碼：{invoice.InvoiceNumber}\n" +
                        $"開立日期：{invoice.IssueDate:yyyy/MM/dd}\n賣方：{hdon.Seller.DisplayName}\n" +
                        $"賣方統編：{invoice.SellerTax}\n買方：{hdon.Buyer.DisplayName}\n" +
                        $"未稅金額：{invoice.TotalBeforeVAT:N0}\n稅額：{invoice.VATAmount:N0}\n" +
                        $"含稅金額：{invoice.TotalAfterVAT:N0}\n明細筆數：{hdon.Items.Count}\n\n確認匯入此發票？";
                    if (XtraMessageBox.Show(preview, "確認匯入 XML", MessageBoxButtons.YesNo,
                        MessageBoxIcon.Question) != DialogResult.Yes) return false;
                    string message;
                    if (!dt311_InvoiceBUS.Instance.ImportHDonXml(xmlString, TPConfigs.LoginUser?.Id, out message))
                    {
                        XtraMessageBox.Show(message, "匯入結果", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        return false;
                    }
                    return true;
                }
                var formats = JObject.Parse(File.ReadAllText(Path.Combine(TPConfigs.Folder311_Template, "invoice_formats.json")));

                string fmtName = DetectFormat(root, formats);
                if (fmtName == null)
                {
                    XtraMessageBox.Show("無法識別發票類型！", "警告",
                        MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return false;
                }

                var fmt = (JObject)formats[fmtName];

                // --- Khởi tạo đối tượng ---
                var invoiceData = new dt311_Invoice
                {
                    SourceType = fmtName,
                    TransactionID = transactionId,
                    IdDept = idDept2Word,
                    CreateBy = TPConfigs.LoginUser.Id
                };

                var itemsList = new List<dt311_InvoiceItem>();

                // --- Parse fields ---
                var fields = (JObject)fmt["fields"];
                foreach (var field in fields)
                {
                    string key = field.Key;
                    var path = field.Value;
                    string value = ExtractField(root, path);

                    switch (key)
                    {
                        case "invoice_id": if (string.IsNullOrEmpty(invoiceData.TransactionID)) invoiceData.TransactionID = value; break;
                        case "invoice_code": invoiceData.InvoiceCode = value; break;
                        case "invoice_number": invoiceData.InvoiceNumber = value; break;
                        case "issue_date":
                            if (DateTime.TryParse(value, out var d)) invoiceData.IssueDate = d;
                            break;
                        case "seller_tax": invoiceData.SellerTax = value; break;
                        case "buyer_tax": invoiceData.BuyerTax = value; break;
                        case "total_before_vat":
                            invoiceData.TotalBeforeVAT = ParseDecimal(value); break;
                        case "vat_amount":
                            invoiceData.VATAmount = ParseDecimal(value); break;
                        case "total_after_vat":
                            invoiceData.TotalAfterVAT = ParseDecimal(value); break;
                    }
                }

                string sellerName = Regex.Replace(ExtractField(root, fmt["fields"]["seller_name"]), @"(?i)\s*Công\s*ty\s*TNHH(\s*MTV)?(\s*Thương\s*Mại)?\s*", "", RegexOptions.IgnoreCase).Trim();
                string buyerName = Regex.Replace(ExtractField(root, fmt["fields"]["buyer_name"]), @"(?i)\s*Công\s*ty\s*TNHH(\s*MTV)?(\s*Thương\s*Mại)?\s*", "", RegexOptions.IgnoreCase).Trim();


                // --- Seller & Buyer ---
                var seller = new dt311_SellerBuyer
                {
                    Tax = invoiceData.SellerTax,
                    DisplayName = sellerName
                };
                var buyer = new dt311_SellerBuyer
                {
                    Tax = invoiceData.BuyerTax,
                    DisplayName = buyerName
                };

                if (attId != -1) invoiceData.AttId = attId;

                // --- Parse danh sách hàng ---
                string listTag = fmt["list_items"].ToString();
                var itemFields = (JObject)fmt["item_fields"];

                foreach (var el in root.Descendants().Where(e => e.Name.LocalName == listTag))
                {
                    var item = new dt311_InvoiceItem { IdInvoice = invoiceData.TransactionID };

                    foreach (var kv in itemFields)
                    {
                        string val = ExtractField(el, kv.Value);
                        switch (kv.Key)
                        {
                            case "line_number": item.LineNumber = val; break;
                            case "code": item.Code = val; break;
                            case "name": item.DisplayName = val; break;
                            case "unit": item.Unit = val; break;
                            case "quantity": item.Quantity = ParseDecimal(val); break;
                            case "unit_price": item.UnitPrice = ParseDecimal(val); break;
                            case "amount": item.Amount = ParseDecimal(val); break;
                            case "vat_rate": item.VATRate = ExtractNumber(val); break;
                            case "vat_amount": item.VATAmount = ParseDecimal(val); break;
                            case "note": item.Note = val; break;
                        }
                    }

                    FillMissingInvoiceItemValues(el, item);

                    itemsList.Add(item);
                }

                dt311_InvoiceBUS.Instance.SaveImportedInvoice(invoiceData, seller, buyer, itemsList);

                if (attId == -1 && !string.IsNullOrEmpty(transactionId))
                {
                    XtraMessageBox.Show("無法下載發票 PDF！\n請手動上傳或重試。", "錯誤", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }

                return true;
            }
            catch (Exception ex)
            {
                XtraMessageBox.Show($"處理發票時發生錯誤：\n{ex.Message}",
                    "處理錯誤", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return false;
            }
        }

        private static async Task<int> DownloadInvoice(string invoice_id)
        {
            string url = $"{URL_INVOICE_PDF}{invoice_id}";
            string folderPath = TPConfigs.Folder311;
            string actualName = $"{invoice_id}.pdf";

            string encryptionName = EncryptionHelper.EncryptionFileName(actualName);

            var attachment = new dm_Attachment()
            {
                Thread = InvoiceAttachmentThread,
                EncryptionName = encryptionName,
                ActualName = actualName,
            };

            string filePath = System.IO.Path.Combine(folderPath, encryptionName);

            try
            {
                // Đảm bảo thư mục tồn tại
                if (!System.IO.Directory.Exists(folderPath))
                {
                    System.IO.Directory.CreateDirectory(folderPath);
                }

                using (var client = new System.Net.Http.HttpClient())
                {
                    // Gửi yêu cầu GET tải file
                    var response = await client.GetAsync(url);
                    response.EnsureSuccessStatusCode();

                    // Đọc stream nội dung file
                    using (var stream = await response.Content.ReadAsStreamAsync())
                    using (var fs = new System.IO.FileStream(filePath, System.IO.FileMode.Create, System.IO.FileAccess.Write, System.IO.FileShare.None))
                    {
                        await stream.CopyToAsync(fs);
                    }
                }

                var attId = dm_AttachmentBUS.Instance.Add(attachment);
                return attId;
            }
            catch (Exception ex)
            {
                return -1;
            }
        }

        // ========== HÀM HỖ TRỢ ==========
        private static string DetectFormat(XElement root, JObject formats)
        {
            // Lấy toàn bộ tên tag, nội dung text, và thuộc tính
            var tagNames = root.Descendants().Select(e => e.Name.LocalName).Distinct().ToList();
            var texts = root.Descendants()
                            .Select(e => e.Value)
                            .Where(v => !string.IsNullOrWhiteSpace(v))
                            .Distinct()
                            .ToList();
            var attrs = root.Descendants()
                            .SelectMany(e => e.Attributes())
                            .Select(a => a.Value)
                            .Where(v => !string.IsNullOrWhiteSpace(v))
                            .Distinct()
                            .ToList();

            string bestMatch = null;
            int bestScore = 0;

            foreach (var prop in formats)
            {
                var detectList = prop.Value["detect"].ToObject<List<string>>();
                int score = 0;

                foreach (var key in detectList)
                {
                    // so khớp theo tag, text, hoặc thuộc tính
                    bool match = tagNames.Any(t => t.Equals(key, StringComparison.OrdinalIgnoreCase)) ||
                                 texts.Any(t => t.IndexOf(key, StringComparison.OrdinalIgnoreCase) >= 0) ||
                                 attrs.Any(a => a.IndexOf(key, StringComparison.OrdinalIgnoreCase) >= 0);

                    if (match)
                        score++;
                }

                if (score > bestScore)
                {
                    bestScore = score;
                    bestMatch = prop.Key;
                }
            }

            // Ngưỡng: ít nhất 2 keyword trùng mới chấp nhận
            return bestScore >= 2 ? bestMatch : null;
        }

        private static string ExtractField(XElement root, JToken path)
        {
            try
            {
                if (path.Type == JTokenType.Array)
                {
                    var vals = new List<string>();
                    foreach (var p in path)
                    {
                        string val = ExtractField(root, p);
                        if (!string.IsNullOrEmpty(val))
                            vals.Add(val);
                    }
                    return string.Join("", vals);
                }

                string pathStr = path.ToString();

                if (pathStr.Contains("|"))
                {
                    foreach (var p in pathStr.Split('|'))
                    {
                        string val = ExtractField(root, p.Trim());
                        if (!string.IsNullOrEmpty(val))
                            return val;
                    }
                    return "";
                }

                if (pathStr.StartsWith("@"))
                {
                    var parts = pathStr.Substring(1).Split(':');
                    if (parts.Length == 2)
                    {
                        var parent = root.Descendants().FirstOrDefault(e => e.Name.LocalName == parts[1]);
                        return parent?.Attribute(parts[0])?.Value ?? "";
                    }
                }

                if (pathStr.Contains(":"))
                {
                    var parts = pathStr.Split(':');
                    var parent = root.Descendants().FirstOrDefault(e => e.Name.LocalName == parts[1]);
                    var child = parent?.Descendants().FirstOrDefault(e => e.Name.LocalName == parts[0]);
                    return child?.Value?.Trim() ?? "";
                }

                var el = root.Descendants().FirstOrDefault(e => e.Name.LocalName == pathStr);
                return el?.Value?.Trim() ?? "";
            }
            catch
            {
                return "";
            }
        }

        private static string ExtractNumber(string input)
        {
            if (string.IsNullOrWhiteSpace(input)) return "";
            var digits = new string(input.Where(char.IsDigit).ToArray());
            return digits;
        }

        private static decimal? ParseDecimal(string input)
        {
            if (string.IsNullOrWhiteSpace(input)) return null;
            input = new string(input.Where(c => char.IsDigit(c) || c == '.' || c == ',').ToArray());
            if (decimal.TryParse(input.Replace(",", ""), out var num))
                return num;
            return null;
        }

        private static void FillMissingInvoiceItemValues(XElement element, dt311_InvoiceItem item)
        {
            if (!item.Quantity.HasValue)
                item.Quantity = ParseDecimal(ExtractFirstLocalValue(element, "SLuong", "SoLuong", "Quantity"));
            if (!item.UnitPrice.HasValue)
                item.UnitPrice = ParseDecimal(ExtractFirstLocalValue(element, "DGia", "DonGia", "UnitPrice"));
            if (!item.Amount.HasValue)
                item.Amount = ParseDecimal(ExtractFirstLocalValue(element, "ThTien", "ThanhTien", "Amount"));

            if (!item.Quantity.HasValue && item.Amount.HasValue && item.UnitPrice.HasValue && item.UnitPrice.Value > 0m)
                item.Quantity = decimal.Round(item.Amount.Value / item.UnitPrice.Value, 3, MidpointRounding.AwayFromZero);
        }

        private static string ExtractFirstLocalValue(XElement element, params string[] localNames)
        {
            var names = new HashSet<string>(localNames, StringComparer.OrdinalIgnoreCase);
            XElement matchedElement = element.DescendantsAndSelf()
                .FirstOrDefault(item => names.Contains(item.Name.LocalName) && !string.IsNullOrWhiteSpace(item.Value));
            return matchedElement?.Value?.Trim() ?? string.Empty;
        }

        private static decimal? CalculateInvoiceFuelQuantity(IEnumerable<dt311_InvoiceItem> invoiceItems)
        {
            var items = (invoiceItems ?? Enumerable.Empty<dt311_InvoiceItem>()).ToList();
            var declaredQuantities = items
                .Where(item => item.Quantity.HasValue)
                .Select(item => item.Quantity.Value)
                .ToList();
            if (declaredQuantities.Count > 0)
                return declaredQuantities.Sum();

            var calculatedQuantities = items
                .Where(item => item.Amount.HasValue && item.UnitPrice.HasValue && item.UnitPrice.Value > 0m)
                .Select(item => item.Amount.Value / item.UnitPrice.Value)
                .ToList();
            if (calculatedQuantities.Count == 0)
                return null;

            return decimal.Round(calculatedQuantities.Sum(), 3, MidpointRounding.AwayFromZero);
        }

        private async void btnAdd_ItemClick(object sender, DevExpress.XtraBars.ItemClickEventArgs e)
        {
            var inputArgs = new XtraInputBoxArgs
            {
                Caption = TPConfigs.SoftNameTW,
                Prompt = "請輸入交易代碼 (TransactionID)",
                DefaultButtonIndex = 0,
                Editor = new TextEdit { Font = new System.Drawing.Font("Microsoft JhengHei UI", 14.25F) },
                DefaultResponse = ""
            };

            string transactionId = XtraInputBox.Show(inputArgs) as string;
            transactionId = transactionId?.Trim();
            if (string.IsNullOrEmpty(transactionId))
                return;

            btnAdd.Enabled = false;
            try
            {
                using (var handle = SplashScreenManager.ShowOverlayForm(this))
                {
                    var ok = await ParseInvoiceAsync(transactionId);
                }
            }
            finally
            {
                btnAdd.Enabled = true;
            }

            LoadData();
        }

        private async void btnAddXmlFile_ItemClick(object sender, DevExpress.XtraBars.ItemClickEventArgs e)
        {
            if (!btnAddXmlFile.Enabled) return;
            using (OpenFileDialog openFileDialog = new OpenFileDialog())
            {
                openFileDialog.Title = "選擇 XML 檔案";
                openFileDialog.Filter = "XML 檔案 (*.xml)|*.xml|所有檔案 (*.*)|*.*";

                if (openFileDialog.ShowDialog() != DialogResult.OK)
                    return;

                string filePath = openFileDialog.FileName;

                btnAdd.Enabled = false;
                btnAddXmlFile.Enabled = false;
                try
                {
                    using (var handle = SplashScreenManager.ShowOverlayForm(this))
                    {
                        var ok = await ParseInvoiceAsync(xmlFilePath: filePath);
                    }
                }
                finally
                {
                    btnAdd.Enabled = true;
                    btnAddXmlFile.Enabled = true;
                }

                LoadData();
            }
        }

        private void uc311_ExpenseMain_Load(object sender, EventArgs e)
        {
            canDeleteInvoices = dt311_InvoiceBUS.Instance.CanImportFpgFuel(TPConfigs.LoginUser?.Id);
            btnImportFpgFuel.Visibility = canDeleteInvoices
                ? DevExpress.XtraBars.BarItemVisibility.Always : DevExpress.XtraBars.BarItemVisibility.Never;
            btnErpTest.Visibility = btnImportFpgFuel.Visibility;
            gvData.ReadOnlyGridView();
            gvData.KeyDown += GridControlHelper.GridViewCopyCellData_KeyDown;
            gvData.OptionsDetail.AllowOnlyOneMasterRowExpanded = true;
            gvDetail.ReadOnlyGridView();
            gvDetail.KeyDown += GridControlHelper.GridViewCopyCellData_KeyDown;

            depts = dm_DeptBUS.Instance.GetList();
            users = dm_UserBUS.Instance.GetList();
            LoadData();
            gcData.DataSource = sourceData;

            gvData.BestFitColumns();
        }

        private void gvData_MasterRowEmpty(object sender, DevExpress.XtraGrid.Views.Grid.MasterRowEmptyEventArgs e)
        {
            //GridView view = sender as GridView;
            //int idBase = view.GetRowCellValue(e.RowHandle, gColId) != null ? (int)view.GetRowCellValue(e.RowHandle, gColId) : -1;

            //e.IsEmpty = !forms.Any(r => r.IdBase == idBase);
            e.IsEmpty = false;
        }

        private void gvData_MasterRowGetRelationName(object sender, DevExpress.XtraGrid.Views.Grid.MasterRowGetRelationNameEventArgs e)
        {
            e.RelationName = "明細";
        }

        private void gvData_MasterRowGetRelationCount(object sender, DevExpress.XtraGrid.Views.Grid.MasterRowGetRelationCountEventArgs e)
        {
            e.RelationCount = 1;
        }

        private void gvData_MasterRowGetChildList(object sender, DevExpress.XtraGrid.Views.Grid.MasterRowGetChildListEventArgs e)
        {
            GridView view = sender as GridView;
            string idBase = view.GetRowCellValue(e.RowHandle, "data.TransactionID").ToString();

            e.ChildList = dt311_InvoiceItemBUS.Instance.GetListByInvoiceId(idBase);
        }

        private void gvData_MasterRowExpanded(object sender, DevExpress.XtraGrid.Views.Grid.CustomMasterRowEventArgs e)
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

        private void gvData_PopupMenuShowing(object sender, DevExpress.XtraGrid.Views.Grid.PopupMenuShowingEventArgs e)
        {
            if (e.Menu != null && e.HitInfo.InRowCell && e.HitInfo.InDataRow)
            {
                gvData.FocusedRowHandle = e.HitInfo.RowHandle;
                itemERP01.BeginGroup = true;
                e.Menu.Items.Add(itemERP01);
                e.Menu.Items.Add(itemERP02);
                e.Menu.Items.Add(itemERP03);
                e.Menu.Items.Add(itemERP04);
                e.Menu.Items.Add(itemERP05);

                GridView view = gvData;
                string typeOfSeller = view.GetRowCellValue(view.FocusedRowHandle, gColSellerType)?.ToString();
                int attId = GetFocusedIntValue(gColAttId);
                int fuelPhotoAttId = GetFocusedIntValue(gColFuelPhotoAttId);

                itemAddFile.BeginGroup = true;
                e.Menu.Items.Add(itemAddFile);
                if (attId != -1)
                {
                    e.Menu.Items.Add(itemViewFile);
                }

                if (typeOfSeller == "xang_dau")
                {
                    itemUpdateAddFuel.BeginGroup = true;
                    e.Menu.Items.Add(itemUpdateAddFuel);
                    e.Menu.Items.Add(itemAddFuelPhoto);
                    if (fuelPhotoAttId != -1)
                    {
                        e.Menu.Items.Add(itemViewFuelPhoto);
                    }
                }

                if (canDeleteInvoices)
                    e.Menu.Items.Add(itemDeleteInvoice);
            }
            if (e.Menu != null) TraditionalGridLocalizer.StyleMenu(e.Menu);
        }

        private void btnFillFuelTable_ItemClick(object sender, DevExpress.XtraBars.ItemClickEventArgs e)
        {
            var editor = new TextEdit
            {
                Font = new System.Drawing.Font("Microsoft JhengHei UI", 14.25F),
                EditValue = $"{DateTime.Today.AddDays(-7):yyyy/MM/dd} - {DateTime.Today:yyyy/MM/dd}"
            };

            editor.Properties.MaskSettings.Set("MaskManagerType", typeof(DevExpress.Data.Mask.RegExpMaskManager));
            editor.Properties.MaskSettings.Set("mask", @"\d{4}/\d{2}/\d{2}\s*-\s*\d{4}/\d{2}/\d{2}");
            editor.Properties.MaskSettings.Set("isAutoComplete", true);
            editor.Properties.Mask.UseMaskAsDisplayFormat = true;
            editor.Properties.NullValuePrompt = "yyyy/MM/dd - yyyy/MM/dd";
            editor.Properties.NullValuePromptShowForEmptyValue = true;

            var args = new XtraInputBoxArgs
            {
                Caption = "選擇日期區間",
                Prompt = "請輸入日期區間 (格式 yyyy/MM/dd - yyyy/MM/dd)",
                Editor = editor,
                DefaultButtonIndex = 0,
                DefaultResponse = editor.EditValue.ToString()
            };

            object result = XtraInputBox.Show(args);
            if (result == null) return;

            string rangeText = result.ToString().Trim();

            try
            {
                string pattern = @"^\d{4}/\d{2}/\d{2}\s*-\s*\d{4}/\d{2}/\d{2}$";
                if (!Regex.IsMatch(rangeText, pattern))
                    throw new FormatException("格式錯誤！請輸入正確格式：yyyy/MM/dd - yyyy/MM/dd");

                var parts = rangeText.Split('-');
                DateTime start = DateTime.ParseExact(parts[0].Trim(), "yyyy/MM/dd", CultureInfo.InvariantCulture);
                DateTime end = DateTime.ParseExact(parts[1].Trim(), "yyyy/MM/dd", CultureInfo.InvariantCulture);

                if (start > end)
                    throw new Exception("起始日期不能大於結束日期！");

                var invoiceDataExcel = dt311_InvoiceBUS.Instance.GetFuelLogWithPrevious(idDept2Word, start, end);
                var invoiceItems = dt311_InvoiceItemBUS.Instance.GetList()
                    .GroupBy(r => r.IdInvoice)
                    .Select(g => new
                    {
                        IdInvoice = g.Key,
                        Quantity = CalculateInvoiceFuelQuantity(g)
                    })
                    .ToList();
                var vehicles = dt311_VehicleManagementBUS.Instance.GetList();

                var excelDatas = (from data in invoiceDataExcel
                                  join item in invoiceItems on data.TransactionID equals item.IdInvoice
                                  join vehicle in vehicles on data.LicensePlate equals vehicle.LicensePlate
                                  select new
                                  {
                                      LicensePlate = data.LicensePlate,
                                      Date = data.IssueDate?.ToString("yyyy/MM/dd") ?? string.Empty,
                                      DateFill = data.BuyerTax,
                                      Odomerter = data.SellerTax,
                                      UserMeter = data.OdometerReading,
                                      QuantityFuel = item.Quantity?.ToString("0.###"),
                                      Invoice = data.InvoiceCode + data.InvoiceNumber,
                                      Amount = data.TotalAfterVAT,
                                      FillBy = users.FirstOrDefault(r => r.Id == data.FuelFilledBy)?.DisplayName,
                                      Manager = users.FirstOrDefault(r => r.Id == vehicle.ManagerId)?.DisplayName,
                                  }).ToList();

                var vehicleExports = excelDatas.Select(r => r.LicensePlate).Distinct().ToList();

                string documentsPath = Path.Combine(TPConfigs.DocumentPath(), $"公務車加油記錄表-{DateTime.Now:yyyyMMddHHmmss}");
                if (!Directory.Exists(documentsPath))
                    Directory.CreateDirectory(documentsPath);

                string pathTemplate = Path.Combine(TPConfigs.Folder311_Template, "temp_fuel_report.docx");

                foreach (var item in vehicleExports)
                {
                    string pathExport = Path.Combine(
                        documentsPath,
                        $"{KnowledgeSystem.Helpers.StringHelper.SanitizeFileName(item)}-{DateTime.Now:yyyyMMddHHmmss}.docx");

                    var datas = excelDatas.Where(r => r.LicensePlate == item).ToList();
                    string deptUser = TPConfigs.LoginUser.IdDepartment;
                    var deptDt1 = depts.FirstOrDefault(r => r.Id == deptUser.Substring(0, 1))?.DisplayName ?? string.Empty;
                    var deptDt2 = depts.FirstOrDefault(r => r.Id == deptUser.Substring(0, 2))?.DisplayName ?? string.Empty;
                    var deptDt4 = depts.FirstOrDefault(r => r.Id == deptUser.Substring(0, 4))?.DisplayName ?? string.Empty;

                    var valueData = new Dictionary<string, object>()
                    {
                        ["dept"] = string.Join(" ", new[] { deptDt1, deptDt2, deptDt4 }.Where(r => !string.IsNullOrWhiteSpace(r))),
                        ["vehicle"] = item,
                        ["year"] = DateTime.Today.Year,
                        ["month"] = DateTime.Today.Month,
                        ["entries"] = datas.Select(r => new Dictionary<string, object>
                        {
                            ["date"] = r.Date,
                            ["datefill"] = r.DateFill,
                            ["odometer"] = r.Odomerter,
                            ["usermeter"] = r.UserMeter,
                            ["quantity"] = r.QuantityFuel,
                            ["invoice"] = r.Invoice,
                            ["amount"] = r.Amount?.ToString("N0") ?? string.Empty,
                            ["fillby"] = r.FillBy,
                            ["manager"] = r.Manager
                        })
                    };

                    MiniWord.SaveAsByTemplate(pathExport, pathTemplate, valueData);
                    WordHelper.Instance.MergeFuelLogCells(pathExport, datas.Count);
                }

                Process.Start(documentsPath);
            }
            catch (Exception ex)
            {
                XtraMessageBox.Show(ex.Message, "錯誤", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void btnFuelUsageStatistics_ItemClick(object sender, DevExpress.XtraBars.ItemClickEventArgs e)
        {
            int year;
            using (var editor = new TextEdit
            {
                Font = new System.Drawing.Font("Microsoft JhengHei UI", 14.25F),
                EditValue = DateTime.Today.Year.ToString(CultureInfo.InvariantCulture)
            })
            {
                editor.Properties.MaskSettings.Set("MaskManagerType", typeof(DevExpress.Data.Mask.RegExpMaskManager));
                editor.Properties.MaskSettings.Set("mask", @"\d{4}");
                editor.Properties.MaskSettings.Set("isAutoComplete", true);
                editor.Properties.Mask.UseMaskAsDisplayFormat = true;
                var args = new XtraInputBoxArgs
                {
                    Caption = "\u9078\u64c7\u5e74\u5ea6",
                    Prompt = "\u8acb\u8f38\u5165\u5e74\u5ea6 (\u683c\u5f0f yyyy)",
                    Editor = editor,
                    DefaultButtonIndex = 0,
                    DefaultResponse = editor.EditValue.ToString()
                };
                object result = XtraInputBox.Show(args);
                if (result == null) return;
                if (!int.TryParse(result.ToString().Trim(), out year) || year < 1000 || year > 9998)
                {
                    XtraMessageBox.Show("\u8acb\u8f38\u5165\u6709\u6548\u7684\u897f\u5143\u56db\u4f4d\u6578\u5e74\u5ea6\u3002", "\u932f\u8aa4", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }
            }
            var reportRows = BuildFuelUsageStatisticsRows(year);
            if (reportRows.Count == 0)
            {
                XtraMessageBox.Show($"{year} 年沒有可匯出的燃料資料。", "提示", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            using (var saveFile = new SaveFileDialog
            {
                RestoreDirectory = true,
                FileName = $"廠處使用燃料量統計表-{year}-{DateTime.Now:yyyyMMddHHmmss}.xlsx",
                Filter = "Excel 檔案|*.xlsx"
            })
            {
                if (saveFile.ShowDialog() != DialogResult.OK) return;
                try
                {
                    string templatePath = Path.Combine(TPConfigs.Folder311_Template, "fuel_usage_statistics.xlsx");
                    string departments = string.Join("、", reportRows.Select(row => row.Department).Distinct().OrderBy(value => value));
                    FuelUsageStatisticsExporter.Export(templatePath, saveFile.FileName, year, departments, reportRows);
                    Process.Start(saveFile.FileName);
                }
                catch (Exception ex)
                {
                    XtraMessageBox.Show(ex.Message, "匯出失敗", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }

        private List<FuelUsageDetail> BuildFuelUsageStatisticsRows(int year)
        {
            var fuelDatas = dt311_InvoiceBUS.Instance.GetListFuleByStartDeptId(idDept2Word, year);
            var vehicles = dt311_VehicleManagementBUS.Instance.GetList();
            var itemsByInvoice = dt311_InvoiceItemBUS.Instance.GetListByStartDeptId(idDept2Word)
                .GroupBy(item => item.IdInvoice).ToDictionary(group => group.Key, group => group.ToList());
            var sellerTypeByTax = dt311_SellerBuyerBUS.Instance.GetList()
                .Where(seller => !string.IsNullOrWhiteSpace(seller.Tax)).GroupBy(seller => seller.Tax)
                .ToDictionary(group => group.Key, group => group.First().Type);
            var reportRows = new List<FuelUsageDetail>();
            foreach (var invoice in fuelDatas.Where(invoice => IsFuelInvoiceForPdf(invoice, sellerTypeByTax, itemsByInvoice)))
            {
                var vehicle = vehicles.FirstOrDefault(item => item.LicensePlate == invoice.LicensePlate);
                itemsByInvoice.TryGetValue(invoice.TransactionID, out List<dt311_InvoiceItem> items);
                var fuelItems = (items ?? new List<dt311_InvoiceItem>()).Where(item => IsFuelItemDisplayName(item.DisplayName)).ToList();
                var quantityItems = fuelItems.Count > 0 ? fuelItems : items;
                string itemName = quantityItems?.Select(item => item.DisplayName).FirstOrDefault(name => !string.IsNullOrWhiteSpace(name));
                reportRows.Add(new FuelUsageDetail
                {
                    Department = invoice.IdDept,
                    Date = invoice.IssueDate.Value,
                    Invoice = invoice.InvoiceCode + invoice.InvoiceNumber,
                    Plate = invoice.LicensePlate,
                    Quantity = CalculateInvoiceFuelQuantity(quantityItems),
                    FuelCategory = GetFuelUsageCategoryName(null, itemName) ?? GetFuelUsageCategoryName(vehicle?.FuelType, null),
                    FuelName = itemName,
                    VehicleType = GetFuelUsageWorksheetName(vehicle?.VehicleType)
                });
            }
            return reportRows;
        }

        private static string GetFuelUsageWorksheetName(string vehicleType)
        {
            var parts = (vehicleType ?? string.Empty).Split('/');
            string name = parts.Length > 1 ? parts[1].Trim() : parts[0].Trim();
            return name;
        }

        private void btnFillFuelTablePdf_ItemClick(object sender, DevExpress.XtraBars.ItemClickEventArgs e)
        {
            if (!TryGetDateRange(out DateTime startDate, out DateTime endDate))
                return;

            try
            {
                var reportRows = BuildFuelPhotoReportRows(startDate, endDate);
                if (reportRows.Count == 0)
                {
                    XtraMessageBox.Show("所選日期區間沒有加油資料。", "提示", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }

                using (SaveFileDialog saveFileDialog = new SaveFileDialog())
                {
                    saveFileDialog.Filter = "PDF 檔案|*.pdf";
                    saveFileDialog.RestoreDirectory = true;
                    saveFileDialog.FileName = $"公務車加油記錄表-{startDate:yyyyMMdd}-{endDate:yyyyMMdd}-{DateTime.Now:yyyyMMddHHmmss}.pdf";

                    if (saveFileDialog.ShowDialog() != DialogResult.OK)
                        return;

                    using (var handle = SplashScreenManager.ShowOverlayForm(this))
                    {
                        ExportFuelPhotoReportPdf(reportRows, saveFileDialog.FileName);
                    }

                    Process.Start(saveFileDialog.FileName);
                }
            }
            catch (Exception ex)
            {
                XtraMessageBox.Show($"導出 PDF 失敗：\n{ex.Message}", "錯誤", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void btnFuelUsageStatisticsChart_ItemClick(object sender, DevExpress.XtraBars.ItemClickEventArgs e)
        {
            if (!TryGetYearRange(out int startYear, out int endYear))
                return;

            try
            {
                using (SaveFileDialog saveFile = new SaveFileDialog())
                {
                    saveFile.RestoreDirectory = true;
                    saveFile.FileName = $"廠處使用燃料量統計表-{DateTime.Now:yyyyMMddHHmmss}.xlsx";
                    saveFile.Filter = "Excel 檔案|*.xlsx";

                    if (saveFile.ShowDialog() != DialogResult.OK)
                        return;

                    using (var handle = SplashScreenManager.ShowOverlayForm(this))
                    {
                        ExportFuelUsageStatisticsExcel(saveFile.FileName, startYear, endYear);
                    }

                    Process.Start(saveFile.FileName);
                }
            }
            catch (Exception ex)
            {
                XtraMessageBox.Show($"導出 Excel 失敗：\n{ex.Message}", "錯誤", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private bool TryGetDateRange(out DateTime startDate, out DateTime endDate)
        {
            startDate = DateTime.MinValue;
            endDate = DateTime.MinValue;

            var editor = new TextEdit
            {
                Font = new System.Drawing.Font("Microsoft JhengHei UI", 14.25F),
                EditValue = $"{DateTime.Today.AddDays(-7):yyyy/MM/dd} - {DateTime.Today:yyyy/MM/dd}"
            };

            editor.Properties.MaskSettings.Set("MaskManagerType", typeof(DevExpress.Data.Mask.RegExpMaskManager));
            editor.Properties.MaskSettings.Set("mask", @"\d{4}/\d{2}/\d{2}\s*-\s*\d{4}/\d{2}/\d{2}");
            editor.Properties.MaskSettings.Set("isAutoComplete", true);
            editor.Properties.Mask.UseMaskAsDisplayFormat = true;
            editor.Properties.NullValuePrompt = "yyyy/MM/dd - yyyy/MM/dd";
            editor.Properties.NullValuePromptShowForEmptyValue = true;

            var args = new XtraInputBoxArgs
            {
                Caption = "選擇日期區間",
                Prompt = "請輸入日期區間 (格式 yyyy/MM/dd - yyyy/MM/dd)",
                Editor = editor,
                DefaultButtonIndex = 0,
                DefaultResponse = editor.EditValue.ToString()
            };

            object result = XtraInputBox.Show(args);
            if (result == null)
                return false;

            string rangeText = result.ToString().Trim();
            string pattern = @"^\d{4}/\d{2}/\d{2}\s*-\s*\d{4}/\d{2}/\d{2}$";
            if (!Regex.IsMatch(rangeText, pattern))
            {
                XtraMessageBox.Show("格式錯誤！請輸入正確格式：yyyy/MM/dd - yyyy/MM/dd", "錯誤", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return false;
            }

            var parts = rangeText.Split('-');
            startDate = DateTime.ParseExact(parts[0].Trim(), "yyyy/MM/dd", CultureInfo.InvariantCulture);
            endDate = DateTime.ParseExact(parts[1].Trim(), "yyyy/MM/dd", CultureInfo.InvariantCulture);

            if (startDate > endDate)
            {
                XtraMessageBox.Show("起始日期不能大於結束日期！", "錯誤", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return false;
            }

            return true;
        }

        private bool TryGetYearRange(out int startYear, out int endYear)
        {
            startYear = 0;
            endYear = 0;

            var editor = new TextEdit
            {
                Font = new System.Drawing.Font("Microsoft JhengHei UI", 14.25F),
                EditValue = $"{DateTime.Today.Year - 1} - {DateTime.Today.Year}"
            };

            editor.Properties.MaskSettings.Set("MaskManagerType", typeof(DevExpress.Data.Mask.RegExpMaskManager));
            editor.Properties.MaskSettings.Set("mask", @"\d{4}\s*-\s*\d{4}");
            editor.Properties.MaskSettings.Set("isAutoComplete", true);
            editor.Properties.Mask.UseMaskAsDisplayFormat = true;
            editor.Properties.NullValuePrompt = "yyyy - yyyy";
            editor.Properties.NullValuePromptShowForEmptyValue = true;

            var args = new XtraInputBoxArgs
            {
                Caption = "選擇年度區間",
                Prompt = "請輸入年度區間 (格式 yyyy - yyyy)",
                Editor = editor,
                DefaultButtonIndex = 0,
                DefaultResponse = editor.EditValue.ToString()
            };

            object result = XtraInputBox.Show(args);
            if (result == null)
                return false;

            string rangeText = result.ToString().Trim();
            string pattern = @"^\d{4}\s*-\s*\d{4}$";
            if (!Regex.IsMatch(rangeText, pattern))
            {
                XtraMessageBox.Show("格式錯誤！請輸入正確格式：yyyy - yyyy", "錯誤", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return false;
            }

            string[] parts = rangeText.Split('-');
            startYear = Convert.ToInt32(parts[0].Trim());
            endYear = Convert.ToInt32(parts[1].Trim());

            if (startYear > endYear)
            {
                XtraMessageBox.Show("起始年份不能大於結束年份！", "錯誤", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return false;
            }

            return true;
        }

        private List<FuelPhotoReportRow> BuildFuelPhotoReportRows(DateTime startDate, DateTime endDate)
        {
            DateTime queryEnd = endDate.Date.AddDays(1).AddTicks(-1);
            var sellerTypeByTax = (sellerBuyers ?? dt311_SellerBuyerBUS.Instance.GetList())
                .Where(r => !string.IsNullOrWhiteSpace(r.Tax))
                .GroupBy(r => r.Tax)
                .ToDictionary(g => g.Key, g => g.First().Type);

            var invoicesInRange = dt311_InvoiceBUS.Instance.GetListByStartDeptId(idDept2Word, startDate.Date, queryEnd)
                .Where(r => r.IssueDate.HasValue)
                .ToList();

            if (invoicesInRange.Count == 0)
                return new List<FuelPhotoReportRow>();

            var invoiceIds = new HashSet<string>(invoicesInRange.Select(r => r.TransactionID));
            var invoiceItemsByInvoice = dt311_InvoiceItemBUS.Instance.GetList()
                .Where(r => invoiceIds.Contains(r.IdInvoice))
                .GroupBy(r => r.IdInvoice)
                .ToDictionary(g => g.Key, g => g.ToList());

            var fuelInvoices = invoicesInRange
                .Where(invoice => IsFuelInvoiceForPdf(invoice, sellerTypeByTax, invoiceItemsByInvoice))
                .ToList();

            if (fuelInvoices.Count == 0)
                return new List<FuelPhotoReportRow>();

            var quantityByInvoice = fuelInvoices.ToDictionary(
                r => r.TransactionID,
                r => invoiceItemsByInvoice.TryGetValue(r.TransactionID, out List<dt311_InvoiceItem> items)
                    ? CalculateInvoiceFuelQuantity(items) ?? 0m
                    : 0m);

            var firstItemNameByInvoice = fuelInvoices.ToDictionary(
                r => r.TransactionID,
                r => invoiceItemsByInvoice.TryGetValue(r.TransactionID, out List<dt311_InvoiceItem> items)
                    ? items.Select(item => item.DisplayName).FirstOrDefault(name => !string.IsNullOrWhiteSpace(name))
                    : null);

            var vehicles = dt311_VehicleManagementBUS.Instance.GetList()
                .Where(r => !string.IsNullOrWhiteSpace(r.LicensePlate))
                .GroupBy(r => r.LicensePlate)
                .ToDictionary(g => g.Key, g => g.First());

            return fuelInvoices
                .Select(invoice =>
                {
                    vehicles.TryGetValue(invoice.LicensePlate ?? string.Empty, out dt311_VehicleManagement vehicle);
                    quantityByInvoice.TryGetValue(invoice.TransactionID, out decimal quantity);
                    firstItemNameByInvoice.TryGetValue(invoice.TransactionID, out string itemName);

                    return new FuelPhotoReportRow
                    {
                        DeptDisplay = GetFuelReportDeptDisplay(invoice.IdDept),
                        DepartmentCode = invoice.IdDept,
                        OdometerReading = invoice.OdometerReading,
                        LicensePlate = invoice.LicensePlate,
                        VehicleTypeDisplay = GetFuelReportVehicleTypeDisplay(vehicle?.VehicleType),
                        FuelTypeDisplay = GetFuelReportFuelDisplay(vehicle?.FuelType, itemName),
                        IssueDate = invoice.IssueDate.Value,
                        Quantity = quantity,
                        FuelPhotoAttId = invoice.FuelPhotoAttId
                    };
                })
                .OrderBy(r => r.IssueDate)
                .ThenBy(r => r.LicensePlate)
                .ToList();
        }

        private string GetFuelReportDeptDisplay(string invoiceDeptId)
        {
            string prefix = string.IsNullOrWhiteSpace(invoiceDeptId)
                ? idDept2Word
                : invoiceDeptId.Length >= 2 ? invoiceDeptId.Substring(0, 2) : invoiceDeptId;

            return depts?.FirstOrDefault(r => r.Id == prefix)?.DisplayName ?? prefix;
        }

        private string GetFuelReportVehicleTypeDisplay(string vehicleType)
        {
            if (string.IsNullOrWhiteSpace(vehicleType))
                return "車輛";

            string[] parts = vehicleType.Split('/');
            if (parts.Length > 1 && !string.IsNullOrWhiteSpace(parts[1]))
                return parts[1].Trim();

            return vehicleType.Trim();
        }

        private bool IsFuelInvoiceForPdf(
            dt311_Invoice invoice,
            Dictionary<string, string> sellerTypeByTax,
            Dictionary<string, List<dt311_InvoiceItem>> invoiceItemsByInvoice)
        {
            if (invoice == null)
                return false;

            if (sellerTypeByTax.TryGetValue(invoice.SellerTax ?? string.Empty, out string sellerType)
                && sellerType == "xang_dau")
            {
                return true;
            }

            if (invoiceItemsByInvoice.TryGetValue(invoice.TransactionID, out List<dt311_InvoiceItem> items))
            {
                return items.Any(item => IsFuelItemDisplayName(item?.DisplayName));
            }

            return false;
        }

        private bool IsFuelItemDisplayName(string displayName)
        {
            if (string.IsNullOrWhiteSpace(displayName))
                return false;

            string normalized = displayName.Trim().ToLowerInvariant();
            return normalized.Contains("xăng")
                || normalized.Contains("dầu")
                || normalized.Contains("汽油")
                || normalized.Contains("柴油");
        }

        private string GetFuelReportFuelDisplay(string vehicleFuelType, string itemDisplayName)
        {
            if (!string.IsNullOrWhiteSpace(vehicleFuelType))
                return GetFuelCategoryName(vehicleFuelType);

            if (string.IsNullOrWhiteSpace(itemDisplayName))
                return "燃料";

            string normalized = itemDisplayName.Trim().ToLowerInvariant();
            if (normalized.Contains("dầu") || normalized.Contains("柴油"))
                return "柴油";

            if (normalized.Contains("xăng") || normalized.Contains("汽油"))
                return "汽油";

            return "燃料";
        }

        private void ExportFuelPhotoReportPdf(List<FuelPhotoReportRow> reportRows, string outputPath)
        {
            var attachmentIds = reportRows
                .Where(r => r.FuelPhotoAttId.HasValue && r.FuelPhotoAttId.Value > 0)
                .Select(r => r.FuelPhotoAttId.Value)
                .Distinct()
                .ToList();

            var attachmentPathById = dm_AttachmentBUS.Instance.GetListById(attachmentIds)
                .Where(r => !string.IsNullOrWhiteSpace(r.EncryptionName))
                .ToDictionary(r => r.Id, BuildAttachmentPath);

            var entries = reportRows.Select(row => new FuelPhotoReportEntry
            {
                Department = row.DepartmentCode,
                LicensePlate = row.LicensePlate,
                FuelDate = row.IssueDate,
                OdometerReading = row.OdometerReading,
                Quantity = row.Quantity,
                PhotoPath = row.FuelPhotoAttId.HasValue && attachmentPathById.TryGetValue(row.FuelPhotoAttId.Value, out string path) ? path : null
            }).ToList();
            FuelPhotoReportExporter.Export(entries, outputPath, DateTime.Today);
        }

        private void ExportFuelUsageStatisticsExcel(string outputPath, int startYear, int endYear)
        {
            DateTime startDate = new DateTime(startYear, 1, 1);
            DateTime endDate = new DateTime(endYear, 12, 31).AddDays(1).AddTicks(-1);

            var sellerTypeByTax = (sellerBuyers ?? dt311_SellerBuyerBUS.Instance.GetList())
                .Where(r => !string.IsNullOrWhiteSpace(r.Tax))
                .GroupBy(r => r.Tax)
                .ToDictionary(g => g.Key, g => g.First().Type);

            var invoices = dt311_InvoiceBUS.Instance.GetListByStartDeptId(idDept2Word, startDate, endDate)
                .Where(r => r.IssueDate.HasValue && !string.IsNullOrWhiteSpace(r.LicensePlate))
                .ToList();

            if (invoices.Count == 0)
                throw new InvalidOperationException("所選年度區間沒有加油資料。");

            var invoiceIds = new HashSet<string>(invoices.Select(r => r.TransactionID));
            var invoiceItemsByInvoice = dt311_InvoiceItemBUS.Instance.GetList()
                .Where(r => invoiceIds.Contains(r.IdInvoice))
                .GroupBy(r => r.IdInvoice)
                .ToDictionary(g => g.Key, g => g.ToList());

            var fuelInvoices = invoices
                .Where(invoice => IsFuelInvoiceForPdf(invoice, sellerTypeByTax, invoiceItemsByInvoice))
                .ToList();

            if (fuelInvoices.Count == 0)
                throw new InvalidOperationException("所選年度區間沒有加油資料。");

            var quantityByInvoice = fuelInvoices.ToDictionary(
                r => r.TransactionID,
                r => invoiceItemsByInvoice.TryGetValue(r.TransactionID, out List<dt311_InvoiceItem> items)
                    ? CalculateInvoiceFuelQuantity(items) ?? 0m
                    : 0m);

            var firstItemNameByInvoice = fuelInvoices.ToDictionary(
                r => r.TransactionID,
                r => invoiceItemsByInvoice.TryGetValue(r.TransactionID, out List<dt311_InvoiceItem> items)
                    ? items.Select(item => item.DisplayName).FirstOrDefault(name => !string.IsNullOrWhiteSpace(name))
                    : null);

            var vehicles = dt311_VehicleManagementBUS.Instance.GetList()
                .Where(r => !string.IsNullOrWhiteSpace(r.LicensePlate))
                .GroupBy(r => r.LicensePlate)
                .ToDictionary(g => g.Key, g => g.First());

            var sourceRows = fuelInvoices
                .Select(invoice =>
                {
                    vehicles.TryGetValue(invoice.LicensePlate, out dt311_VehicleManagement vehicle);
                    quantityByInvoice.TryGetValue(invoice.TransactionID, out decimal quantity);
                    firstItemNameByInvoice.TryGetValue(invoice.TransactionID, out string itemName);
                    string fuelCategory = GetFuelUsageCategoryName(vehicle?.FuelType, itemName);
                    if (string.IsNullOrWhiteSpace(fuelCategory))
                        return null;

                    return new FuelUsageStatisticRow
                    {
                        FuelCategory = fuelCategory,
                        Year = invoice.IssueDate.Value.Year,
                        Month = invoice.IssueDate.Value.Month,
                        Amount = invoice.TotalAfterVAT ?? 0m,
                        Quantity = quantity
                    };
                })
                .Where(r => r != null)
                .ToList();

            if (sourceRows.Count == 0)
                throw new InvalidOperationException("所選年度區間沒有可分類的汽油/柴油資料。");

            ExcelPackage.LicenseContext = OfficeOpenXml.LicenseContext.NonCommercial;
            using (ExcelPackage package = new ExcelPackage())
            {
                BuildFuelUsageWorksheet(package, "汽油", sourceRows.Where(r => r.FuelCategory == "汽油").ToList(), startYear, endYear);
                BuildFuelUsageWorksheet(package, "柴油", sourceRows.Where(r => r.FuelCategory == "柴油").ToList(), startYear, endYear);
                package.SaveAs(new FileInfo(outputPath));
            }
        }

        private void BuildFuelUsageWorksheet(ExcelPackage package, string sheetName, List<FuelUsageStatisticRow> rows, int startYear, int endYear)
        {
            var worksheet = package.Workbook.Worksheets.Add(sheetName);
            string deptDisplay = GetFuelReportDeptDisplay(idDept2Word);
            int tableTitleRow = 23;
            int tableHeaderRow = 24;
            int currentRow = 25;

            worksheet.View.ShowGridLines = false;
            worksheet.Cells["B2:O2"].Merge = true;
            worksheet.Cells["B2"].Value = $"{deptDisplay}{sheetName}年度使用集總表";
            worksheet.Cells["B2"].Style.Font.Bold = true;
            worksheet.Cells["B2"].Style.Font.Size = 16;
            worksheet.Cells["B2"].Style.HorizontalAlignment = ExcelHorizontalAlignment.Center;
            worksheet.Cells["B2"].Style.VerticalAlignment = ExcelVerticalAlignment.Center;

            worksheet.Cells[tableTitleRow, 3, tableTitleRow, 15].Merge = true;
            worksheet.Cells[tableTitleRow, 3].Value = $"{sheetName}每月費用暨用量總表";
            using (var tableTitleRange = worksheet.Cells[tableTitleRow, 3, tableTitleRow, 15])
            {
                tableTitleRange.Style.Font.Bold = true;
                tableTitleRange.Style.Font.Size = 11;
                tableTitleRange.Style.HorizontalAlignment = ExcelHorizontalAlignment.Center;
                tableTitleRange.Style.VerticalAlignment = ExcelVerticalAlignment.Center;
                tableTitleRange.Style.Fill.PatternType = ExcelFillStyle.Solid;
                tableTitleRange.Style.Fill.BackgroundColor.SetColor(Color.FromArgb(198, 224, 180));
                tableTitleRange.Style.Border.Top.Style = ExcelBorderStyle.Thin;
                tableTitleRange.Style.Border.Bottom.Style = ExcelBorderStyle.Thin;
                tableTitleRange.Style.Border.Left.Style = ExcelBorderStyle.Thin;
                tableTitleRange.Style.Border.Right.Style = ExcelBorderStyle.Thin;
            }

            worksheet.Cells[tableHeaderRow, 1].Value = string.Empty;
            worksheet.Cells[tableHeaderRow, 2].Value = "年";
            for (int month = 1; month <= 12; month++)
            {
                worksheet.Cells[tableHeaderRow, month + 2].Value = $"{month}月";
            }
            worksheet.Cells[tableHeaderRow, 15].Value = "月平均";

            using (var headerRange = worksheet.Cells[tableHeaderRow, 1, tableHeaderRow, 15])
            {
                headerRange.Style.Font.Bold = true;
                headerRange.Style.HorizontalAlignment = ExcelHorizontalAlignment.Center;
                headerRange.Style.VerticalAlignment = ExcelVerticalAlignment.Center;
                headerRange.Style.Fill.PatternType = ExcelFillStyle.Solid;
                headerRange.Style.Fill.BackgroundColor.SetColor(Color.FromArgb(226, 239, 218));
                headerRange.Style.Border.Top.Style = ExcelBorderStyle.Thin;
                headerRange.Style.Border.Bottom.Style = ExcelBorderStyle.Thin;
                headerRange.Style.Border.Left.Style = ExcelBorderStyle.Thin;
                headerRange.Style.Border.Right.Style = ExcelBorderStyle.Thin;
            }

            List<int> usdRows = new List<int>();
            for (int year = startYear; year <= endYear; year++)
            {
                int usdRow = currentRow;
                int literRow = currentRow + 1;
                usdRows.Add(usdRow);

                worksheet.Cells[usdRow, 1].Value = "USD";
                worksheet.Cells[literRow, 1].Value = "公升";
                worksheet.Cells[usdRow, 2, literRow, 2].Merge = true;
                worksheet.Cells[usdRow, 2].Value = $"{year}年";
                worksheet.Cells[usdRow, 2].Style.HorizontalAlignment = ExcelHorizontalAlignment.Center;
                worksheet.Cells[usdRow, 2].Style.VerticalAlignment = ExcelVerticalAlignment.Center;

                for (int month = 1; month <= 12; month++)
                {
                    decimal amount = rows
                        .Where(r => r.Year == year && r.Month == month)
                        .Sum(r => r.Amount);
                    decimal quantity = rows
                        .Where(r => r.Year == year && r.Month == month)
                        .Sum(r => r.Quantity);

                    worksheet.Cells[usdRow, month + 2].Value = amount;
                    worksheet.Cells[literRow, month + 2].Value = quantity;
                    worksheet.Cells[usdRow, month + 2].Style.Numberformat.Format = "0.##";
                    worksheet.Cells[literRow, month + 2].Style.Numberformat.Format = "0.####";
                }

                worksheet.Cells[usdRow, 15].Formula = $"AVERAGE(C{usdRow}:N{usdRow})";
                worksheet.Cells[literRow, 15].Formula = $"AVERAGE(C{literRow}:N{literRow})";
                worksheet.Cells[usdRow, 15].Style.Numberformat.Format = "0.##";
                worksheet.Cells[literRow, 15].Style.Numberformat.Format = "0.####";

                using (var rowRange = worksheet.Cells[usdRow, 1, literRow, 15])
                {
                    rowRange.Style.Border.Top.Style = ExcelBorderStyle.Thin;
                    rowRange.Style.Border.Bottom.Style = ExcelBorderStyle.Thin;
                    rowRange.Style.Border.Left.Style = ExcelBorderStyle.Thin;
                    rowRange.Style.Border.Right.Style = ExcelBorderStyle.Thin;
                    rowRange.Style.VerticalAlignment = ExcelVerticalAlignment.Center;
                    rowRange.Style.HorizontalAlignment = ExcelHorizontalAlignment.Center;
                }

                currentRow += 2;
            }

            worksheet.Column(1).Width = 8;
            worksheet.Column(2).Width = 10;
            for (int col = 3; col <= 15; col++)
            {
                worksheet.Column(col).Width = 10;
            }

            var chart = worksheet.Drawings.AddChart($"chart_{sheetName}", eChartType.ColumnClustered) as ExcelBarChart;
            chart.Title.Text = $"{deptDisplay}{sheetName}費用年度比較";
            chart.SetPosition(3, 0, 2, 0);
            chart.SetSize(980, 430);
            chart.YAxis.Title.Text = "USD";
            chart.XAxis.Title.Text = string.Empty;
            chart.Legend.Position = eLegendPosition.Right;
            chart.Legend.Border.Width = 0;
            chart.Legend.Font.Size = 10;

            var xRange = worksheet.Cells[tableHeaderRow, 3, tableHeaderRow, 14];
            foreach (int usdRow in usdRows)
            {
                var series = (ExcelBarChartSerie)chart.Series.Add(worksheet.Cells[usdRow, 3, usdRow, 14], xRange);
                series.Header = worksheet.Cells[usdRow, 2].Value?.ToString();
                series.DataLabel.ShowValue = true;
                series.DataLabel.Position = eLabelPosition.OutEnd;
            }

            worksheet.Row(2).Height = 24;
            worksheet.Row(tableTitleRow).Height = 20;
            worksheet.View.FreezePanes(tableHeaderRow + 1, 3);
        }

        private string GetFuelUsageCategoryName(string vehicleFuelType, string itemDisplayName)
        {
            if (!string.IsNullOrWhiteSpace(vehicleFuelType))
                return GetFuelCategoryName(vehicleFuelType);

            if (string.IsNullOrWhiteSpace(itemDisplayName))
                return null;

            string normalized = itemDisplayName.Trim().ToLowerInvariant();
            if (normalized.Contains("dầu") || normalized.Contains("柴油"))
                return "柴油";
            if (normalized.Contains("xăng") || normalized.Contains("汽油"))
                return "汽油";

            return null;
        }

        private string GetFuelCategoryName(string fuelType)
        {
            return IsGasolineFuelType(fuelType) ? "汽油" : "柴油";
        }

        private bool IsGasolineFuelType(string fuelType)
        {
            if (string.IsNullOrWhiteSpace(fuelType))
                return false;

            string normalized = fuelType.Trim().ToLowerInvariant();
            return normalized.Contains("xăng") || normalized.Contains("汽");
        }
    }
}
