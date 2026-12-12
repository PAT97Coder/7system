using DataAccessLayer;
using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;

namespace BusinessLayer
{
    public sealed class Exam312ExportRow
    {
        public int AttemptId { get; set; }
        public int RootExamId { get; set; }
        public DateTime RootDate { get; set; }
        public string RootName { get; set; }
        public string UserId { get; set; }
        public string UserName { get; set; }
        public int RetakeNumber { get; set; }
        public string ExamName { get; set; }
        public object FirstScore { get; set; }
        public object Score { get; set; }
        public decimal? ChoiceScore { get; set; }
        public decimal? EssayScore { get; set; }
        public bool? IsPass { get; set; }
    }
    public sealed class Exam312ExportData
    {
        public DateTime FromMonth { get; set; }
        public DateTime ToMonth { get; set; }
        public DateTime ExportedAt { get; set; }
        public List<Exam312ExportRow> Main { get; set; } = new List<Exam312ExportRow>();
        public List<Exam312ExportRow> Retakes { get; set; } = new List<Exam312ExportRow>();
    }
    public static class dt312_ResultExportBUS
    {
        public static Exam312ExportData GetData(string userId, DateTime from, DateTime to)
        {
            from = new DateTime(from.Year, from.Month, 1);
            to = new DateTime(to.Year, to.Month, 1);
            if (from > to || to.Year == 9999 && to.Month == 12) throw new ArgumentException("起始月份不可晚於結束月份。");
            using (var db = new DBDocumentManagementSystemEntities())
            {
                userId = (userId ?? "").Trim().ToUpperInvariant();
                bool allowed = (from role in db.dm_UserRole join grant in db.dm_FunctionRole on role.IdRole equals grant.IdRole
                                join fn in db.dm_Function on grant.IdFunction equals fn.Id
                                where role.IdUser == userId && (fn.ControlName == "uc312_ExamMgmt" || fn.ControlName.EndsWith(".uc312_ExamMgmt"))
                                select fn.Id).Any();
                if (!allowed) throw new UnauthorizedAccessException("您沒有考試管理匯出權限。");
                // Consistent snapshot across the two sheets. No write or change to grading data.
                using (var tx = db.Database.BeginTransaction(System.Data.IsolationLevel.RepeatableRead))
                {
                    var flows = dt312_ExamWorkflowBUS.GetWorkflows(db);
                    var retakeIds = flows.Where(w => w.ParentExamId.HasValue).Select(w => w.ExamId).ToList();
                    DateTime end = to.AddMonths(1);
                    var roots = db.dt312_ExamMgmt.AsNoTracking().Where(e => e.CreateAt >= from && e.CreateAt < end && !retakeIds.Contains(e.Id)).ToList();
                    var rootIds = roots.Select(e => e.Id).ToList();
                    var included = rootIds.Concat(flows.Where(w => rootIds.Contains(w.RootExamId)).Select(w => w.ExamId)).Distinct().ToList();
                    var exams = db.dt312_ExamMgmt.AsNoTracking().Where(e => included.Contains(e.Id)).ToList();
                    var attempts = db.dt312_ExamUser.AsNoTracking().Where(a => included.Contains(a.ExamId)).ToList();
                    var ids = attempts.Select(a => a.UserId).Distinct().ToList();
                    var users = db.dm_User.AsNoTracking().Where(u => ids.Contains(u.Id)).ToList();
                    var result = Build(from, to, roots, exams, attempts, flows, users);
                    tx.Commit(); return result;
                }
            }
        }
        public static Exam312ExportData Build(DateTime from, DateTime to, IList<dt312_ExamMgmt> roots,
            IList<dt312_ExamMgmt> exams, IList<dt312_ExamUser> attempts, IList<dt312_ExamWorkflow> flows, IList<dm_User> users)
        {
            var data = new Exam312ExportData { FromMonth = from, ToMonth = to,
                ExportedAt = TimeZoneInfo.ConvertTimeBySystemTimeZoneId(DateTime.UtcNow, "SE Asia Standard Time") };
            foreach (var root in roots.OrderBy(e => e.CreateAt).ThenBy(e => e.Id))
            {
                var first = attempts.Where(a => a.ExamId == root.Id).ToDictionary(a => a.UserId);
                foreach (var exam in exams.Where(e => e.Id == root.Id || flows.Any(w => w.ExamId == e.Id && w.RootExamId == root.Id && w.ParentExamId.HasValue)))
                {
                    int number = exam.Id == root.Id ? 0 : flows.Single(w => w.ExamId == exam.Id).RetakeNumber;
                    foreach (var a in attempts.Where(a => a.ExamId == exam.Id))
                    {
                        if (!first.TryGetValue(a.UserId, out var initial)) throw new InvalidOperationException("補考人員缺少原始試卷：" + a.UserId);
                        var user = users.FirstOrDefault(u => u.Id == a.UserId);
                        var row = new Exam312ExportRow { AttemptId = a.Id, RootExamId = root.Id, RootDate = root.CreateAt,
                            RootName = root.DisplayName, UserId = a.UserId,
                            UserName = string.Join(" ", new[] { user?.DisplayName, user?.DisplayNameVN }.Where(s => !string.IsNullOrWhiteSpace(s))),
                            RetakeNumber = number, ExamName = exam.DisplayName, FirstScore = DisplayScore(initial), Score = DisplayScore(a) };
                        SetScoreDetails(row, a);
                        if (string.IsNullOrWhiteSpace(row.UserName)) row.UserName = a.UserId;
                        (number == 0 ? data.Main : data.Retakes).Add(row);
                    }
                }
            }
            Func<List<Exam312ExportRow>, List<Exam312ExportRow>> sort = rows => rows.OrderBy(r => r.RootDate).ThenBy(r => r.RootExamId)
                .ThenBy(r => r.UserId).ThenBy(r => r.RetakeNumber).ThenBy(r => r.AttemptId).ToList();
            data.Main = sort(data.Main); data.Retakes = sort(data.Retakes); return data;
        }

        private static void SetScoreDetails(Exam312ExportRow row, dt312_ExamUser attempt)
        {
            if (!(row.Score is int)) return;
            row.IsPass = attempt.IsPass;
            if (string.IsNullOrWhiteSpace(attempt.ExamData)) return;

            var answers = JArray.Parse(attempt.ExamData);
            var essays = answers.Where(answer => (bool?)answer["Questions"]["IsEssay"] == true).ToList();
            if (essays.Count == 0)
            {
                row.ChoiceScore = (int)row.Score;
                return;
            }

            var choices = answers.Except(essays).ToList();
            if (choices.Any(answer => (bool?)answer["IsCorrect"] == null && answer["CorrectAnswer"] == null)) return;

            bool weighted = answers.All(answer => (decimal?)answer["MaxScore"] != null);
            decimal choiceScore = choices.Where(answer => (bool?)answer["IsCorrect"]
                ?? dt312_ExamScoring.IsCorrect((string)answer["CorrectAnswer"], (string)answer["UserAnswer"]))
                .Sum(answer => weighted ? (decimal)answer["MaxScore"] : 100m);
            decimal essayScore = essays.Sum(answer => (decimal)answer["EssayScore"]);
            int divisor = weighted ? 1 : answers.Count;
            row.ChoiceScore = Math.Round(choiceScore / divisor, 2, MidpointRounding.AwayFromZero);
            row.EssayScore = Math.Round(essayScore / divisor, 2, MidpointRounding.AwayFromZero);
        }

        private static object DisplayScore(dt312_ExamUser attempt)
        {
            if (!attempt.SubmitAt.HasValue) return "尚未提交";
            // Historical MC results may predate persisted answer snapshots. A completed
            // stored result is sufficient for this score report; do not require review JSON.
            if (string.IsNullOrWhiteSpace(attempt.ExamData))
            {
                if (attempt.Score.HasValue && attempt.IsPass.HasValue) return attempt.Score.Value;
                throw new InvalidOperationException("試卷缺少成績資料，試卷編號：" + attempt.Id);
            }
            if (!dt312_ExamScoring.IsGradingComplete(attempt.ExamData) || !attempt.Score.HasValue) return "待評分";
            return attempt.Score.Value;
        }
    }
}
