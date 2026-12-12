using System;
using System.Collections.Generic;
using System.Data.Entity.Core.Metadata.Edm;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Windows.Forms;
using BusinessLayer;
using DataAccessLayer;
using DevExpress.XtraEditors;
using KnowledgeSystem.Views._03_DepartmentManage._12_WireRodEmployeeEval;
using Newtonsoft.Json;

internal static class Exam312Tests
{
    private const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic;
    internal static int Checks;
    internal static string OutputDir = Path.Combine(Path.GetTempPath(), "7system-Exam312-TestArtifacts");
    [System.Runtime.InteropServices.DllImport("user32.dll")]
    private static extern IntPtr OpenInputDesktop(uint flags,bool inherit,uint access);
    [System.Runtime.InteropServices.DllImport("user32.dll",CharSet=System.Runtime.InteropServices.CharSet.Unicode)]
    private static extern bool GetUserObjectInformation(IntPtr handle,int index,System.Text.StringBuilder value,int length,out int needed);
    [System.Runtime.InteropServices.DllImport("user32.dll")]
    private static extern bool CloseDesktop(IntPtr handle);
    private static bool DesktopReady()
    {
        IntPtr desktop=OpenInputDesktop(0,false,1);
        if(desktop==IntPtr.Zero) return false;
        try { var name=new System.Text.StringBuilder(256); int size; return GetUserObjectInformation(desktop,2,name,512,out size)&&name.ToString()=="Default"; }
        finally { CloseDesktop(desktop); }
    }
    internal static object Get(object o, string name) => o.GetType().GetField(name, F).GetValue(o);
    internal static void Set(object o, string name, object value) => o.GetType().GetField(name, F).SetValue(o, value);
    internal static object Call(object o, string name, params object[] args) => o.GetType().GetMethod(name, F).Invoke(o, args);
    internal static void Check(bool ok, string message) { Checks++; if (!ok) throw new Exception(message); }
    internal static void Screenshot(Form form, string name)
    {
        Directory.CreateDirectory(OutputDir);
        bool hasBrowser=ContainsBrowser(form);
        if(hasBrowser&&(!DesktopReady()||Environment.GetEnvironmentVariable("EXAM312_LAYOUT_ONLY")=="1"))
        {
            using(var preview=new Bitmap(form.ClientSize.Width,form.ClientSize.Height))
            { form.DrawToBitmap(preview,new Rectangle(Point.Empty,preview.Size)); preview.Save(Path.Combine(OutputDir,Path.GetFileNameWithoutExtension(name)+"-layout-only.png")); }
            Console.WriteLine("SKIP screen capture (Windows locked): "+name+"; layout-only preview saved without browser content.");
            return;
        }
        bool wasTopMost=form.TopMost;
        if(hasBrowser) form.TopMost=true;
        form.BringToFront(); form.Activate(); form.Update(); Application.DoEvents();
        System.Threading.Thread.Sleep(200); Application.DoEvents();
        using (var bitmap = new Bitmap(form.ClientSize.Width, form.ClientSize.Height))
        {
            if(hasBrowser)
            {
                using (var graphics = Graphics.FromImage(bitmap))
                    graphics.CopyFromScreen(form.PointToScreen(Point.Empty), Point.Empty, bitmap.Size);
            }
            else form.DrawToBitmap(bitmap,new Rectangle(Point.Empty,bitmap.Size));
            bitmap.Save(Path.Combine(OutputDir, name));
        }
        form.TopMost=wasTopMost;
    }
    private static bool ContainsBrowser(Control parent) => parent is WebBrowser || parent.Controls.Cast<Control>().Any(ContainsBrowser);
    [STAThread]
    public static int Main()
    {
        try
        {
            Application.SetUnhandledExceptionMode(UnhandledExceptionMode.ThrowException);
            Directory.CreateDirectory(OutputDir);
            if (!string.IsNullOrEmpty(Environment.GetEnvironmentVariable("EXAM312_TEST_CONNECTION")))
            {
                Exam312DbTests.Run();
                PracticeHistoryTests.Run();
                ExcelImportTests.Run();
                ExamAnalysisTests.Run();
                ManualAnalysisSeedTests.Run();
            }
            Check(dt312_ExamScoring.IsCorrect("1,3", "3,1"), "Multichoice order affects grading");
            Check(!dt312_ExamScoring.IsCorrect("1,3", "1"), "Partial selection accepted");
            Check(!dt312_ExamScoring.IsCorrect("1", "1,2"), "Extra answer accepted");
            Check(!dt312_ExamScoring.IsCorrect("", "") && !dt312_ExamScoring.IsCorrect("1", null), "Blank/missing key counted as correct");
            Check(dt312_ExamScoring.Score(1, 2) == 50 && dt312_ExamScoring.Score(2, 3) == 67, "Score rounding incorrect");
            Check(dt312_ExamScoring.Score(0, 0) == null, "All-essay exam receives a grade");
            Check(dt312_ExamScoring.ConvertEssayRating(8m,20m)==16m,"Rating 8/10 not converted to question points");
            Check(dt312_ExamScoring.ConvertEssayRating(1m,12.3m)==1.23m && dt312_ExamScoring.ConvertEssayRating(10m,12.3m)==12.3m,"Rating endpoints incorrect");
            Check(dt312_ExamScoring.ConvertEssayRating(8.5m,12.3m)==10.455m,"Rating conversion rounds too early");
            var weighted = dt312_ExamScoring.AllocateEqualPoints(Enumerable.Repeat(false, 7).Concat(Enumerable.Repeat(true, 3)).ToArray());
            Check(weighted.Take(7).Sum()==70m && weighted.Skip(7).Sum()==30m && weighted.All(v=>v==10m),"7/3 equal point allocation incorrect");
            Check(dt312_ExamScoring.AllocateEqualPoints(Enumerable.Repeat(false, 6).Concat(Enumerable.Repeat(true, 4)).ToArray()).All(v=>v==10m),"6/4 changes per-question points");
            Check(weighted.Sum()==100m && weighted.All(v=>decimal.Round(v,2)==v),"Displayed maxima do not add up to 100");
            Check(dt312_ExamScoring.AllocateEqualPoints(new[]{true,true,true}).Sum()==100m,"Single-type exam loses points");
            Check(dt312_ExamScoring.WeightedScore(new decimal[]{12.3m,87.7m})==100,"Decimal total incorrect");
            Check(dt312_SettingBUS.ChoiceCount(10, 70) == 7, "70/30 ratio incorrect");
            Check(dt312_SettingBUS.ChoiceCount(3, 50) == 2 && dt312_SettingBUS.ChoiceCount(5, 50) == 3, "Half-question rounding incorrect");
            Check(dt312_SettingBUS.ChoiceCount(10, 0) == 0 && dt312_SettingBUS.ChoiceCount(10, 100) == 10, "0/100 boundaries incorrect");
            for (int total = 1; total <= 100; total++)
                for (int percent = 0; percent <= 100; percent++)
                {
                    int choices = dt312_SettingBUS.ChoiceCount(total, percent);
                    Check(choices >= 0 && choices <= total && total - choices >= 0, "Ratio allocation outside total");
                }
            try { dt312_SettingBUS.ChoiceCount(10, 101); throw new Exception("Invalid percentage accepted"); }
            catch (ArgumentException) { Check(true, "Invalid percentage rejected"); }
            Check(dt312_ExamScoring.CombinedScore(new decimal[] { 100, 0, 50 }) == 50, "Mixed exam weighting incorrect");
            Check(dt312_ExamScoring.CombinedScore(new decimal[] { 75, 80 }) == 78, "Essay total rounding incorrect");
            try { dt312_ExamScoring.CombinedScore(new decimal[] { -1 }); throw new Exception("Invalid mark accepted"); }
            catch (ArgumentException) { Check(true, "Invalid mark rejected"); }
            using(var allocator=new f312_DoExam(true))
            {
                var random=new Random(312);
                for(int run=0;run<100;run++)
                {
                    var groups=Enumerable.Range(1,random.Next(1,9)).Select(id=>new f312_DoExam.GroupDistribution { GroupId=id,MaxAvailable=random.Next(0,30) }).ToList();
                    int needed=random.Next(0,150), total=groups.Sum(g=>g.MaxAvailable);
                    allocator.DistributeQuestions(groups,needed);
                    Check(groups.Sum(g=>g.CountToTake)==Math.Min(needed,total),"Allocation lost requested questions");
                    Check(groups.All(g=>g.CountToTake>=0&&g.CountToTake<=g.MaxAvailable),"Allocation exceeded group capacity");
                }
            }
            var assembly = typeof(dt312_Questions).Assembly;
            var metadata = new MetadataWorkspace(new[] { "res://*/ModelDocManager.csdl", "res://*/ModelDocManager.ssdl", "res://*/ModelDocManager.msl" }, new[] { assembly });
            var entity = metadata.GetItems<EntityType>(DataSpace.CSpace).Single(e => e.Name == "dt312_Questions");
            Check(entity.Properties.Any(p => p.Name == "IsEssay") && entity.Properties.Any(p => p.Name == "ReferenceAnswer"), "Essay EF properties missing");
            metadata.GetItemCollection(DataSpace.CSSpace);

            var essay = new dt312_Questions { Id = 1, GroupId = 1, DisplayName = "說明操作步驟 <script>alert(1)</script>", IsEssay = true, ReferenceAnswer = "REFERENCE_SECRET\n先確認安全" };
            var choice = new dt312_Questions { Id = 2, GroupId = 1, DisplayName = "選擇安全措施", IsEssay = false };
            var second = new dt312_Questions { Id = 3, GroupId = 1, DisplayName = "選擇正確步驟", IsEssay = false };
            var answerList = new List<dt312_Answers> { new dt312_Answers { QuesId = 2, Id = 1, DisplayName = "確認安全", TrueAns = true }, new dt312_Answers { QuesId = 2, Id = 2, DisplayName = "忽略安全", TrueAns = false } };
            string questionHtml = f312_ExamReview.BuildQuestionHtml(essay, new List<dt312_Answers>(), 1);
            Check(!questionHtml.Contains("REFERENCE_SECRET"), "Reference answer leaked before submitting");
            Check(questionHtml.Contains("&lt;script&gt;") && !questionHtml.Contains("<script>"), "Question text executes HTML");
            var legacy=JsonConvert.DeserializeObject<List<f312_DoExam.ExamResult>>("[{\"Questions\":{\"Id\":5,\"DisplayName\":\"舊題目\"},\"Answers\":[],\"QuestionIndex\":1,\"CorrectAnswer\":\"1\",\"UserAnswer\":\"2\",\"IsCorrect\":false}]");
            Check(!legacy[0].Questions.IsEssay && f312_ExamReview.BuildHtml(legacy,0,false).Contains("舊題目"),"Old JSON snapshot cannot be reviewed");
            Check(!f312_ExamReview.BuildQuestionHtml(choice,answerList,2).Contains("正確答案"),"MC key leaked before submit");
            Check(f312_ExamReview.BuildQuestionHtml(choice,answerList,2).Contains("A. ") && f312_ExamReview.BuildQuestionHtml(choice,answerList,2).Contains("B. "),"Alphabetical option labels missing");
            Check(f312_ExamReview.BuildQuestionPreviewHtml(choice,answerList,2).Contains("正確答案：</b>A"),"Preview key is not alphabetical");
            var results = new List<f312_DoExam.ExamResult>
            {
                new f312_DoExam.ExamResult { Questions = essay, QuestionIndex = 1, Answers = new List<dt312_Answers>(), UserAnswer = "", CorrectAnswer = "" },
                new f312_DoExam.ExamResult { Questions = choice, QuestionIndex = 2, Answers = answerList, UserAnswer = "1", CorrectAnswer = "1" },
                new f312_DoExam.ExamResult { Questions = second, QuestionIndex = 3, Answers = new List<dt312_Answers>(), UserAnswer = "2", CorrectAnswer = "1" }
            };
            Check(!dt312_ExamScoring.IsGradingComplete(JsonConvert.SerializeObject(results)),"Pending essay is treated as graded");
            results[0].EssayScore=0;
            Check(dt312_ExamScoring.IsGradingComplete(JsonConvert.SerializeObject(results)),"Zero essay mark is treated as ungraded");
            results[0].EssayScore=null;
            Check(dt312_ExamScoring.IsGradingComplete(JsonConvert.SerializeObject(results.Skip(1))),"Automatic MC grading is not complete");
            Check(!dt312_ExamScoring.IsGradingComplete("[]") && !dt312_ExamScoring.IsGradingComplete(null),"Empty paper is treated as graded");
            Check(f312_ExamReview.BuildHtml(results, 50, false).Contains("待評分"), "Pending essay status missing");
            Check(!f312_ExamReview.BuildHtml(results, null, false).Contains("<input"), "View mode exposes score editor");
            Check(f312_ExamReview.BuildHtml(results, null, false, null, true).Contains("id='essay-score-1'"), "Grading editor missing");
            using (var dialog = new f312_EssayQuestion("test", 1, essay, true))
            {
                dialog.ShowInTaskbar = false; dialog.Show(); Application.DoEvents();
                var layout = (DevExpress.XtraLayout.LayoutControl)Get(dialog, "layout");
                foreach (BaseEdit editor in layout.Controls.OfType<BaseEdit>())
                    Check(editor.Width > 300 && editor.Height > 80 && editor.Bottom <= layout.Height, "Essay editor is clipped");
                Screenshot(dialog, "Exam312-EssayEditor.png"); dialog.Close();
            }
            using (var exam = new f312_DoExam(true))
            {
                exam.Load -= (EventHandler)Delegate.CreateDelegate(typeof(EventHandler), exam, exam.GetType().GetMethod("f312_DoExam_Load", F));
                Set(exam, "ques", new List<dt312_Questions> { essay, choice, second });
                Set(exam, "answers", answerList); Set(exam, "examResults", results); Set(exam, "numQues", 3);
                exam.idExamUser = 123456; // Practice must not query/write an assigned official exam even if an ID exists.
                exam.ShowInTaskbar = false; exam.Show(); Application.DoEvents();
                Call(exam, "InitializeWebView2", 0); Application.DoEvents();
                var memo = (MemoEdit)Get(exam, "essayAnswer"); memo.Text = "我的答案\r\n第二行";
                Call(exam, "NextQues"); Check(results[0].UserAnswer.Contains("第二行"), "Essay answer lost on next question");
                Call(exam, "PreviousQues"); Check(memo.Text.Contains("第二行"), "Essay answer not restored");
                Screenshot(exam, "Exam312-EssayExam.png");
                Check(memo.Visible && memo.Height >= 70, "Essay input not visible or too short: " + memo.Bounds);
                memo.Text = "最後一次修改";
                int reviews = 0;
                using (var closeReview = new Timer { Interval = 100 })
                {
                    closeReview.Tick += (s, e) =>
                    {
                        var review = Application.OpenForms.Cast<Form>().OfType<f312_ExamReview>().FirstOrDefault();
                        if (review == null) return;
                        var browser = (WebBrowser)Get(review, "browser");
                        if (browser.ReadyState != WebBrowserReadyState.Complete || browser.Document?.Body == null) return;
                        Check(browser.Width > 600 && browser.Height > 400, "Review browser is clipped: " + browser.Bounds);
                        string html = browser.DocumentText;
                        Check(html.Contains("50／100") && html.Contains("REFERENCE_SECRET"), "Practice does not show score and reference answer");
                        Check(browser.Document.Body.InnerText.Contains("50／100"), "Practice score is not rendered");
                        closeReview.Stop();
                        review.Update(); browser.Update();
                        Screenshot(review, "Exam312-Review.png");
                        reviews++; closeReview.Stop(); review.Close();
                    };
                    closeReview.Start(); Call(exam, "Submit_Exam");
                }
                Check(reviews == 1 && results[0].UserAnswer == "最後一次修改", "Last answer lost on submit");
                Check(!results[0].IsCorrect && results[1].IsCorrect && !results[2].IsCorrect, "Essay affected automatic grading");
            }
            string reviewHtml = f312_ExamReview.BuildHtml(results, 50, true);
            Check(reviewHtml.Contains("答錯") && reviewHtml.Contains("正確答案") && reviewHtml.Contains("您的答案"), "Practice review does not identify mistakes");
            Check(reviewHtml.Contains("class='answer correct selected'") && reviewHtml.Contains("class='badge neutral'>不計分"),
                "Selected correct option or ungraded essay is misrepresented");
            var optionReview = new f312_DoExam.ExamResult { Questions = choice, QuestionIndex = 1, Answers = answerList,
                CorrectAnswer = " 1 ", UserAnswer = "2", IsCorrect = false };
            string wrongHtml = f312_ExamReview.BuildHtml(new[] { optionReview }, 0, false);
            Check(wrongHtml.Contains("class='answer missed'") && wrongHtml.Contains("class='answer selected'")
                && wrongHtml.Contains("class='summary-item'>正確答案：A") && wrongHtml.Contains("class='summary-item'>您的答案：B"),
                "Wrong selection or missed correct option is not distinguished");
            Check(optionReview.CorrectAnswer==" 1 " && optionReview.UserAnswer=="2","Rendering rewrites stored numeric answers");
            var sparseOptions=new List<dt312_Answers> { new dt312_Answers { Id=17, TrueAns=true, DisplayName="First" }, new dt312_Answers { Id=42, DisplayName="Second" } };
            var sparseResult=new f312_DoExam.ExamResult { Questions=choice, Answers=sparseOptions, CorrectAnswer="17", UserAnswer="42" };
            string sparseHtml=f312_ExamReview.BuildHtml(new[]{sparseResult},0,false);
            Check(sparseHtml.Contains("正確答案：A") && sparseHtml.Contains("您的答案：B"),"Legacy sparse answer IDs do not map to displayed letters");
            File.WriteAllText(Path.Combine(OutputDir, "Exam312-Result.html"), reviewHtml);
            var restored = JsonConvert.DeserializeObject<List<f312_DoExam.ExamResult>>(JsonConvert.SerializeObject(results));
            Check(restored[0].Questions.IsEssay && restored[0].UserAnswer == "最後一次修改", "Essay answer lost from stored official snapshot");
            Console.WriteLine("PASS: EF model/mapping; multichoice grading; essays excluded; no answers before submit; input persistence/navigation/submit; practice score/review without official DB access; HTML encoding; JSON snapshots; editor layout.");
            File.WriteAllText(Path.Combine(OutputDir, "unit-results.txt"), "PASS: " + Checks + " assertions; EF metadata, UI, navigation, scoring, JSON and HTML encoding.\r\n");
            Console.WriteLine("Assertions: " + Checks + "; artifacts: " + OutputDir);
            return 0;
        }
        catch (Exception ex) { Console.Error.WriteLine(ex); return 1; }
    }
}
