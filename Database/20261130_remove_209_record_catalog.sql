-- Run with the application version that no longer maps the legacy catalogue.
-- Back up dt209_RecordCode and dt209_Base(Id, IdRecordCode) before running.
SET XACT_ABORT ON;
BEGIN TRANSACTION;
IF OBJECT_ID('dbo.dt209_RecordCode', 'U') IS NOT NULL
   AND COL_LENGTH('dbo.dt209_Base', 'IdRecordCode') IS NOT NULL
BEGIN
    -- Preserve handwritten values, including intentionally empty text.
    EXEC(N'UPDATE b SET Articles = r.Articles
           FROM dbo.dt209_Base b
           JOIN dbo.dt209_RecordCode r ON b.IdRecordCode = r.Id
           WHERE b.Articles IS NULL;');
END;

IF COL_LENGTH('dbo.dt209_Base', 'IdRecordCode') IS NOT NULL
BEGIN
    DECLARE @DefaultName sysname;
    SELECT @DefaultName = dc.name
    FROM sys.default_constraints dc
    JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
    WHERE dc.parent_object_id = OBJECT_ID('dbo.dt209_Base') AND c.name = 'IdRecordCode';
    IF @DefaultName IS NOT NULL
    BEGIN
        DECLARE @DropDefault nvarchar(512) = N'ALTER TABLE dbo.dt209_Base DROP CONSTRAINT ' + QUOTENAME(@DefaultName);
        EXEC(@DropDefault);
    END;
    ALTER TABLE dbo.dt209_Base DROP COLUMN IdRecordCode;
END;
IF OBJECT_ID('dbo.dt209_RecordCode', 'U') IS NOT NULL
    DROP TABLE dbo.dt209_RecordCode;
COMMIT TRANSACTION;
