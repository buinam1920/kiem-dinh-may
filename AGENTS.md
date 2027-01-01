# Kiểm Định Máy
- Một file exe duy nhất, .NET Framework 4.6, biên dịch bằng `csc.exe` của Windows nên chỉ dùng cú pháp C# 5.
- Không thêm thư viện ngoài, không kernel driver, không ghi vào ổ của máy được kiểm.
- Windows thiếu thành phần nào thì chỉ mục đó báo "không đọc được"; app không được văng.
- Không bao giờ báo "Tốt" cho mục chưa thật sự kiểm được.
- Chữ trong app: tiếng Việt ngắn, người không rành máy tính đọc hiểu ngay.
- Sửa bài test nào thì chạy lại `--selftest` với `--inject` tương ứng (xem README).
- Đọc `docs/TIEP-TUC.md` trước khi làm tiếp. Sửa xong chạy `build.ps1` rồi `tests/chay.ps1`.
