IF OBJECT_ID('dbo.dt209_RecordCode', 'U') IS NOT NULL
    THROW 51009, 'Legacy 209 catalogue still exists.', 1;
IF COL_LENGTH('dbo.dt209_Base', 'IdRecordCode') IS NOT NULL
    THROW 51009, 'Legacy 209 catalogue link still exists.', 1;
SELECT COUNT(*) AS DocumentCount FROM dbo.dt209_Base;
