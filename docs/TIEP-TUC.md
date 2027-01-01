# Tiếp tục từ đây (chốt ngày 01/01/2027)

## Đang ở đâu
- App đã dùng được: một file `dist/KiemDinhMay.exe`, mở thẳng từ USB, 10 bước từ quét cấu hình đến kết luận.
- Điểm từng vòng hội đồng nằm ở bảng bên dưới, thay đổi của từng vòng ở `docs/hoi-dong.md`.
- Sau vòng 23 đã làm đẹp giao diện (`Style.xaml`, `Ui.cs`, `Manual.cs`): chỉ đổi hình thức, không đổi cách chấm.
- **Vòng 29: cả 3/3 model hài lòng, không còn lỗi nặng.** Sau đó chỉ sửa thêm vài lỗi nhỏ các model nêu, chưa đưa chấm lại.
- Vòng 24 đến 27 chủ yếu sửa phần theo dõi sạc. `ChargeWatch` đã viết gọn lại sau vòng 27, không nên vá thêm khi chưa thử pin thật.

## Làm gì tiếp, theo thứ tự
1. **Thử trên máy thật** (việc giá trị nhất, chưa làm): chép exe vào USB, mở trên một laptop có card rời (ví dụ RTX 3060) bằng quyền Admin, chạy hết các bước, rồi xem file trong `bao-cao`.
2. Đề bài hội đồng ở `docs/hoi-dong.md`. Chấm thêm trên máy này ít tác dụng, nên ưu tiên việc 1.
3. Sửa những gì máy thật hoặc Astra chỉ ra. Opus khuyên không thêm luật vào phần gộp kết quả khi quét lại (`Carry` trong `Ui.cs`) nếu máy thật chưa gặp lỗi.

## Chưa kiểm chứng được
Máy dùng để viết app (Intel HD 620, không pin, không quyền Admin) không thử được:
- Card NVIDIA, AMD; máy có hai card; nhiệt độ card.
- Pin và sạc thật (mới thử bằng bản giả lập), micro thật.
- SMART và đọc rải ổ cứng (cần Admin), ổ đọc chậm hoặc treo.
- Mở lại bằng quyền Admin giữa chừng.

## Điểm hội đồng
"có" / "không" là hài lòng hay chưa.

| Vòng | Opus 5.6 | GPT-6.3 Astra | Gemini 4 Neon |
|---|---|---|---|
| 1 | 6 | 7 | 7.5 |
| 2 | 7.5 | 7.5 | 8 |
| 3 | 8 | 7.8 | 8.5 |
| 4 | 8.7 không | 8.2 | 9 có |
| 5 | 9 có | 8.6 | 9.2 có |
| 6 | 9.2 có | 8.8 | 9.3 có |
| 7 | 9.3 có | 8.8 | 9.4 có |
| 8 | 9.3 có | 8.8 không | 9.5 có |
| 9 | 9.2 không | 8.8 không | 9.2 không |
| 10 | 9.2 không | 8.8 không | 9.3 không |
| 11 | 9.3 có | 8.8 không | 9.5 có |
| 12 | 9.4 có | 9.0 không | 9.6 có |
| 13 | 9.5 có | 9.1 không | 9.7 có |
| 14 | 9.5 có | 9.1 không | 9.7 có |
| 15 | 9.6 có | 9.1 không | 9.8 có |
| 16 | 9.6 có | 9.2 không | 9.8 có |
| 17 | 9.6 có | 9.3 không | 9.8 có |
| 18 | 9.6 có | 9.3 không | 9.8 có |
| 19 | 9.6 có | 9.3 không | 9.8 có |
| 20 | 9.6 có | 9.3 không | 9.8 có |
| 21 | 9.4 không | không có điểm (hết lượt) | 9.8 có |
| 22 | 9.4 không | chưa chạy | 9.7 có |
| 23 | 9.6 có | chưa chạy | 9.7 có |
| 24 | chưa chạy | 9.4 không | chưa chạy |
| 25 | 9.6 có | 9.4 không | 9.7 có |
| 26 | 9.6 có | 9.4 không | 9.7 có |
| 27 | 9.6 có | 9.4 không | 9.7 có |
| 28 | 9.6 có | 9.4 không | 9.7 có |
| 29 | 9.6 có | 9.6 có | 9.7 có |

## Cần để ý khi thử pin thật
- Pin tụt dần trong khi Windows vẫn báo "đang nạp", rồi nhích lên 1%: app có thể hiện xanh nhầm. Chỉ sửa nếu gặp thật.

## Chờ người dùng quyết định
- USB bị khóa ghi: app lưu báo cáo tạm vào thư mục TEMP của máy đang kiểm và có báo ở trang đầu. Việc này lệch quy tắc "không ghi vào ổ của máy được kiểm". Bỏ đi thì sẽ không lưu được báo cáo trong trường hợp đó.

## Đã cân nhắc và không làm
- Báo BitLocker: người mua thường cài lại Windows.
- Giữ toàn bộ kết quả khi mở lại bằng quyền Admin: app chỉ nhắc nên mở Admin từ đầu.
- Tự xóa "pin phồng" khi quét lại thấy máy bàn: đó là điều người dùng tận mắt thấy, có nút "Tôi bấm nhầm".
- Thêm thư viện giao diện: HandyControl là thư viện duy nhất trong số đã xem ghi rõ chạy được .NET 4.6, nhưng là DLL ngoài. WPF UI, ModernWpf 1.x, MaterialDesign, MahApps bản mới đều cần 4.6.2. Tự viết kiểu trong `Style.xaml` là đủ.
- Chữ ký số: tốn tiền, nên Windows có thể cảnh báo khi mở lần đầu.

## Kiểm tra lại sau khi sửa
```
powershell -ExecutionPolicy Bypass -File build.ps1
powershell -ExecutionPolicy Bypass -File tests\chay.ps1        (khoảng 1,5 phút)
powershell -ExecutionPolicy Bypass -File tests\chay.ps1 -Anh   (mở app thật, chụp mọi trang)
```
- `KHÁC` nghĩa là kết quả lệch `tests/mau`. Nếu lệch đúng ý định sửa thì chép `tests/tam/<tên>/kq.txt` đè lên file mẫu.
- Mẫu lấy trên máy Intel HD 620. Chạy ở máy khác có thể lệch vài dòng do phần cứng.
- `sac.ps1` dùng bản app giả lập pin, `chay.ps1` tự dựng.
