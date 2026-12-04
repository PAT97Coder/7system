# Workflow SRV312: chờ chấm, kết quả, thi lại

Phần A bổ sung BUS service-only `BusinessLayer/dt312/dt312_ExamWorkflowBUS.cs` và migration `Database/20261201_add_312_exam_workflow.sql`. Không thay đổi code UI thi/chấm hoặc EDMX; trạng thái service lưu qua DTO/SQL có tham số trong bảng riêng `dt312_ExamWorkflow`.

SRV312 ở KnowledgeService phụ trách điều phối. Khi mọi người nộp mới gửi yêu cầu chấm; khi mọi bài đã có điểm/kết quả và tự luận đã chấm mới tạo thi lại cho người trượt và gửi kết quả. Thi lại dùng cùng phân công `dt312_ExamUser`, vì vậy xuất hiện tại màn hình thi/quản lý hiện tại; A random đề như cũ. `_R1/_R2/...` liên kết về kỳ gốc, không làm lùi lịch tạo kỳ chính và không ảnh hưởng vòng chọn nhân viên. Không gửi thông báo phân công riêng cho thi lại.

Đọc hướng dẫn build, preview, kiểm thử và triển khai tại `KnowledgeService/Srv312WireRodEmployeeEval/README.md`. Cần dừng SRV312 cũ trước khi migration và thay DLL A/B cùng phiên bản. Migration bảo toàn kỳ cũ đã thông báo, không tạo thi lại hồi tố; các kỳ chưa thông báo tiếp tục workflow mới.

Không áp dụng migration vào DB ứng dụng, không gửi Notes thật trong quá trình phát triển. Các thay đổi chưa commit có sẵn của A được giữ nguyên.
