-- Phụ lục 3 có chi tiết từ hàng 7. Mẫu R1 tiếp tục có chi tiết từ hàng 9.
SET XACT_ABORT ON;
BEGIN TRY
    BEGIN TRANSACTION;

    IF OBJECT_ID(N'dbo.dt311_ContractorAcceptanceItem', N'U') IS NULL
        THROW 51311, N'找不到外包工作驗收明細資料表。', 1;

    IF OBJECT_ID(N'dbo.CK_311AcceptanceItem_Values', N'C') IS NOT NULL
        ALTER TABLE dbo.dt311_ContractorAcceptanceItem DROP CONSTRAINT CK_311AcceptanceItem_Values;

    ALTER TABLE dbo.dt311_ContractorAcceptanceItem WITH CHECK
        ADD CONSTRAINT CK_311AcceptanceItem_Values
        CHECK (ExcelRow >= 7 AND Quantity > 0 AND UnitPrice >= 0);

    COMMIT TRANSACTION;
END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
    THROW;
END CATCH;
