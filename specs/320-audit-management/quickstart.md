# Sử dụng phần 320 sau khi cập nhật EDMX

Database đã được người dùng bổ sung dt320_Plan.IdAdt và dt320_PlanParticipant, rồi cập nhật EDMX. Không cần chạy thêm SQL. File DBScripts/20261214_complete_320_plan_and_items.sql chỉ lưu lại đúng cấu trúc đã chạy; không chạy lại trên database này.

1. Build và mở lại ứng dụng. Trong menu 稽核管理系統 sẽ có 稽核計劃 và 稽核項目管理 do code tạo. Hai mục dùng quyền truy cập 320 hiện có, không chèn menu/quyền vào database.
2. Vào 稽核項目管理, bấm 新增 để thêm tên và chu kỳ. Chuột phải để 修改/刪除. Chỉ có hai cột 稽核項目 và 週期; xóa đánh dấu và giữ dữ liệu kế hoạch cũ.
3. Mở form thêm kế hoạch, chọn hạng mục. Chu kỳ tự điền, không sửa độc lập. Nhập tên/ngày, chọn file 計劃表 và thêm nhân sự ở cả hai nhóm.
4. Có thể thêm người nhận thông báo và người xác nhận. Bấm 確認 để lưu. Danh sách này chỉ lưu nhân sự/thứ tự, chưa gửi thông báo hoặc thực thi phê duyệt.
5. Kế hoạch mới xuất hiện trong danh sách. Nhấp đúp tên file 計劃表 để mở. File báo cáo vẫn được tải và xem qua chức năng hiện có.

## Kiểm tra trên môi trường dữ liệu thử

- Thêm/sửa/xóa hạng mục; kiểm tra chu kỳ trên form mới và chu kỳ kế hoạch cũ.
- Lưu kế hoạch với nhiều đơn vị, đơn vị có mặt ở cả hai nhóm và hai danh sách tùy chọn.
- Kiểm tra Plan.IdAdt -> dm_Attachment, PlanDepartment/PlanUser và PlanParticipant theo SequenceNo.
- Kiểm tra trường thiếu, người trùng, file không tồn tại, hạng mục đã xóa/thay chu kỳ trong lúc form đang mở.
- Kiểm tra lỗi ghi database và việc dọn file vừa sao chép; kiểm tra tải/mở file báo cáo.

Xem verification.md để phân biệt kiểm tra đã chạy và kiểm tra database còn cần thực hiện.
