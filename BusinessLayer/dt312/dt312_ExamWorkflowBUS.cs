using DataAccessLayer;
using System;
using System.Collections.Generic;
using System.Data;
using System.Data.Entity;
using System.Data.SqlClient;
using System.Linq;

namespace BusinessLayer
{
    // Workflow snapshot exposed to existing service consumers.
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
                if (string.IsNullOrWhiteSpace(attempt.ExamData))
                {
                    if (attempt.Score.HasValue && attempt.IsPass.HasValue) continue;
                    throw new InvalidOperationException("試卷缺少作答資料，試卷編號：" + attempt.Id);
                }
                var rows = Newtonsoft.Json.Linq.JArray.Parse(attempt.ExamData);
                if (rows.Count == 0 || rows.Any(r => !(r["Questions"] is Newtonsoft.Json.Linq.JObject)))
                    throw new InvalidOperationException("試卷作答資料格式有誤，試卷編號：" + attempt.Id);
            }
            if (attempts.Any(a => !string.IsNullOrWhiteSpace(a.ExamData)
                && !dt312_ExamScoring.IsGradingComplete(a.ExamData))) return Exam312Stage.WaitingGrading;
            if (attempts.Any(a => !a.Score.HasValue || !a.IsPass.HasValue))
                throw new InvalidOperationException("已評分試卷缺少總分或及格結果。");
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
                return GetWorkflows(db);
        }

        internal static List<dt312_ExamWorkflow> GetWorkflows(DBDocumentManagementSystemEntities db)
        {
            return db.Exam312Workflow.Select(workflow => new dt312_ExamWorkflow
            {
                ExamId = workflow.ExamId,
                RootExamId = workflow.RootExamId,
                ParentExamId = workflow.ParentExamId,
                RetakeNumber = workflow.RetakeNumber,
                CreatedNotifyDate = workflow.CreatedNotifyDate,
                GradingNotifyDate = workflow.GradingNotifyDate,
                CompletedAt = workflow.CompletedAt
            }).ToList();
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
                var retakeIds = db.Exam312Workflow.Where(w => w.ParentExamId.HasValue).Select(w => w.ExamId);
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
                db.Exam312Workflow.Add(new Exam312Workflow { ExamId = exam.Id, RootExamId = exam.Id });
                db.SaveChanges();
                tx.Commit(); return exam.Id;
            }
        }

        public static dt312_ExamMgmt EnsureRetake(int examId, DateTime now)
        {
            return RunSerializable(db => EnsureRetake(db, examId, now));
        }

        internal static dt312_ExamMgmt EnsureRetake(DBDocumentManagementSystemEntities db, int examId, DateTime now)
        {
            var workflow = db.Exam312Workflow.SingleOrDefault(w => w.ExamId == examId);
            if (workflow?.ParentExamId != null) return null;

            var existing = db.Exam312Workflow.SingleOrDefault(w => w.ParentExamId == examId);
            if (existing != null)
                return db.dt312_ExamMgmt.Single(e => e.Id == existing.ExamId);
            if (workflow?.CompletedAt != null) return null;

            var attempts = db.dt312_ExamUser.Where(a => a.ExamId == examId).ToList();
            if (GetStage(attempts) != Exam312Stage.Complete) return null;
            var failed = attempts.Where(a => a.IsPass == false).Select(a => a.UserId).Distinct().ToList();
            if (failed.Count == 0) return null;

            var root = db.dt312_ExamMgmt.Single(e => e.Id == examId);
            const string suffix = "（補考）";
            string name = root.DisplayName.Substring(0, Math.Min(root.DisplayName.Length, 256 - suffix.Length));
            var exam = new dt312_ExamMgmt
            {
                DisplayName = name + suffix,
                CreateAt = now,
                RoundNumber = root.RoundNumber
            };
            db.dt312_ExamMgmt.Add(exam);
            db.SaveChanges();
            AddAttempts(db, exam.Id, failed);
            if (workflow == null)
            {
                db.Exam312Workflow.Add(new Exam312Workflow
                {
                    ExamId = root.Id,
                    RootExamId = root.Id,
                    CreatedNotifyDate = root.CreateAt,
                    CompletedAt = root.FinishNotifyDate
                });
            }
            db.Exam312Workflow.Add(new Exam312Workflow
            {
                ExamId = exam.Id,
                RootExamId = root.Id,
                ParentExamId = root.Id,
                RetakeNumber = 1
            });
            db.SaveChanges();
            return exam;
        }

        internal static T RunSerializable<T>(Func<DBDocumentManagementSystemEntities, T> action)
        {
            for (int retry = 0; ; retry++)
            {
                try
                {
                    using (var db = new DBDocumentManagementSystemEntities())
                    using (var transaction = db.Database.BeginTransaction(IsolationLevel.Serializable))
                    {
                        var result = action(db);
                        transaction.Commit();
                        return result;
                    }
                }
                catch (Exception ex) when (retry < 2 && IsDeadlock(ex))
                {
                    // SQL Server rolled back the transaction. Retry from a fresh context.
                }
            }
        }

        private static bool IsDeadlock(Exception exception)
        {
            for (var cause = exception; cause != null; cause = cause.InnerException)
                if (cause is SqlException sql && sql.Number == 1205) return true;
            return false;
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
