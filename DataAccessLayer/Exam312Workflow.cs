using System;

namespace DataAccessLayer
{
    public partial class Exam312Workflow
    {
        public int ExamId { get; set; }
        public int RootExamId { get; set; }
        public int? ParentExamId { get; set; }
        public int RetakeNumber { get; set; }
        public DateTime? CreatedNotifyDate { get; set; }
        public DateTime? GradingNotifyDate { get; set; }
        public DateTime? CompletedAt { get; set; }
    }
}
