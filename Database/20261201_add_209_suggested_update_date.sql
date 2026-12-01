-- Chạy trước khi triển khai ứng dụng có trường ngày đề nghị cập nhật module 209.
-- Giữ NULL cho dữ liệu cũ; UI/Business bắt buộc ngày khi thêm hoặc sửa nội dung.
SET XACT_ABORT ON;
BEGIN TRANSACTION;
IF OBJECT_ID(N'dbo.dt209_Forms', N'U') IS NULL
    THROW 51000, N'Chưa cài đặt bảng dt209_Forms.', 1;
IF COL_LENGTH(N'dbo.dt209_Forms', N'SuggestedUpdateDate') IS NULL
    ALTER TABLE dbo.dt209_Forms ADD SuggestedUpdateDate date NULL;
COMMIT;
