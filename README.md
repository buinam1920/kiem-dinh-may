# Kiểm Định Máy

Một file `KiemDinhMay.exe` chép vào USB, mở trên laptop hoặc PC cũ để kiểm tra trước khi mua.
Không cài đặt, không cần mạng, chỉ đọc ổ cứng của máy được kiểm. Báo cáo lưu vào `bao-cao` cạnh app.

![Trang đầu của Kiểm Định Máy](docs/anh/trang-dau.png)

## Giao diện
| Cấu hình thật của máy | Chạy tải |
|---|---|
| ![Trang cấu hình](docs/anh/cau-hinh.png) | ![Trang chạy tải đang kiểm RAM](docs/anh/chay-tai.png) |
| **Thử bàn phím** | **Thử touchpad** |
| ![Trang thử bàn phím](docs/anh/ban-phim.png) | ![Trang thử touchpad](docs/anh/touchpad.png) |

Trang cuối cho biết nên mua, trả giá hay bỏ, và còn mục nào chưa kiểm:

![Trang kết luận](docs/anh/ket-luan.png)

## Dùng
1. Chép `dist/KiemDinhMay.exe` vào USB, cắm vào máy định mua, bấm đúp.
2. Bấm **Mở lại bằng quyền Admin** nếu người bán đồng ý (cần cho phần ổ cứng).
3. **Bắt đầu quét** (khoảng 30 giây), rồi làm theo các bước bên trái.

## Kiểm gì
| Tự động | Người dùng thử, app hướng dẫn |
|---|---|
| Cấu hình, pin, SMART, lịch sử lỗi Windows, máy thuộc công ty | Màn hình, bàn phím, touchpad |
| Đọc rải khắp ổ cứng | Loa, micro, webcam |
| RAM, CPU, VRAM, card, CPU + card cùng lúc (đều đối chiếu kết quả) | Cổng USB, sạc, mạng, ngoại hình |

Nếu máy sập khi đang chạy tải, lần mở sau app tự báo lỗi đó.

## Giới hạn
- Cần Windows 10/11 64-bit. Smart App Control, chế độ S hoặc phần mềm diệt virus có thể chặn vì app chưa có chữ ký số.
- Phải có driver card đồ họa thì mới test được card.
- Không đọc được nhiệt độ CPU (cần cài driver); app đo mức tụt tốc độ thay thế.
- Chỉ kiểm được phần RAM đang trống.
- Có thể để thêm OCCT, HWiNFO, GPU-Z, CrystalDiskInfo vào thư mục `tools` cạnh app; app sẽ hiện nút mở.

## Phát triển
`powershell -ExecutionPolicy Bypass -File build.ps1` (cần Python + Pillow, trình biên dịch có sẵn của Windows, cú pháp C# 5).
Tự kiểm: `KiemDinhMay.exe --selftest --sec=8 --only=cpu,ram,vram,gpu --inject=cpu|ram|vram|gpu|nowmi --out=kq.txt`.
`--inject` cố tình tạo lỗi để chắc rằng app bắt được.
Kiểm tra toàn bộ: `tests/chay.ps1`. Việc đang dở và điều chưa kiểm chứng: `docs/TIEP-TUC.md`.
