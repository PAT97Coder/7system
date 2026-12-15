using System;
using System.Collections.Generic;
using System.Data.Entity.Core.EntityClient;
using System.Data.SqlClient;
using System.IO;
using System.Linq;
using System.Reflection;
using BusinessLayer;
using DataAccessLayer;
using OfficeOpenXml;
using KnowledgeSystem.Views._03_DepartmentManage._12_WireRodEmployeeEval;

class ResultExportTests
{
    static int checks;
    static void Check(bool value,string name) { if(!value) throw new Exception(name); checks++; Console.WriteLine("PASS "+name); }
    static dt312_ExamUser Attempt(int id,int exam,string user,int? score,bool submitted=true,bool essay=false) =>
        new dt312_ExamUser { Id=id,ExamId=exam,UserId=user,Score=score,SubmitAt=submitted ? (DateTime?)new DateTime(2026,12,1) : null,
            ExamData=essay ? "[{\"Questions\":{\"IsEssay\":true}}]" : "[{\"Questions\":{\"IsEssay\":false}}]" };

    static void ExpectTemplateError(string template, string destination, string message)
    {
        try
        {
            Exam312ResultExcel.Export(template, destination, new Exam312ExportData());
        }
        catch (InvalidOperationException ex)
        {
            Check(ex.Message.Contains(message) && ex.Message.Contains(Path.GetFullPath(template))
                && ex.Message.Contains("工作表1") && !File.Exists(destination), message);
            return;
        }
        throw new Exception(message);
    }

    [STAThread]
    static void Main(string[] args)
    {
        string template = Path.Combine(Path.GetDirectoryName(typeof(Exam312ResultExcel).Assembly.Location),
            "AppResources", "312", "312_Diem_ThiLai.xlsx");
        var sourceTemplate = Path.Combine(args[0], "KnowledgeSystem", "AppResources", "312", "312_Diem_ThiLai.xlsx");
        var original=File.ReadAllBytes(template);
        Check(original.SequenceEqual(File.ReadAllBytes(sourceTemplate)), "deployed template matches the source workbook");
        var errorOutput = Path.Combine(args[1], Guid.NewGuid().ToString("N") + ".xlsx");
        ExpectTemplateError(Path.Combine(args[1], Guid.NewGuid().ToString("N") + ".xlsx"), errorOutput, "找不到");
        var wrongSheetTemplate = Path.Combine(args[1], "312_Test_WrongSheet.xlsx");
        ExcelPackage.LicenseContext = LicenseContext.NonCommercial;
        using (var book = new ExcelPackage())
        {
            book.Workbook.Worksheets.Add("Other");
            book.SaveAs(new FileInfo(wrongSheetTemplate));
        }
        ExpectTemplateError(wrongSheetTemplate, errorOutput, "缺少必要工作表");
        var invalidTemplate = Path.Combine(args[1], "312_Test_InvalidTemplate.xlsx");
        File.WriteAllText(invalidTemplate, "invalid workbook");
        ExpectTemplateError(invalidTemplate, errorOutput, "無法讀取");
        var root=new dt312_ExamMgmt { Id=1,CreateAt=new DateTime(2026,1,1),DisplayName="Kỳ gốc" };
        var later=new dt312_ExamMgmt { Id=2,CreateAt=new DateTime(2026,2,1),DisplayName="Kỳ sau" };
        var r1=new dt312_ExamMgmt { Id=3,CreateAt=new DateTime(2027,5,1),DisplayName="Kỳ gốc_R1" };
        var r2=new dt312_ExamMgmt { Id=4,CreateAt=new DateTime(2027,6,1),DisplayName="Kỳ gốc_R2" };
        var exams=new[]{later,r2,root,r1};
        var attempts=new List<dt312_ExamUser> { Attempt(1,1,"B",58),Attempt(2,1,"A",100),Attempt(3,2,"A",80),
            Attempt(4,3,"B",60),Attempt(5,4,"B",null,false) };
        attempts[0].IsPass=false;
        attempts[1].IsPass=true;
        attempts[2].IsPass=false;
        var flows=new[]{new dt312_ExamWorkflow { ExamId=3,RootExamId=1,ParentExamId=1,RetakeNumber=1 },
            new dt312_ExamWorkflow { ExamId=4,RootExamId=1,ParentExamId=3,RetakeNumber=2 }};
        var users=new[]{new dm_User { Id="A",DisplayName="甲",DisplayNameVN="Tên Việt" }};
        var data=dt312_ResultExportBUS.Build(root.CreateAt,later.CreateAt,new[]{later,root},exams,attempts,flows,users);
        Check(data.Main.Count==3 && data.Main[0].UserId=="A" && data.Main[1].UserId=="B" && data.Main[2].RootExamId==2,"main order root date then employee");
        Check(data.Retakes.Count==2 && data.Retakes[0].RetakeNumber==1 && data.Retakes[1].RetakeNumber==2,"multiple retakes retained even after end month");
        Check(data.Retakes.All(r=>r.UserId=="B" && (int)r.FirstScore==58),"first-pass employee excluded and original score repeated");
        Check(data.Retakes[1].Score is string && data.Retakes[1].Score.ToString().Contains("尚未提交"),"not submitted text");
        Check(data.Main[1].UserName=="B" && data.Main[0].UserName.Contains("Tên Việt"),"missing user fallback and bilingual name");
        attempts[4]=Attempt(5,4,"B",90,true,true);
        attempts[3].IsPass=true;
        attempts[3].Score=90;
        attempts[3].ExamData="[{\"Questions\":{\"IsEssay\":false},\"IsCorrect\":true,\"MaxScore\":55,\"SnapshotPassingScore\":85},{\"Questions\":{\"IsEssay\":true},\"EssayScore\":35,\"MaxScore\":45}]";
        data=dt312_ResultExportBUS.Build(root.CreateAt,later.CreateAt,new[]{root,later},exams,attempts,flows,users);
        Check(data.Retakes[1].Score.ToString().Contains("待評分"),"legacy provisional score hidden for pending essay");
        var historical=Attempt(99,1,"HISTORY",90); historical.ExamData=null; historical.IsPass=true;
        var legacy=dt312_ResultExportBUS.Build(root.CreateAt,later.CreateAt,new[]{root},new[]{root},new[]{historical},new dt312_ExamWorkflow[0],new dm_User[0]);
        Check((int)legacy.Main.Single().Score==90,"legacy submitted result without JSON retains stored final score");
        historical.Score=null;historical.IsPass=null;
        bool missing=false;
        try { dt312_ResultExportBUS.Build(root.CreateAt,later.CreateAt,new[]{root},new[]{root},new[]{historical},new dt312_ExamWorkflow[0],new dm_User[0]); }
        catch(InvalidOperationException ex) {missing=ex.Message.Contains("99");}
        Check(missing,"missing legacy final result reports attempt ID rather than inventing a score");
        Directory.CreateDirectory(args[1]);
        var synthetic=Path.Combine(args[1],"312_Synthetic_202601_202602.xlsx");
        Exam312ResultExcel.Export(synthetic, data);
        ExcelPackage.LicenseContext=LicenseContext.NonCommercial;
        using(var book=new ExcelPackage(new FileInfo(synthetic))) {
            var sheet=book.Workbook.Worksheets["工作表1"];
            Check(book.Workbook.Worksheets.Count==1 && sheet.Drawings.Count==1
                && sheet.Cells["A3"].Text=="線棒品管人員考試成績明細表","original sheet name, logo and heading retained");
            Check(sheet.Cells["A7:A8"].Merge && sheet.Cells["A7"].Text=="Kỳ gốc" && sheet.Cells["A9"].Text=="Kỳ sau","merged exam groups");
            Check(sheet.Cells["A10:L10"].Merge && sheet.Cells["A10"].Text.Contains("Chú thích/注意:")
                && sheet.Cells["C12"].Text.Contains("二級主管"),"three results use exactly three rows before the footer");
            Check(sheet.Cells["D8"].GetValue<int>()==58 && sheet.Cells["F8"].GetValue<int>()==58
                && sheet.Cells["G8"].GetValue<decimal>()==55 && sheet.Cells["H8"].GetValue<decimal>()==35
                && sheet.Cells["I8"].GetValue<int>()==90 && sheet.Cells["J8"].GetValue<int>()==80 && sheet.Cells["K8"].Text=="P",
                "first retake components, recognized 80 for pass and P/F on initial exam row");
            Check(sheet.Cells["I7"].Value==null && sheet.Cells["A4"].Text.Contains("2026/01/01")
                && sheet.PrinterSettings.RepeatRows.End.Row==6,"unassigned retake blank, date range and repeated headers");
            Check(sheet.Cells["K7"].Text=="P" && sheet.Cells["F9"].GetValue<int>()==80 && sheet.Cells["K9"].Value==null,
                "initial pass receives P and initial failure awaiting retake assignment leaves P/F blank");
        }
        data.Retakes[0].Score=75;
        data.Retakes[0].IsPass=false;
        var failedRetakePath=Path.Combine(args[1],"312_Failed_Retake.xlsx");
        Exam312ResultExcel.Export(template,failedRetakePath,data);
        using(var book=new ExcelPackage(new FileInfo(failedRetakePath))) {
            var sheet=book.Workbook.Worksheets["工作表1"];
            Check(sheet.Cells["I8"].GetValue<int>()==75 && sheet.Cells["J8"].GetValue<int>()==75 && sheet.Cells["K8"].Text=="F",
                "failed retake keeps actual score in both total and recognized columns");
        }
        var pendingRetakePath=Path.Combine(args[1],"312_Pending_Retake.xlsx");
        foreach (var status in new[] { "尚未提交", "待評分" })
        {
            data.Retakes[0].Score=status;
            Exam312ResultExcel.Export(template,pendingRetakePath,data);
            using(var book=new ExcelPackage(new FileInfo(pendingRetakePath))) {
                var sheet=book.Workbook.Worksheets["工作表1"];
                Check(sheet.Cells["I8"].Text==status && sheet.Cells["J8"].Value==null && sheet.Cells["K8"].Value==null,
                    "unfinished retake with a stored false flag has no recognized or final result");
            }
        }
        var extra=Enumerable.Range(1,45).Select(i=>new Exam312ExportRow { UserId="NV"+i,UserName="測試",RootName="Test",ExamName="Test_R1",Score=70,FirstScore=50 }).ToList();
        var large=new Exam312ExportData {FromMonth=root.CreateAt,ToMonth=later.CreateAt,ExportedAt=DateTime.Today,Main=extra,Retakes=extra};
        var path=Path.Combine(args[1],"312_Test_45Rows.xlsx");Exam312ResultExcel.Export(template,path,large);
        using(var book=new ExcelPackage(new FileInfo(path))) {
            var sheet=book.Workbook.Worksheets[0];
            Check(sheet.Cells["A7:A51"].Merge && sheet.Cells["F51"].GetValue<int>()==70 && sheet.Cells["A52:L52"].Merge
                && sheet.Cells["A52"].Text.Contains("Chú thích/注意:") && sheet.Cells["C54"].Text.Contains("二級主管")
                && sheet.Cells["B51"].StyleID==sheet.Cells["B7"].StyleID && sheet.Row(51).Height==sheet.Row(7).Height
                && sheet.PrinterSettings.PrintArea.End.Row==54,"45 rows extend data region and shift footer and print area");
        }
        var emptyPath=Path.Combine(args[1],"312_Test_Empty.xlsx");
        Exam312ResultExcel.Export(template,emptyPath,new Exam312ExportData {FromMonth=root.CreateAt,ToMonth=later.CreateAt});
        using(var book=new ExcelPackage(new FileInfo(emptyPath))) {
            var sheet=book.Workbook.Worksheets[0];
            Check(!sheet.Cells["A7:L7"].Any(cell=>cell.Value!=null || !string.IsNullOrEmpty(cell.Formula))
                && sheet.Cells["A8"].Text.Contains("Chú thích/注意:") && sheet.PrinterSettings.PrintArea.End.Row==10,
                "empty workbook retains one blank row before the footer");
        }
        Check(original.SequenceEqual(File.ReadAllBytes(template)),"template unchanged");
        if (args.Contains("--offline")) return;
        var entity=new EntityConnectionStringBuilder(SingleConnection.ConString);
        var sql=new SqlConnectionStringBuilder(entity.ProviderConnectionString);sql.DataSource="10.198.138.153";sql.InitialCatalog="DBDocumentManagementSystem";
        entity.ProviderConnectionString=sql.ConnectionString;
        var holder=typeof(SingleConnection).GetField("_ConsString",BindingFlags.Static|BindingFlags.NonPublic).GetValue(null);
        typeof(SingleConnection).GetField("_String",BindingFlags.Instance|BindingFlags.NonPublic).SetValue(holder,entity.ConnectionString);
        string reader;
        using(var db=new DBDocumentManagementSystemEntities()) reader=(from role in db.dm_UserRole join grant in db.dm_FunctionRole on role.IdRole equals grant.IdRole
            join fn in db.dm_Function on grant.IdFunction equals fn.Id where fn.ControlName=="uc312_ExamMgmt" select role.IdUser).First();
        bool denied=false;try { dt312_ResultExportBUS.GetData("",root.CreateAt,later.CreateAt); } catch(UnauthorizedAccessException) {denied=true;}
        Check(denied,"unauthorized export rejected");
        bool invalid=false;try {dt312_ResultExportBUS.GetData(reader,later.CreateAt,root.CreateAt);}catch(ArgumentException){invalid=true;}
        Check(invalid,"reversed months rejected");
        var live=dt312_ResultExportBUS.GetData(reader,new DateTime(2026,1,1),new DateTime(2027,3,1));
        Exam312ResultExcel.Export(template,Path.Combine(args[1],"312_202601_202703.xlsx"),live);
        Check(live.Main.Any(r=>r.RootExamId==14) && live.Retakes.Count(r=>r.RootExamId==14)==2,"153 manual sample includes root and both retake assignments");
        var december=dt312_ResultExportBUS.GetData(reader,new DateTime(2026,12,1),new DateTime(2026,12,1));
        Exam312ResultExcel.Export(template,Path.Combine(args[1],"312_202612.xlsx"),december);
        Check(december.Main.All(r=>r.RootDate.Year==2026 && r.RootDate.Month==12),"single month boundaries");
        var all=dt312_ResultExportBUS.GetData(reader,new DateTime(2025,12,1),new DateTime(2027,12,1));
        Exam312ResultExcel.Export(template,Path.Combine(args[1],"312_202512_202712.xlsx"),all);
        Check(all.Main.Count>=live.Main.Count,"full legacy range exports successfully");
        Check((int)all.Main.Single(r=>r.AttemptId==2).Score==90,"153 historical attempt 2 exports its 90 score");
        var empty=dt312_ResultExportBUS.GetData(reader,new DateTime(2090,1,1),new DateTime(2090,1,1));
        Check(empty.Main.Count==0 && empty.Retakes.Count==0,"empty range");
        Console.WriteLine("Live main="+live.Main.Count+"; retakes="+live.Retakes.Count+"; TOTAL="+checks);
    }
}
