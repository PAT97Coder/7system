# Xuất kết quả module 312

Tại **kỳ thi / uc312_ExamMgmt → 出表**, chọn tháng bắt đầu và kết thúc (MM/yyyy, cho phép qua nhiều năm), rồi chọn nơi lưu một file Excel có hai sheet. Tài khoản cần quyền `uc312_ExamMgmt`; BUS kiểm tra lại khi đọc dữ liệu. Không sửa dữ liệu SQL hoặc gọi gửi Notes.

Mẫu được sao chép nguyên byte từ `09.7system/312_Diem_ThiLai.xlsx` vào `KnowledgeSystem/AppResources/312/312_Diem_ThiLai.xlsx`, được copy tới output khi build. Không chỉnh sửa file gốc. Cần triển khai mẫu cùng ứng dụng.

- **理論考試成績表**: mỗi phân công trong kỳ gốc một dòng, xếp ngày tạo kỳ rồi Id kỳ, mã nhân viên. Điểm tổng chính thức từ A, gồm điểm tự luận đã chấm; không nhân trọng số hoặc lấy điểm cao nhất.
- **補考成績表**: mỗi lần thi lại một dòng, gồm mã/tên, tên kỳ gốc, điểm gốc, tên kỳ thi lại, điểm thi lại. Xếp theo kỳ gốc → mã → số lần thi lại → Id bài. Lặp thông tin gốc trên từng dòng để lọc Excel, không gộp người giữa các dòng.
- Khoảng thời gian lấy theo `CreateAt` của kỳ gốc: từ đầu tháng bắt đầu đến trước đầu tháng sau tháng kết thúc. Lấy toàn bộ lần thi lại liên kết về các kỳ này đến lúc xuất, dù ngoài khoảng tháng đã chọn. Không đoán kỳ thi lại từ tên `_R`.
- Bài chưa nộp ghi `Chưa nộp / 尚未提交`; bài chưa chấm hết hoặc chưa có điểm ghi `Chờ chấm / 待評分`, không xuất điểm tạm cũ. Bài cũ đã nộp, thiếu snapshot nhưng có đủ Score/IsPass sẽ dùng điểm kết quả đã lưu. Thiếu snapshot và thiếu kết quả cuối thì báo rõ Id bài; JSON hỏng vẫn báo lỗi, không tạo điểm giả.
- Mỗi người có thể xuất hiện ở nhiều kỳ gốc. Kỳ không có workflow được hiểu là kỳ chính theo dữ liệu hiện có; các kỳ mới liên kết thi lại qua `dt312_ExamWorkflow`. Cần migration workflow đã có; không tự chạy migration khi xuất.
- Hai sheet giữ tiêu đề/logo/độ rộng cột của mẫu. Code bổ sung định dạng dòng dữ liệu, gộp D–E cho cột kỳ thi biểu 1, ngày xuất/khoảng tháng tại dòng 4, mở rộng vùng in và lặp hàng tiêu đề. Không thêm cột kết quả ngoài mẫu người dùng.
- Ghi file tạm cùng thư mục rồi thay file đích sau khi lưu thành công; cấm ghi đè mẫu nguồn.

## Source

`BusinessLayer/dt312/dt312_ResultExportBUS.cs`: quyền, truy vấn chỉ đọc, phân loại kỳ và trạng thái điểm.

`Exam312ResultExcel.cs`: điền mẫu bằng EPPlus. `f312_ExportPeriod.cs`: chọn tháng. `uc312_ExamMgmt.cs`: nối nút xuất và chọn nơi lưu.

## Kiểm chứng 03/12/2026

Build đầy đủ Debug/AnyCPU vào `D:\Temp\Exam312ExportBuild` thành công. Không ghi đè DLL ứng dụng đang mở.

Chạy `powershell -NoProfile -ExecutionPolicy Bypass -File Tests/Exam312/Run-ResultExportTests.ps1`: **17 kiểm tra đạt**, gồm thứ tự kỳ/người/lần thi lại; R1/R2 ngoài khoảng; bỏ người đạt kỳ đầu khỏi biểu 2; thiếu hồ sơ; điểm tạm tự luận; logo/gộp ô/điểm số thực; phạm vi/lặp tiêu đề; 45 dòng/vùng in; hash mẫu; quyền; khoảng đảo; DB `.153` có mẫu kỳ 14 và R1; một tháng; không dữ liệu.

Phần dữ liệu giả chỉ tạo file Excel, không ghi SQL. Phần tích hợp đọc `DBDocumentManagementSystem` trên `10.198.138.153`, không ghi DB. File thật `312_202601_202703.xlsx` có 6 dòng kỳ chính và 2 dòng thi lại; file `312_202612.xlsx` có 3 dòng kỳ chính với điểm 100/58/59 và hai dòng `_R1` chưa nộp. Các file nằm tại `KnowledgeService/Srv312WireRodEmployeeEval/Preview/Excel312`.

Đã kiểm tra cấu trúc/nội dung workbook bằng EPPlus; chưa xác nhận bản in vật lý hoặc trực tiếp thao tác hộp xuất trên máy người dùng. Chưa triển khai binary vào ứng dụng đang sử dụng, chưa commit/push. B và các SRV khác không thay đổi trong yêu cầu xuất này.

### Sửa tương thích bài cũ

Đã tái hiện lỗi khi xuất 12/2025 → 12/2027: bài Id 2 ở `.153` có điểm 90/IsPass=True nhưng không có ExamData. Bản xuất trước yêu cầu snapshot nên chặn toàn bộ báo cáo. Đã sửa như quy tắc trên, đồng thời hiển thị chi tiết lỗi dữ liệu khi xuất. Build lại thành công và **21 kiểm tra đạt**, bao gồm xuất đầy đủ khoảng 12/2025 → 12/2027 và kiểm tra bài Id 2 giữ đúng 90 điểm. File thử `312_202512_202712.xlsx`. Không sửa dữ liệu SQL để chữa lỗi.
