-- Chạy trên database đích. Lần đầu giữ @Apply = 0 để xem trước;
-- đổi thành 1 và chạy lại để bổ sung nhóm còn thiếu.
-- Không thay đổi nhóm/thành viên/quyền menu đã có.
SET NOCOUNT ON;
SET XACT_ABORT ON;

DECLARE @Apply bit = 0;
DECLARE @Departments TABLE (IdDept varchar(10) NOT NULL PRIMARY KEY);
INSERT @Departments (IdDept) VALUES
('70'), ('7010'), ('73'), ('7310'), ('7320'),
('74'), ('7410'), ('7420'), ('77'), ('7710'),
('7720'), ('7730'), ('78'), ('7810'), ('7820');

IF @Apply = 0
BEGIN
    SELECT d.IdDept AS [部門代號], dep.DisplayName AS [部門名稱],
           N'ISO14001組' AS [群組名稱],
           CASE WHEN dep.Id IS NULL THEN N'部門不存在'
                WHEN COUNT(g.Id) > 1 THEN N'群組已重複，請檢查'
                WHEN COUNT(g.Id) = 1 THEN N'已存在，保留'
                ELSE N'待新增' END AS [處理狀態]
    FROM @Departments d
    LEFT JOIN dbo.dm_Departments dep ON dep.Id = d.IdDept
    LEFT JOIN dbo.dm_Group g ON g.IdDept = d.IdDept AND g.DisplayName = N'ISO14001組'
    GROUP BY d.IdDept, dep.Id, dep.DisplayName
    ORDER BY d.IdDept;
    RETURN;
END;

BEGIN TRY
    BEGIN TRANSACTION;

    IF EXISTS (SELECT 1 FROM @Departments d
               WHERE NOT EXISTS (SELECT 1 FROM dbo.dm_Departments dep WITH (HOLDLOCK)
                                 WHERE dep.Id = d.IdDept))
        THROW 51009, N'指定部門不存在，未新增任何群組。請先執行預覽。', 1;

    -- Giữ khóa đến cuối transaction để các lần chạy đồng thời không tạo trùng.
    INSERT dbo.dm_Group (DisplayName, Describe, Prioritize, IdDept)
    OUTPUT inserted.Id AS [群組代號], inserted.IdDept AS [部門代號],
           inserted.DisplayName AS [群組名稱]
    SELECT N'ISO14001組', N'ISO14001文件瀏覽', 0, d.IdDept
    FROM @Departments d
    WHERE NOT EXISTS (SELECT 1 FROM dbo.dm_Group g WITH (UPDLOCK, HOLDLOCK)
                      WHERE g.DisplayName = N'ISO14001組' AND g.IdDept = d.IdDept);

    COMMIT TRANSACTION;
END TRY
BEGIN CATCH
    IF XACT_STATE() <> 0 ROLLBACK TRANSACTION;
    THROW;
END CATCH;
