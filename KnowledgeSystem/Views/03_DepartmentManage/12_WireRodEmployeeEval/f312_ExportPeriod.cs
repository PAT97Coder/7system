using DevExpress.XtraBars;
using DevExpress.XtraEditors;
using DevExpress.XtraLayout;
using DevExpress.XtraLayout.Utils;
using KnowledgeSystem.Helpers;
using System;
using System.ComponentModel;
using System.Drawing;
using System.Globalization;
using System.Windows.Forms;

namespace KnowledgeSystem.Views._03_DepartmentManage._12_WireRodEmployeeEval
{
    public sealed class f312_ExportPeriod : XtraForm
    {
        private readonly IContainer components = new Container();
        private readonly DateEdit start = new DateEdit();
        private readonly DateEdit end = new DateEdit();
        public DateTime FromMonth => new DateTime(start.DateTime.Year, start.DateTime.Month, 1);
        public DateTime ToMonth => new DateTime(end.DateTime.Year, end.DateTime.Month, 1);

        public f312_ExportPeriod()
        {
            // Use the same top-docked command bar and content layout as f312_SettingExam.
            SuspendLayout();
            var layout = new LayoutControl { Dock = DockStyle.Fill, AllowCustomization = false, Name = "layout" };
            var root = new LayoutControlGroup { Name = "root", GroupBordersVisible = false,
                EnableIndentsWithoutBorders = DevExpress.Utils.DefaultBoolean.True,
                Padding = new DevExpress.XtraLayout.Utils.Padding(10), LayoutMode = LayoutMode.Table };
            ((ISupportInitialize)layout).BeginInit(); ((ISupportInitialize)root).BeginInit();
            layout.Root = root;
            root.OptionsTableLayoutGroup.ColumnDefinitions.Clear();
            root.OptionsTableLayoutGroup.RowDefinitions.Clear();
            root.OptionsTableLayoutGroup.ColumnDefinitions.Add(new ColumnDefinition { SizeType = SizeType.Percent, Width = 100 });
            foreach (int height in new[] { 38, 38 })
                root.OptionsTableLayoutGroup.RowDefinitions.Add(new RowDefinition { SizeType = SizeType.Absolute, Height = height });
            root.OptionsTableLayoutGroup.RowDefinitions.Add(new RowDefinition { SizeType = SizeType.Percent, Height = 100 });

            var manager = new BarManager(components) { Form = this };
            ((ISupportInitialize)manager).BeginInit();
            var dock = new BarDockControl { Manager = manager, Name = "toolbarDock", Dock = DockStyle.Top };
            var bottom = new BarDockControl { Manager = manager, Dock = DockStyle.Bottom };
            var left = new BarDockControl { Manager = manager, Dock = DockStyle.Left };
            var right = new BarDockControl { Manager = manager, Dock = DockStyle.Right };
            foreach (var control in new[] { dock, bottom, left, right }) manager.DockControls.Add(control);
            var bar = new Bar { BarName = "匯出工具列", DockStyle = BarDockStyle.Top };
            manager.Bars.Add(bar);
            var export = new BarButtonItem(manager, "匯出") { Name = "btnExport", Id = 0 };
            var cancel = new BarButtonItem(manager, "取消") { Name = "btnCancel", Id = 1 };
            export.ImageOptions.SvgImage = TPSvgimages.Excel;
            cancel.ImageOptions.SvgImage = TPSvgimages.Cancel;
            bar.LinksPersistInfo.AddRange(new[] { new LinkPersistInfo(export), new LinkPersistInfo(cancel, true) });
            Exam312Ui.StyleBar(bar); Exam312Ui.StyleButton(export); Exam312Ui.StyleButton(cancel);
            export.ItemClick += (s,e) => Confirm();
            cancel.ItemClick += (s,e) => { DialogResult = DialogResult.Cancel; Close(); };

            var font = new Font("Microsoft JhengHei UI", 14.25F);
            int index = 1;
            foreach (var editor in new[] { start, end })
            {
                ((ISupportInitialize)editor.Properties).BeginInit();
                editor.Name = index == 1 ? "startMonthEdit" : "endMonthEdit";
                editor.StyleController = layout; editor.MenuManager = manager;
                editor.Properties.Appearance.Font = font; editor.Properties.Appearance.Options.UseFont = true;
                editor.Properties.AppearanceDropDown.Font = font; editor.Properties.AppearanceDropDown.Options.UseFont = true;
                editor.Properties.AllowNullInput = DevExpress.Utils.DefaultBoolean.False;
                editor.Properties.TextEditStyle = DevExpress.XtraEditors.Controls.TextEditStyles.Standard;
                editor.Properties.CalendarDateTimeFormatInfo = CultureInfo.GetCultureInfo("vi-VN").DateTimeFormat;
                editor.Properties.Mask.Culture = CultureInfo.GetCultureInfo("vi-VN");
                editor.Properties.ShowToday = false;
                editor.Properties.ShowClear = false;
                editor.Properties.Buttons.Add(new DevExpress.XtraEditors.Controls.EditorButton(DevExpress.XtraEditors.Controls.ButtonPredefines.Combo));
                editor.Properties.CalendarTimeProperties.Buttons.Add(new DevExpress.XtraEditors.Controls.EditorButton(DevExpress.XtraEditors.Controls.ButtonPredefines.Combo));
                editor.Properties.Mask.EditMask = "MM/yyyy";
                editor.Properties.Mask.UseMaskAsDisplayFormat = true;
                editor.Properties.DisplayFormat.FormatType = DevExpress.Utils.FormatType.DateTime;
                editor.Properties.DisplayFormat.FormatString = "MM/yyyy";
                editor.Properties.EditFormat.FormatType = DevExpress.Utils.FormatType.DateTime;
                editor.Properties.EditFormat.FormatString = "MM/yyyy";
                editor.Properties.CalendarView = DevExpress.XtraEditors.Repository.CalendarView.Vista;
                editor.Properties.VistaDisplayMode = DevExpress.Utils.DefaultBoolean.True;
                editor.Properties.VistaCalendarViewStyle = DevExpress.XtraEditors.VistaCalendarViewStyle.YearView;
                editor.DateTime = index == 1 ? new DateTime(DateTime.Today.Year, 1, 1) : new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);
                layout.Controls.Add(editor);
                var item = new LayoutControlItem { Name = index == 1 ? "startMonthItem" : "endMonthItem", Control = editor,
                    Text = index == 1 ? "起始月份" : "結束月份" };
                item.AppearanceItemCaption.Font = font; item.AppearanceItemCaption.Options.UseFont = true;
                item.OptionsTableLayoutItem.RowIndex = index++ - 1;
                root.AddItem(item);
                ((ISupportInitialize)editor.Properties).EndInit();
            }
            var space = new EmptySpaceItem { Name = "remainingSpace" };
            space.OptionsTableLayoutItem.RowIndex = 2; root.AddItem(space);
            var divider = new Panel { Name = "toolbarDivider", Dock = DockStyle.Top, Height = 1, BackColor = Color.Black };
            Controls.AddRange(new Control[] { layout, divider, dock, bottom, left, right });
            layout.BringToFront();
            AutoScaleDimensions = new SizeF(7F, 14F); AutoScaleMode = AutoScaleMode.Font;
            ClientSize = new Size(340, 160); FormBorderStyle = FormBorderStyle.FixedToolWindow;
            MaximizeBox = MinimizeBox = false; StartPosition = FormStartPosition.CenterParent;
            Name = "f312_ExportPeriod"; Text = "匯出考試成績";
            ((ISupportInitialize)manager).EndInit(); ((ISupportInitialize)root).EndInit(); ((ISupportInitialize)layout).EndInit();
            ResumeLayout(false); PerformLayout();
        }

        private void Confirm()
        {
            if (!ValidateChildren()) return;
            if (start.EditValue == null || end.EditValue == null || FromMonth > ToMonth)
            {
                MsgTP.MsgError("請選擇有效月份，起始月份不可晚於結束月份。");
                start.Focus(); return;
            }
            DialogResult = DialogResult.OK; Close();
        }
        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            if (keyData == Keys.Escape) { DialogResult = DialogResult.Cancel; Close(); return true; }
            if (keyData == Keys.Enter && !start.IsPopupOpen && !end.IsPopupOpen) { Confirm(); return true; }
            return base.ProcessCmdKey(ref msg, keyData);
        }
        protected override void Dispose(bool disposing)
        {
            if (disposing) components.Dispose();
            base.Dispose(disposing);
        }
    }
}
