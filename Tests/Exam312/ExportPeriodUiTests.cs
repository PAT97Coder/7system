using System;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Windows.Forms;
using DevExpress.XtraBars;
using DevExpress.XtraEditors;
using DevExpress.XtraLayout;
using KnowledgeSystem.Views._03_DepartmentManage._12_WireRodEmployeeEval;

class ExportPeriodUiTests
{
    [STAThread]
    static void Main(string[] args)
    {
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        WindowsFormsSettings.ScrollUIMode = ScrollUIMode.Fluent;

        using (var form = new f312_ExportPeriod())
        {
            form.Show(); Application.DoEvents();
            var layout = form.Controls.OfType<LayoutControl>().Single();
            var edits = layout.Controls.OfType<DateEdit>().OrderBy(e=>e.Name).ToArray();
            if(edits.Length!=2 || edits.Any(e=>e.Properties.Appearance.Font.Size!=14.25f)) throw new Exception("Editors not styled");
            if(layout.Controls.OfType<DateTimePicker>().Any() || layout.Controls.OfType<Button>().Any()) throw new Exception("Legacy controls remain");
            var start=edits.Single(e=>e.Name=="startMonthEdit");
            var end=edits.Single(e=>e.Name=="endMonthEdit");
            if(layout.VerticalScroll.Visible || layout.HorizontalScroll.Visible
                || end.Bottom+layout.Root.Padding.Bottom>layout.ClientSize.Height)
                throw new Exception($"Month fields require scrolling or consume their bottom padding: {end.Bottom}/{layout.ClientSize.Height}");
            var items=layout.Root.Items.OfType<LayoutControlItem>().ToArray();
            if(layout.Root.OptionsTableLayoutGroup.ColumnDefinitions.Count!=1 || layout.Root.OptionsTableLayoutGroup.RowDefinitions.Count!=2
                || layout.Root.Padding.Left<8 || items.Length!=2
                || items.Any(item=>item.Padding.Left!=2 || item.TextToControlDistance!=4 || !item.AllowHtmlStringInCaption)
                || edits.Any(e=>e.Width<140 || e.Properties.Buttons.Count==0 || !layout.ClientRectangle.Contains(e.Bounds))
                || start.Left!=end.Left || start.Right!=end.Right || start.Bottom>end.Top)
                throw new Exception($"Month controls do not fit the standard layout: root padding {layout.Root.Padding.Left}, "
                    + $"grid {layout.Root.OptionsTableLayoutGroup.ColumnDefinitions.Count}x{layout.Root.OptionsTableLayoutGroup.RowDefinitions.Count}, "
                    + $"layout bounds {layout.ClientRectangle}, start {start.Bounds}, end {end.Bounds}, "
                    + $"items {string.Join(", ", items.Select(item => $"{item.Padding.Left}/{item.TextToControlDistance}/{item.AllowHtmlStringInCaption}"))}");
            if(form.ClientSize.Width>400 || edits.Any(e=>e.Properties.CalendarDateTimeFormatInfo.MonthNames[0]
                !=System.Globalization.CultureInfo.GetCultureInfo("zh-TW").DateTimeFormat.MonthNames[0]
                || e.Properties.Mask.Culture.Name!="zh-TW" || e.Properties.AppearanceDropDown.Font.Size!=14.25f)
                || form.Appearance.BackColor!=Color.FromArgb(244,244,244) || form.FormBorderStyle!=FormBorderStyle.FixedToolWindow)
                throw new Exception("Compact window or Traditional Chinese calendar incorrect");
            start.Focus(); start.Text="12/2025"; end.Focus(); Application.DoEvents();
            end.Text="03/2027"; start.Focus(); form.ValidateChildren(); Application.DoEvents();
            if(form.FromMonth!=new DateTime(2025,12,1) || form.ToMonth!=new DateTime(2027,3,1)) throw new Exception("Month normalization failed");
            var dock=form.Controls.OfType<BarDockControl>().Single(d=>d.Dock==DockStyle.Top);
            var commandBar=dock.Manager.MainMenu;
            var buttons=dock.Manager.Items.OfType<BarButtonItem>().ToArray();
            if(buttons.Length!=2 || dock.Height<32 || !commandBar.OptionsBar.UseWholeRow || commandBar.OptionsBar.DrawDragBorder
                || buttons.Any(button=>button.PaintStyle!=BarItemPaintStyle.CaptionGlyph
                    || button.ImageOptions.SvgImageSize!=new Size(32,32)))
                throw new Exception("Command bar does not match the standard dialog");
            Directory.CreateDirectory(args[0]);
            start.ShowPopup(); Application.DoEvents();
            if(!start.IsPopupOpen) throw new Exception("Month calendar did not open");
            var popup=start.GetType().GetMethod("GetPopupEditForm",BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Instance)?.Invoke(start,null) as Form;
            if(popup!=null)
                using(var bitmap=new Bitmap(popup.Width,popup.Height))
                { popup.DrawToBitmap(bitmap,new Rectangle(Point.Empty,bitmap.Size));bitmap.Save(Path.Combine(args[0],"ExportPeriodCalendar.png")); }
            start.ClosePopup(); Application.DoEvents();
            using(var bitmap=new Bitmap(form.Width,form.Height))
            { form.DrawToBitmap(bitmap,new Rectangle(Point.Empty,bitmap.Size)); bitmap.Save(Path.Combine(args[0],"ExportPeriod.png")); }
            typeof(f312_ExportPeriod).GetMethod("Confirm",BindingFlags.NonPublic|BindingFlags.Instance).Invoke(form,null);
            if(form.DialogResult!=DialogResult.OK) throw new Exception("Valid export not accepted");
            Console.WriteLine("PASS ISO dialog layout, two toolbar buttons, typed MM/yyyy range, zh-TW calendar and export confirmation");
        }
    }
}
