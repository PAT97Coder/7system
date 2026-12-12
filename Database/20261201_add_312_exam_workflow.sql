SET XACT_ABORT ON;
BEGIN TRANSACTION;
IF OBJECT_ID(N'dbo.dt312_ExamWorkflow', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.dt312_ExamWorkflow (
        ExamId int NOT NULL PRIMARY KEY REFERENCES dbo.dt312_ExamMgmt(Id),
        RootExamId int NOT NULL REFERENCES dbo.dt312_ExamMgmt(Id),
        ParentExamId int NULL REFERENCES dbo.dt312_ExamMgmt(Id),
        RetakeNumber int NOT NULL DEFAULT 0,
        CreatedNotifyDate datetime NULL,
        GradingNotifyDate datetime NULL,
        CompletedAt datetime NULL,
        CONSTRAINT CK_dt312_ExamWorkflow_Retake CHECK
          ((ParentExamId IS NULL AND RetakeNumber = 0 AND RootExamId = ExamId)
           OR (ParentExamId IS NOT NULL AND RetakeNumber > 0))
    );
    CREATE UNIQUE INDEX UX_dt312_ExamWorkflow_Parent ON dbo.dt312_ExamWorkflow(ParentExamId) WHERE ParentExamId IS NOT NULL;
    CREATE UNIQUE INDEX UX_dt312_ExamWorkflow_Round ON dbo.dt312_ExamWorkflow(RootExamId, RetakeNumber);
END;
-- Backfill sessions created by older service builds, including after the table was first installed.
INSERT dbo.dt312_ExamWorkflow(ExamId, RootExamId, RetakeNumber, CreatedNotifyDate, CompletedAt)
SELECT e.Id, e.Id, 0, e.CreateAt, e.FinishNotifyDate
FROM dbo.dt312_ExamMgmt AS e
WHERE NOT EXISTS (SELECT 1 FROM dbo.dt312_ExamWorkflow AS w WHERE w.ExamId = e.Id);
COMMIT;
