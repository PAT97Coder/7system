-- Chuẩn hóa số hóa đơn dương chỉ gồm chữ số ASCII, tối thiểu 8 ký tự khi lưu.
-- Mặc định xem trước. Đổi @Apply thành 1 để cài trigger và cập nhật dữ liệu cũ.
SET NOCOUNT ON;
SET XACT_ABORT ON;

DECLARE @Apply bit = 0;

IF DB_NAME() <> N'DBDocumentManagementSystem'
    THROW 51009, N'請在 DBDocumentManagementSystem 資料庫執行此指令碼。', 1;

IF @Apply = 0
BEGIN
    SELECT COUNT(*) AS [待補零筆數]
    FROM dbo.dt311_Invoice
    WHERE DATALENGTH(InvoiceNumber) BETWEEN 2 AND 14
      AND DATALENGTH(InvoiceNumber) = 2 * LEN(InvoiceNumber)
      AND InvoiceNumber COLLATE Latin1_General_100_BIN2 NOT LIKE N'%[^0-9]%'
      AND InvoiceNumber COLLATE Latin1_General_100_BIN2 LIKE N'%[1-9]%';
    RETURN;
END;

BEGIN TRY
    BEGIN TRANSACTION;

    -- SQL Server 2014 chưa hỗ trợ CREATE OR ALTER TRIGGER.
    DECLARE @TriggerVerb nvarchar(6) = CASE
        WHEN OBJECT_ID(N'dbo.TR_dt311_Invoice_NormalizeInvoiceNumber', N'TR') IS NULL THEN N'CREATE'
        ELSE N'ALTER'
    END;
    DECLARE @TriggerSql nvarchar(max) = @TriggerVerb + N' TRIGGER dbo.TR_dt311_Invoice_NormalizeInvoiceNumber
ON dbo.dt311_Invoice
AFTER INSERT, UPDATE
AS
BEGIN
    IF ROWCOUNT_BIG() = 0 RETURN;
    SET NOCOUNT ON;

    IF NOT UPDATE(InvoiceNumber)
       OR TRIGGER_NESTLEVEL(OBJECT_ID(N''dbo.TR_dt311_Invoice_NormalizeInvoiceNumber'')) > 1
        RETURN;

    UPDATE invoice
    SET InvoiceNumber = RIGHT(N''00000000'' + incoming.InvoiceNumber, 8)
    FROM dbo.dt311_Invoice invoice
    INNER JOIN inserted incoming ON incoming.TransactionID = invoice.TransactionID
    WHERE DATALENGTH(incoming.InvoiceNumber) BETWEEN 2 AND 14
      AND DATALENGTH(incoming.InvoiceNumber) = 2 * LEN(incoming.InvoiceNumber)
      AND incoming.InvoiceNumber COLLATE Latin1_General_100_BIN2 NOT LIKE N''%[^0-9]%''
      AND incoming.InvoiceNumber COLLATE Latin1_General_100_BIN2 LIKE N''%[1-9]%'';
END;';
    EXEC sys.sp_executesql @TriggerSql;

    UPDATE dbo.dt311_Invoice
    SET InvoiceNumber = RIGHT(N'00000000' + InvoiceNumber, 8)
    WHERE DATALENGTH(InvoiceNumber) BETWEEN 2 AND 14
      AND DATALENGTH(InvoiceNumber) = 2 * LEN(InvoiceNumber)
      AND InvoiceNumber COLLATE Latin1_General_100_BIN2 NOT LIKE N'%[^0-9]%'
      AND InvoiceNumber COLLATE Latin1_General_100_BIN2 LIKE N'%[1-9]%';

    DECLARE @Updated int = @@ROWCOUNT;
    COMMIT TRANSACTION;

    SELECT @Updated AS [已補零筆數];
END TRY
BEGIN CATCH
    IF XACT_STATE() <> 0 ROLLBACK TRANSACTION;
    THROW;
END CATCH;
