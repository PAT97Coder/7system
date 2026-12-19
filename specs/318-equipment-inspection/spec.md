# 318 — Màn hình quản lý 7system

`318-DESK-01` Thêm card/menu chức năng **設備點檢管理** với mã 318, hiển thị theo quyền nhóm 318 của bộ phận. Người dùng cuối thấy tiếng Trung phồn thể, font `Microsoft JhengHei UI`. Không dùng module 318 làm tên chung của toàn web app.

`318-DESK-02` Màn hình quản lý gồm danh sách thiết bị, chuyển giao, lịch/slot, biểu mẫu/version, nhiệm vụ, lịch sử, bất thường và dashboard. Mỗi chức năng dùng `XtraUserControl` trong `FluentModuleForm`; dialog riêng cho nhập và xác nhận. Quyền quản lý theo bộ phận; nhân viên chỉ xem dữ liệu được cấp. Mọi thao tác ghi phải kiểm tra lại quyền ở BusinessLayer.

`318-DESK-03` Dùng `dm_User.Id`, `dm_Departments.Id`, `dm_Group`/`dm_GroupUser` có sẵn. Nhóm dự kiến `設備點檢【管理】` và `設備點檢【人員】` theo `IdDept`; không tạo bảng tài khoản/bộ phận/role song song. Trường hợp quyền nhiều bộ phận phải xét từng `IdDept`, không suy từ `dm_User.IdDepartment` duy nhất.

`318-DESK-04` Desktop và web cùng ghi bảng nghiệp vụ `dt318_*` đã được version bằng SQL script. QR và form version bất biến; record lịch sử giữ snapshot bộ phận và biểu mẫu. Desktop không nhận trực tiếp queue ngoại tuyến của web; trạng thái sync/conflict vẫn hiển thị để quản lý xử lý.

Đã chốt: desktop quản lý đầy đủ và có quyền thêm/sửa như web; dùng chung DB và mật khẩu hiện hành. Xung đột hai lần kiểm tra ngoại tuyến do quản lý chọn kết quả chính thức, giữ toàn bộ lịch sử. Trên DB `.153`, 16 bảng `dt318_*` cũ đã được sao lưu rồi xóa ngày 2026-12-19; thiết kế schema mới cần đối chiếu DB hiện hành.

Quyền quản lý lấy từ nhóm `設備點檢【管理】` của từng bộ phận; thành viên chỉ quản lý dữ liệu bộ phận đó. Nhóm này sẽ được thêm dần qua chức năng quản lý nhóm hiện có, không seed đồng loạt. Kiểm tra quyền phải khớp chính xác `dm_Group.IdDept` với bộ phận; nhóm hiện có với `IdDept='*'` không cấp quyền 318 cho mọi bộ phận. Khi chuyển giao đã được hai bên duyệt, nhiệm vụ chưa hoàn thành thuộc bộ phận nhận. Lịch chỉ xét thứ Hai đến thứ Bảy, không xét ca/giờ hoặc ngày nghỉ lễ. Khi thu hồi quyền của nhân viên, giao nhiệm vụ cho nhân viên mới làm lại; kết quả cũ được giữ để quản lý xem xét và không tự trở thành kết quả chính thức.

`318-DESK-05` Màn hình lịch sử/xung đột phải hiển thị giờ thiết bị, giờ server nhận, độ lệch đo được, lý do chờ xem xét (lệch trên 15 phút, giờ chưa xác minh hoặc quyền đã thu hồi) và cho quản lý đúng bộ phận chọn kết quả chính thức với lý do và audit. Ảnh được API giới hạn 2 MB/ảnh và 5 ảnh/bản ghi; desktop dùng cùng quy tắc kiểm tra khi thêm/sửa ảnh. Desktop hiển thị trạng thái queue offline của web và tuổi dữ liệu nếu API cung cấp, nhưng không sửa trực tiếp IndexedDB của web.

## Nghiệm thu

- Quản lý bộ phận A tạo thiết bị, web thấy ngay; web cập nhật hợp lệ, desktop tải lại thấy thay đổi.
- Quản lý A không sửa thiết bị B; người vừa bị thu hồi nhóm không thể ghi qua BusinessLayer.
- Chuyển giao hai bên, phát hành version và xử lý NG giữ đầy đủ audit; không xóa lịch sử.
- Giao diện và Designer theo `AGENTS.md` của repo, cả menu mặc định được localize zh-Hant.
