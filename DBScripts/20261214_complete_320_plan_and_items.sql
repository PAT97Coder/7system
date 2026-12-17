-- Cấu trúc lưu dữ liệu đã được người dùng chạy và cập nhật EDMX.
-- Chỉ chạy một lần khi cột/bảng chưa tồn tại. Menu và nghiệp vụ xử lý bằng code/LINQ.
USE [DBDocumentManagementSystem];
GO
ALTER TABLE dbo.dt320_Plan ADD IdAdt int NULL;
GO
CREATE TABLE dbo.dt320_PlanParticipant
(
    Id int IDENTITY(1,1) NOT NULL PRIMARY KEY,
    IdPlan int NOT NULL,
    IdUser varchar(10) NOT NULL,
    RoleType tinyint NOT NULL,
    SequenceNo int NOT NULL
);
GO
