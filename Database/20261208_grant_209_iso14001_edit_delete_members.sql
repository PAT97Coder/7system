-- Chạy một lần trên database của 7system sau khi đã tạo các nhóm ISO14001.
-- Các thành viên mới về sau được thêm thủ công qua màn hình quản lý nhóm.
SET NOCOUNT ON;
SET XACT_ABORT ON;

DECLARE @TargetGroupId int;
DECLARE @TargetGroupCount int;
DECLARE @AddedCount int;

BEGIN TRY
    BEGIN TRANSACTION;

    SELECT @TargetGroupId = MIN(g.Id), @TargetGroupCount = COUNT(*)
    FROM dbo.dm_Group g WITH (UPDLOCK, HOLDLOCK)
    WHERE g.DisplayName = N'ISO14001文件【編輯及刪除】';

    IF @TargetGroupCount <> 1
        THROW 51009, N'「ISO14001文件【編輯及刪除】」群組不存在或重複。', 1;

    INSERT dbo.dm_GroupUser (IdGroup, IdUser)
    SELECT DISTINCT @TargetGroupId, u.Id
    FROM dbo.dm_Group g
    INNER JOIN dbo.dm_GroupUser m ON m.IdGroup = g.Id
    INNER JOIN dbo.dm_User u ON u.Id = m.IdUser
    WHERE g.DisplayName = N'ISO14001組'
      AND NOT EXISTS (
          SELECT 1
          FROM dbo.dm_GroupUser existing WITH (UPDLOCK, HOLDLOCK)
          WHERE existing.IdGroup = @TargetGroupId AND existing.IdUser = u.Id
      );

    SET @AddedCount = @@ROWCOUNT;
    COMMIT TRANSACTION;

    SELECT @AddedCount AS [新增成員數];
END TRY
BEGIN CATCH
    IF XACT_STATE() <> 0 ROLLBACK TRANSACTION;
    THROW;
END CATCH;
