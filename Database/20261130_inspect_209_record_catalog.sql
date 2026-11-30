SELECT s.name AS SchemaName, t.name AS TableName, p.rows AS [RowCount]
FROM sys.tables t
JOIN sys.schemas s ON t.schema_id = s.schema_id
JOIN sys.partitions p ON t.object_id = p.object_id AND p.index_id IN (0,1)
WHERE t.name = 'dt209_RecordCode';
SELECT OBJECT_SCHEMA_NAME(parent_object_id) AS SchemaName,
       OBJECT_NAME(parent_object_id) AS ReferencingTable, name AS ForeignKeyName
FROM sys.foreign_keys WHERE referenced_object_id = OBJECT_ID('dbo.dt209_RecordCode');
SELECT OBJECT_SCHEMA_NAME(referencing_id) AS SchemaName,
       OBJECT_NAME(referencing_id) AS ReferencingObject
FROM sys.sql_expression_dependencies WHERE referenced_id = OBJECT_ID('dbo.dt209_RecordCode');
IF COL_LENGTH('dbo.dt209_Base', 'IdRecordCode') IS NOT NULL
    EXEC(N'SELECT COUNT(*) AS DocumentsWithLegacyCode FROM dbo.dt209_Base WHERE IdRecordCode <> 0;');
