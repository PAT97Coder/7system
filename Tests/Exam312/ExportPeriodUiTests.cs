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
        using (var form = new f312_ExportPeriod())
        {
            form.Show(); Application.DoEvents();
            var layout = form.Controls.OfType<LayoutControl>().Single();
            var edits = layout.Controls.OfType<DateEdit>().OrderBy(e=>e.Name).ToArray();
            if(edits.Length!=2 || edits.Any(e=>e.Properties.Appearance.Font.Size!=14.25f)) throw new Exception("Editors not styled");
            if(layout.Controls.OfType<DateTimePicker>().Any() || layout.Controls.OfType<Button>().Any()) throw new Exception("Legacy controls remain");
            var start=edits.Single(e=>e.Name=="startMonthEdit");
            var end=edits.Single(e=>e.Name=="endMonthEdit");
            if(layout.Root.OptionsTableLayoutGroup.ColumnDefinitions.Count!=1 || layout.Root.OptionsTableLayoutGroup.RowDefinitions.Count!=3
                || edits.Any(e=>e.Width<140 || e.Properties.Buttons.Count==0)) throw new Exception("Layout width or month selector incorrect");
            if(form.ClientSize.Width>400 || edits.Any(e=>e.Properties.CalendarDateTimeFormatInfo.MonthNames[0]
                !=System.Globalization.CultureInfo.GetCultureInfo("vi-VN").DateTimeFormat.MonthNames[0]
                || e.Properties.Mask.Culture.Name!="vi-VN")) throw new Exception("Compact size or Vietnamese calendar incorrect");
            start.Focus(); start.Text="12/2025"; end.Focus(); Application.DoEvents();
            end.Text="03/2027"; start.Focus(); form.ValidateChildren(); Application.DoEvents();
            if(form.FromMonth!=new DateTime(2025,12,1) || form.ToMonth!=new DateTime(2027,3,1)) throw new Exception("Month normalization failed");
            var dock=form.Controls.OfType<BarDockControl>().Single(d=>d.Dock==DockStyle.Top);
            if(dock.Manager.Items.OfType<BarButtonItem>().Count()!=2 || dock.Height<32) throw new Exception("Command bar missing");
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
            Console.WriteLine("PASS compact form, two toolbar buttons, typed MM/yyyy range, vi-VN calendar popup and export confirmation");
        }
    }
}
