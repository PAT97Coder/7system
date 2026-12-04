using DataAccessLayer;
using System;
using System.Collections.Generic;
using System.Data;
using System.Data.Entity;
using System.Linq;

namespace BusinessLayer
{
    // Service-only workflow. SQL DTOs deliberately do not change the shared EDMX.
    public class dt312_ExamWorkflow
    {
        public int ExamId { get; set; }
        public int RootExamId { get; set; }
        public int? ParentExamId { get; set; }
        public int RetakeNumber { get; set; }
        public DateTime? CreatedNotifyDate { get; set; }
        public DateTime? GradingNotifyDate { get; set; }
        public DateTime? CompletedAt { get; set; }
    }

    public enum Exam312Stage { WaitingSubmission, WaitingGrading, Complete }

    public static class dt312_ExamWorkflowBUS
    {
        public static Exam312Stage GetStage(IList<dt312_ExamUser> attempts)
        {
            if (attempts.Count == 0 || attempts.Any(a => !a.SubmitAt.HasValue)) return Exam312Stage.WaitingSubmission;
            // Fail closed for corrupt JSON and incomplete scores; never interpret null as failure.
            foreach (var attempt in attempts)
            {
                if (string.IsNullOrWhiteSpace(attempt.ExamData)) throw new InvalidOperationException("Submitted paper has no snapshot: " + attempt.Id);
                var rows = Newtonsoft.Json.Linq.JArray.Parse(attempt.ExamData);
                if (rows.Count == 0 || rows.Any(r => !(r["Questions"] is Newtonsoft.Json.Linq.JObject)))
                    throw new InvalidOperationException("Submitted paper has an invalid snapshot: " + attempt.Id);
            }
            if (attempts.Any(a => !dt312_ExamScoring.IsGradingComplete(a.ExamData))) return Exam312Stage.WaitingGrading;
            if (attempts.Any(a => !a.Score.HasValue || !a.IsPass.HasValue))
                throw new InvalidOperationException("Graded paper is missing its final score or result.");
            return Exam312Stage.Complete;
        }

        public static IDisposable AcquireServiceLock()
        {
            var db = new DBDocumentManagementSystemEntities();
            try
            {
                db.Database.Connection.Open();
                int result = db.Database.SqlQuery<int>(@"DECLARE @r int;
EXEC @r = sys.sp_getapplock @Resource=N'dt312_ServiceWorkflow', @LockMode='Exclusive',
@LockOwner='Session', @LockTimeout=0; SELECT @r;").Single();
                if (result < 0) throw new InvalidOperationException("Another module 312 workflow is running.");
                return new ServiceLock(db);
            }
            catch { db.Dispose(); throw; }
        }

        private sealed class ServiceLock : IDisposable
        {
            private readonly DBDocumentManagementSystemEntities db;
            public ServiceLock(DBDocumentManagementSystemEntities db) { this.db = db; }
            public void Dispose()
            {
                try { db.Database.ExecuteSqlCommand("EXEC sys.sp_releaseapplock @Resource=N'dt312_ServiceWorkflow', @LockOwner='Session'"); }
                finally { db.Dispose(); }
            }
        }

        public static List<dt312_ExamWorkflow> GetWorkflows()
        {
            using (var db = new DBDocumentManagementSystemEntities())
                return db.Database.SqlQuery<dt312_ExamWorkflow>("SELECT * FROM dbo.dt312_ExamWorkflow").ToList();
        }

        public static List<dt312_ExamUser> GetAttempts(int examId)
        {
            using (var db = new DBDocumentManagementSystemEntities())
                return db.dt312_ExamUser.AsNoTracking().Where(a => a.ExamId == examId).ToList();
        }

        public static int? CreateScheduled(DateTime now)
        {
            using (var db = new DBDocumentManagementSystemEntities())
            using (var tx = db.Database.BeginTransaction(IsolationLevel.Serializable))
            {
                var setting = db.dt312_Setting.Single(s => s.id == 1);
                int cycle = (int)(setting.CycleCreate * 30);
                if (cycle <= 0 || setting.CountEmp <= 0) throw new InvalidOperationException("Invalid module 312 schedule.");
                var retakeIds = db.Database.SqlQuery<int>("SELECT ExamId FROM dbo.dt312_ExamWorkflow WHERE ParentExamId IS NOT NULL").ToList();
                var mainExams = db.dt312_ExamMgmt.Where(e => !retakeIds.Contains(e.Id)).ToList();
                var last = mainExams.OrderByDescending(e => e.Id).FirstOrDefault();
                if (last != null && now.Date < last.CreateAt.AddDays(cycle).Date) return null;
                int round = last?.RoundNumber ?? 1;
                var tested = (from a in db.dt312_ExamUser
                              join e in db.dt312_ExamMgmt on a.ExamId equals e.Id
                              where e.RoundNumber == round && !retakeIds.Contains(e.Id)
                              select a.UserId).ToList();
                var users = db.dm_User.Where(u => u.IdDepartment == "7410" && u.JobCode != null
                    && (u.JobCode.EndsWith("Q") || u.JobCode.EndsWith("P") || u.JobCode.EndsWith("L"))).ToList();
                var candidates = users.Where(u => !tested.Contains(u.Id)).ToList();
                if (candidates.Count == 0) { round++; candidates = users; }
                var chosen = candidates.OrderBy(u => Guid.NewGuid()).Take(setting.CountEmp).Select(u => u.Id).ToList();
                if (chosen.Count == 0) return null;
                var exam = new dt312_ExamMgmt { DisplayName = now.ToString("yyyy/MM/dd") + " 線棒人員評鑑測驗", CreateAt = now, RoundNumber = round };
                db.dt312_ExamMgmt.Add(exam); db.SaveChanges();
                AddAttempts(db, exam.Id, chosen);
                db.Database.ExecuteSqlCommand("INSERT dbo.dt312_ExamWorkflow(ExamId,RootExamId,RetakeNumber) VALUES(@p0,@p0,0)", exam.Id);
                tx.Commit(); return exam.Id;
            }
        }

        public static dt312_ExamMgmt EnsureRetake(int examId, DateTime now)
        {
            using (var db = new DBDocumentManagementSystemEntities())
            using (var tx = db.Database.BeginTransaction(IsolationLevel.Serializable))
            {
                var workflow = db.Database.SqlQuery<dt312_ExamWorkflow>(
                    "SELECT * FROM dbo.dt312_ExamWorkflow WITH(UPDLOCK,HOLDLOCK) WHERE ExamId=@p0", examId).Single();
                var existing = db.Database.SqlQuery<int>("SELECT ExamId FROM dbo.dt312_ExamWorkflow WHERE ParentExamId=@p0", examId).ToList();
                if (existing.Count > 0)
                {
                    int existingId = existing[0];
                    return db.dt312_ExamMgmt.Single(e => e.Id == existingId);
                }
                if (workflow.CompletedAt.HasValue) return null;
                var attempts = db.dt312_ExamUser.Where(a => a.ExamId == examId).ToList();
                if (GetStage(attempts) != Exam312Stage.Complete) return null;
                var failed = attempts.Where(a => a.IsPass == false).Select(a => a.UserId).Distinct().ToList();
                if (failed.Count == 0) return null;
                var root = db.dt312_ExamMgmt.Single(e => e.Id == workflow.RootExamId);
                int number = checked(workflow.RetakeNumber + 1);
                var exam = new dt312_ExamMgmt { DisplayName = root.DisplayName + "_R" + number,
                    CreateAt = now, RoundNumber = root.RoundNumber };
                db.dt312_ExamMgmt.Add(exam); db.SaveChanges();
                AddAttempts(db, exam.Id, failed);
                db.Database.ExecuteSqlCommand(@"INSERT dbo.dt312_ExamWorkflow(ExamId,RootExamId,ParentExamId,RetakeNumber)
VALUES(@p0,@p1,@p2,@p3)", exam.Id, root.Id, examId, number);
                tx.Commit(); return exam;
            }
        }

        private static void AddAttempts(DBDocumentManagementSystemEntities db, int examId, IEnumerable<string> users)
        {
            foreach (var id in users) db.dt312_ExamUser.Add(new dt312_ExamUser { ExamId = examId, UserId = id });
            db.SaveChanges();
        }

        public static void MarkNotified(int examId, string kind, DateTime now)
        {
            // Column names are selected from this fixed allowlist, never from caller input.
            string column = kind == "created" ? "CreatedNotifyDate" : kind == "grading" ? "GradingNotifyDate"
                : kind == "result" ? "CompletedAt" : throw new ArgumentException("Unknown notification kind.");
            using (var db = new DBDocumentManagementSystemEntities())
            using (var tx = db.Database.BeginTransaction())
            {
                if (kind == "result")
                {
                    var exam = db.dt312_ExamMgmt.Single(e => e.Id == examId);
                    exam.FinishNotifyDate = now; db.SaveChanges();
                }
                db.Database.ExecuteSqlCommand("UPDATE dbo.dt312_ExamWorkflow SET " + column + "=@p0 WHERE ExamId=@p1 AND " + column + " IS NULL", now, examId);
                tx.Commit();
            }
        }
    }
}
