# 318 — Kế hoạch tích hợp 7system

1. Khảo sát menu/card, quyền chức năng hiện hành, `dm_UserBUS.CheckLogin`, mapping EF6 và schema SQL thật. `dm_UserBUS.CheckLogin` hiện giải mã `SecondaryPassword`; không đưa thuật toán hay bí mật này sang UI/web client. Việc đổi lưu mật khẩu phải phối hợp cả desktop và API.
2. Thiết kế SQL script `Database/` cho `dt318_*`, EF6 Database First và EF Core Database First của web từ cùng schema. Trong 7system chỉ dùng EF6/LINQ qua DataAccessLayer và BusinessLayer; không nhúng SQL vào runtime.
3. Tạo business services cho thiết bị, transfer, schedule, form, task, abnormality và report; mỗi method kiểm tra UserId, nhóm và `IdDept`. Dùng `rowversion` xử lý ghi đồng thời desktop/web.
4. Tạo `FluentModuleForm` 318, các `XtraUserControl` và dialog qua Designer. Danh sách dùng GridControl/TreeList, toolbar BarManager, hành động theo dòng ở menu chuột phải. Cập nhật card/menu theo permission.
5. Integration test trên DB thử: đọc/ghi chéo desktop/web, chuyển giao, version, quyền hai bộ phận, xung đột rowversion. Sau đó mới xem xét migration/triển khai production.

Màn hình quản lý xung đột cần hiển thị hai mốc giờ và lý do server đánh dấu chờ duyệt; thao tác chọn kết quả chính thức ghi người duyệt, thời điểm và lý do. Desktop áp dụng cùng giới hạn ảnh 2 MB và 5 ảnh/bản ghi khi tạo dữ liệu, và không tự chọn kết quả có giờ chưa xác minh.

Chưa biết tên DB, cấu trúc 318 đang có và chính sách nhóm toàn hệ thống; xác minh trước khi viết SQL. Không thay đổi production trong giai đoạn này.
