using DevExpress.Utils;
using DevExpress.XtraBars;
using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;
using DevExpress.XtraEditors.Repository;
using DevExpress.XtraLayout;
using DevExpress.XtraLayout.Utils;
using KnowledgeSystem.Helpers;
using System.ComponentModel;
using System.Drawing;
using System.Globalization;
using System.Windows.Forms;

namespace KnowledgeSystem.Views._03_DepartmentManage._12_WireRodEmployeeEval
{
    partial class f312_ExportPeriod
    {
        private IContainer components;
        private BarManager barManager;
        private Bar commandBar;
        private BarButtonItem btnExport;
        private BarButtonItem btnCancel;
        private BarDockControl barDockControlTop;
        private BarDockControl barDockControlBottom;
        private BarDockControl barDockControlLeft;
        private BarDockControl barDockControlRight;
        private LayoutControl layout;
        private LayoutControlGroup root;
        private DateEdit startMonthEdit;
        private DateEdit endMonthEdit;
        private LayoutControlItem startMonthItem;
        private LayoutControlItem endMonthItem;

        protected override void Dispose(bool disposing)
        {
            if (disposing && components != null)
            {
                components.Dispose();
            }

            base.Dispose(disposing);
        }

        private void InitializeComponent()
        {
            this.components = new Container();
            this.barManager = new BarManager(this.components);
            this.commandBar = new Bar();
            this.btnExport = new BarButtonItem();
            this.btnCancel = new BarButtonItem();
            this.barDockControlTop = new BarDockControl();
            this.barDockControlBottom = new BarDockControl();
            this.barDockControlLeft = new BarDockControl();
            this.barDockControlRight = new BarDockControl();
            this.layout = new LayoutControl();
            this.root = new LayoutControlGroup();
            this.startMonthEdit = new DateEdit();
            this.endMonthEdit = new DateEdit();
            this.startMonthItem = new LayoutControlItem();
            this.endMonthItem = new LayoutControlItem();
            ((ISupportInitialize)(this.barManager)).BeginInit();
            ((ISupportInitialize)(this.layout)).BeginInit();
            this.layout.SuspendLayout();
            ((ISupportInitialize)(this.startMonthEdit.Properties)).BeginInit();
            ((ISupportInitialize)(this.endMonthEdit.Properties)).BeginInit();
            ((ISupportInitialize)(this.root)).BeginInit();
            ((ISupportInitialize)(this.startMonthItem)).BeginInit();
            ((ISupportInitialize)(this.endMonthItem)).BeginInit();
            this.SuspendLayout();

            this.barManager.Bars.AddRange(new Bar[] { this.commandBar });
            this.barManager.DockControls.Add(this.barDockControlTop);
            this.barManager.DockControls.Add(this.barDockControlBottom);
            this.barManager.DockControls.Add(this.barDockControlLeft);
            this.barManager.DockControls.Add(this.barDockControlRight);
            this.barManager.Form = this;
            this.barManager.Items.AddRange(new BarItem[] { this.btnExport, this.btnCancel });
            this.barManager.MainMenu = this.commandBar;
            this.barManager.MaxItemId = 2;

            this.commandBar.BarAppearance.Normal.Font = new Font("Microsoft JhengHei UI", 14.25F);
            this.commandBar.BarAppearance.Normal.ForeColor = Color.Black;
            this.commandBar.BarAppearance.Normal.Options.UseFont = true;
            this.commandBar.BarAppearance.Normal.Options.UseForeColor = true;
            this.commandBar.BarAppearance.Hovered.Font = new Font("Microsoft JhengHei UI", 14.25F);
            this.commandBar.BarAppearance.Hovered.ForeColor = Color.Black;
            this.commandBar.BarAppearance.Hovered.Options.UseFont = true;
            this.commandBar.BarAppearance.Hovered.Options.UseForeColor = true;
            this.commandBar.BarAppearance.Pressed.Font = new Font("Microsoft JhengHei UI", 14.25F);
            this.commandBar.BarAppearance.Pressed.ForeColor = Color.Black;
            this.commandBar.BarAppearance.Pressed.Options.UseFont = true;
            this.commandBar.BarAppearance.Pressed.Options.UseForeColor = true;
            this.commandBar.BarAppearance.Disabled.Font = new Font("Microsoft JhengHei UI", 12F);
            this.commandBar.BarAppearance.Disabled.Options.UseFont = true;
            this.commandBar.BarName = "匯出工具列";
            this.commandBar.CanDockStyle = BarCanDockStyle.Top;
            this.commandBar.DockStyle = BarDockStyle.Top;
            this.commandBar.LinksPersistInfo.AddRange(new LinkPersistInfo[]
            {
                new LinkPersistInfo(this.btnExport),
                new LinkPersistInfo(this.btnCancel)
            });
            this.commandBar.OptionsBar.AllowQuickCustomization = false;
            this.commandBar.OptionsBar.DrawDragBorder = false;
            this.commandBar.OptionsBar.MultiLine = true;
            this.commandBar.OptionsBar.UseWholeRow = true;

            this.btnExport.Caption = "匯出";
            this.btnExport.Id = 0;
            this.btnExport.ImageOptions.SvgImage = TPSvgimages.Excel;
            this.btnExport.ImageOptions.SvgImageSize = new Size(32, 32);
            this.btnExport.Name = "btnExport";
            this.btnExport.PaintStyle = BarItemPaintStyle.CaptionGlyph;
            this.btnExport.ItemClick += this.Export_ItemClick;

            this.btnCancel.Caption = "取消";
            this.btnCancel.Id = 1;
            this.btnCancel.ImageOptions.SvgImage = TPSvgimages.Cancel;
            this.btnCancel.ImageOptions.SvgImageSize = new Size(32, 32);
            this.btnCancel.Name = "btnCancel";
            this.btnCancel.PaintStyle = BarItemPaintStyle.CaptionGlyph;
            this.btnCancel.ItemClick += this.Cancel_ItemClick;

            this.barDockControlTop.CausesValidation = false;
            this.barDockControlTop.Dock = DockStyle.Top;
            this.barDockControlTop.Manager = this.barManager;

            this.barDockControlBottom.CausesValidation = false;
            this.barDockControlBottom.Dock = DockStyle.Bottom;
            this.barDockControlBottom.Manager = this.barManager;

            this.barDockControlLeft.CausesValidation = false;
            this.barDockControlLeft.Dock = DockStyle.Left;
            this.barDockControlLeft.Manager = this.barManager;

            this.barDockControlRight.CausesValidation = false;
            this.barDockControlRight.Dock = DockStyle.Right;
            this.barDockControlRight.Manager = this.barManager;

            this.layout.AllowCustomization = false;
            this.layout.Controls.Add(this.startMonthEdit);
            this.layout.Controls.Add(this.endMonthEdit);
            this.layout.Dock = DockStyle.Fill;
            this.layout.Name = "layout";
            this.layout.Root = this.root;

            this.startMonthEdit.MenuManager = this.barManager;
            this.startMonthEdit.Properties.Appearance.Font = new Font("Microsoft JhengHei UI", 14.25F);
            this.startMonthEdit.Properties.Appearance.ForeColor = Color.Black;
            this.startMonthEdit.Properties.Appearance.Options.UseFont = true;
            this.startMonthEdit.Properties.Appearance.Options.UseForeColor = true;
            this.startMonthEdit.Properties.AppearanceDropDown.Font = new Font("Microsoft JhengHei UI", 14.25F);
            this.startMonthEdit.Properties.AppearanceDropDown.ForeColor = Color.Black;
            this.startMonthEdit.Properties.AppearanceDropDown.Options.UseFont = true;
            this.startMonthEdit.Properties.AppearanceDropDown.Options.UseForeColor = true;
            this.startMonthEdit.Properties.AllowNullInput = DefaultBoolean.False;
            this.startMonthEdit.Properties.Buttons.Add(new EditorButton(ButtonPredefines.Combo));
            this.startMonthEdit.Properties.CalendarDateTimeFormatInfo = new CultureInfo("zh-TW").DateTimeFormat;
            this.startMonthEdit.Properties.CalendarTimeProperties.Buttons.Add(new EditorButton(ButtonPredefines.Combo));
            this.startMonthEdit.Properties.CalendarView = CalendarView.Vista;
            this.startMonthEdit.Properties.DisplayFormat.FormatString = "MM/yyyy";
            this.startMonthEdit.Properties.DisplayFormat.FormatType = FormatType.DateTime;
            this.startMonthEdit.Properties.EditFormat.FormatString = "MM/yyyy";
            this.startMonthEdit.Properties.EditFormat.FormatType = FormatType.DateTime;
            this.startMonthEdit.Properties.Mask.Culture = new CultureInfo("zh-TW");
            this.startMonthEdit.Properties.Mask.EditMask = "MM/yyyy";
            this.startMonthEdit.Properties.Mask.UseMaskAsDisplayFormat = true;
            this.startMonthEdit.Properties.ShowClear = false;
            this.startMonthEdit.Properties.ShowToday = false;
            this.startMonthEdit.Properties.TextEditStyle = TextEditStyles.Standard;
            this.startMonthEdit.Properties.VistaCalendarViewStyle = VistaCalendarViewStyle.YearView;
            this.startMonthEdit.Properties.VistaDisplayMode = DefaultBoolean.True;
            this.startMonthEdit.Name = "startMonthEdit";
            this.startMonthEdit.StyleController = this.layout;
            this.startMonthEdit.TabIndex = 0;

            this.endMonthEdit.MenuManager = this.barManager;
            this.endMonthEdit.Properties.Appearance.Font = new Font("Microsoft JhengHei UI", 14.25F);
            this.endMonthEdit.Properties.Appearance.ForeColor = Color.Black;
            this.endMonthEdit.Properties.Appearance.Options.UseFont = true;
            this.endMonthEdit.Properties.Appearance.Options.UseForeColor = true;
            this.endMonthEdit.Properties.AppearanceDropDown.Font = new Font("Microsoft JhengHei UI", 14.25F);
            this.endMonthEdit.Properties.AppearanceDropDown.ForeColor = Color.Black;
            this.endMonthEdit.Properties.AppearanceDropDown.Options.UseFont = true;
            this.endMonthEdit.Properties.AppearanceDropDown.Options.UseForeColor = true;
            this.endMonthEdit.Properties.AllowNullInput = DefaultBoolean.False;
            this.endMonthEdit.Properties.Buttons.Add(new EditorButton(ButtonPredefines.Combo));
            this.endMonthEdit.Properties.CalendarDateTimeFormatInfo = new CultureInfo("zh-TW").DateTimeFormat;
            this.endMonthEdit.Properties.CalendarTimeProperties.Buttons.Add(new EditorButton(ButtonPredefines.Combo));
            this.endMonthEdit.Properties.CalendarView = CalendarView.Vista;
            this.endMonthEdit.Properties.DisplayFormat.FormatString = "MM/yyyy";
            this.endMonthEdit.Properties.DisplayFormat.FormatType = FormatType.DateTime;
            this.endMonthEdit.Properties.EditFormat.FormatString = "MM/yyyy";
            this.endMonthEdit.Properties.EditFormat.FormatType = FormatType.DateTime;
            this.endMonthEdit.Properties.Mask.Culture = new CultureInfo("zh-TW");
            this.endMonthEdit.Properties.Mask.EditMask = "MM/yyyy";
            this.endMonthEdit.Properties.Mask.UseMaskAsDisplayFormat = true;
            this.endMonthEdit.Properties.ShowClear = false;
            this.endMonthEdit.Properties.ShowToday = false;
            this.endMonthEdit.Properties.TextEditStyle = TextEditStyles.Standard;
            this.endMonthEdit.Properties.VistaCalendarViewStyle = VistaCalendarViewStyle.YearView;
            this.endMonthEdit.Properties.VistaDisplayMode = DefaultBoolean.True;
            this.endMonthEdit.Name = "endMonthEdit";
            this.endMonthEdit.StyleController = this.layout;
            this.endMonthEdit.TabIndex = 1;

            this.root.EnableIndentsWithoutBorders = DefaultBoolean.True;
            this.root.GroupBordersVisible = false;
            this.root.Items.AddRange(new BaseLayoutItem[] { this.startMonthItem, this.endMonthItem });
            this.root.LayoutMode = LayoutMode.Table;
            this.root.Name = "root";
            this.root.OptionsItemText.TextToControlDistance = 4;
            this.root.OptionsTableLayoutGroup.ColumnDefinitions.Clear();
            this.root.OptionsTableLayoutGroup.ColumnDefinitions.Add(new ColumnDefinition { SizeType = SizeType.Percent, Width = 100 });
            this.root.OptionsTableLayoutGroup.RowDefinitions.Clear();
            this.root.OptionsTableLayoutGroup.RowDefinitions.Add(new RowDefinition { SizeType = SizeType.Percent, Height = 50 });
            this.root.OptionsTableLayoutGroup.RowDefinitions.Add(new RowDefinition { SizeType = SizeType.Percent, Height = 50 });
            this.root.Padding = new DevExpress.XtraLayout.Utils.Padding(10);

            this.startMonthItem.AllowHtmlStringInCaption = true;
            this.startMonthItem.AppearanceItemCaption.Font = new Font("Microsoft JhengHei UI", 14.25F);
            this.startMonthItem.AppearanceItemCaption.ForeColor = Color.Black;
            this.startMonthItem.AppearanceItemCaption.Options.UseFont = true;
            this.startMonthItem.AppearanceItemCaption.Options.UseForeColor = true;
            this.startMonthItem.AppearanceItemCaptionDisabled.ForeColor = Color.Black;
            this.startMonthItem.AppearanceItemCaptionDisabled.Options.UseForeColor = true;
            this.startMonthItem.Control = this.startMonthEdit;
            this.startMonthItem.Name = "startMonthItem";
            this.startMonthItem.OptionsTableLayoutItem.RowIndex = 0;
            this.startMonthItem.Padding = new DevExpress.XtraLayout.Utils.Padding(2);
            this.startMonthItem.Text = "起始月份<color=red>*</color>";
            this.startMonthItem.TextAlignMode = TextAlignModeItem.AutoSize;
            this.startMonthItem.TextToControlDistance = 4;

            this.endMonthItem.AllowHtmlStringInCaption = true;
            this.endMonthItem.AppearanceItemCaption.Font = new Font("Microsoft JhengHei UI", 14.25F);
            this.endMonthItem.AppearanceItemCaption.ForeColor = Color.Black;
            this.endMonthItem.AppearanceItemCaption.Options.UseFont = true;
            this.endMonthItem.AppearanceItemCaption.Options.UseForeColor = true;
            this.endMonthItem.AppearanceItemCaptionDisabled.ForeColor = Color.Black;
            this.endMonthItem.AppearanceItemCaptionDisabled.Options.UseForeColor = true;
            this.endMonthItem.Control = this.endMonthEdit;
            this.endMonthItem.Name = "endMonthItem";
            this.endMonthItem.OptionsTableLayoutItem.RowIndex = 1;
            this.endMonthItem.Padding = new DevExpress.XtraLayout.Utils.Padding(2);
            this.endMonthItem.Text = "結束月份<color=red>*</color>";
            this.endMonthItem.TextAlignMode = TextAlignModeItem.AutoSize;
            this.endMonthItem.TextToControlDistance = 4;

            this.Appearance.BackColor = Color.FromArgb(244, 244, 244);
            this.Appearance.Options.UseBackColor = true;
            this.AutoScaleDimensions = new SizeF(7F, 14F);
            this.AutoScaleMode = AutoScaleMode.Font;
            this.ClientSize = new Size(316, 154);
            this.Controls.Add(this.layout);
            this.Controls.Add(this.barDockControlLeft);
            this.Controls.Add(this.barDockControlRight);
            this.Controls.Add(this.barDockControlBottom);
            this.Controls.Add(this.barDockControlTop);
            this.FormBorderStyle = FormBorderStyle.FixedToolWindow;
            this.MaximizeBox = false;
            this.MinimizeBox = false;
            this.Name = "f312_ExportPeriod";
            this.StartPosition = FormStartPosition.CenterParent;
            this.Text = "匯出考試成績";
            ((ISupportInitialize)(this.barManager)).EndInit();
            ((ISupportInitialize)(this.layout)).EndInit();
            this.layout.ResumeLayout(false);
            ((ISupportInitialize)(this.startMonthEdit.Properties)).EndInit();
            ((ISupportInitialize)(this.endMonthEdit.Properties)).EndInit();
            ((ISupportInitialize)(this.root)).EndInit();
            ((ISupportInitialize)(this.startMonthItem)).EndInit();
            ((ISupportInitialize)(this.endMonthItem)).EndInit();
            this.ResumeLayout(false);
            this.PerformLayout();
        }
    }
}
