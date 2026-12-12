# Luồng thông báo SRV312

7system tạo một kỳ bổ khảo cho người trượt sau khi toàn bộ bài của kỳ chính đã có kết quả. SRV312 tạo kỳ chính theo lịch và xử lý các thông báo Notes dựa trên trạng thái nộp bài, chấm tự luận và kết quả.

- Khi kỳ chính được tạo, gửi thông báo cùng danh sách dự thi.
- Khi tất cả người dự thi đã nộp và còn bài tự luận chờ chấm, gửi danh sách chờ chấm cho người có quyền chấm. Quy tắc này áp dụng cho cả kỳ chính và kỳ bổ khảo.
- Nếu có người trượt kỳ chính, đợi 7system tạo kỳ bổ khảo rồi gửi thông báo cùng danh sách chưa đạt.
- Khi tất cả đạt lần đầu hoặc kỳ bổ khảo đã chấm xong, gửi một báo cáo cuối cùng theo mẫu 312 của 7system.

Hướng dẫn mẫu thư, người nhận, build và triển khai nằm tại `KnowledgeService/Srv312WireRodEmployeeEval/PLAN.md`. Script `Database/20261201_add_312_exam_workflow.sql` có thể chạy lại để bổ sung workflow còn thiếu của các kỳ cũ.
