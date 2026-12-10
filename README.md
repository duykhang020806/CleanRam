# CleanRAM 2026 Classic

Tiện ích Windows dọn working set toàn hệ thống, giữ giao diện Clean RAM nhỏ gọn:
Giờ / Phút / Giây, nút **Chạy / Dừng** và đếm ngược.

**Phiên bản hiện tại: 2.0.2 · Windows x64 · .NET 10**

## Tải ứng dụng

Tải từ [GitHub Releases](https://github.com/duykhang020806/cleanram/releases/latest).

| Bản | Dung lượng tham khảo | Yêu cầu |
|---|---:|---|
| `CleanRAM-2.0.2-win-x64.exe` | 116 MB | Chạy độc lập, đã kèm .NET |
| `CleanRAM-2.0.2-win-x64-compressed.exe` | 52 MB | Chạy độc lập, nén single-file chính thức của .NET |
| `CleanRAM-2.0.2-win-x64-lite.exe` | 496 KB | Cần [.NET 10 Desktop Runtime x64](https://dotnet.microsoft.com/en-us/download/dotnet/10.0) |

Các gói có cùng mã ứng dụng và cơ chế dọn. Bản nén có thể dùng thêm RAM và mất thêm
thời gian khởi động để giải nén. Đối chiếu file tải bằng `SHA256SUMS.txt` ở Releases.

## Cách dùng

1. Mở EXE, chấp nhận yêu cầu **Administrator** của Windows.
2. Chọn giờ, phút, giây; thời gian tối thiểu là 5 giây.
3. Bấm **Chạy**. Mỗi lần đếm hết giờ, app dọn rồi bắt đầu chu kỳ tiếp theo.
4. Bấm **Dừng** để ngừng lịch. Di chuột lên nhãn trạng thái để xem kết quả gần nhất.

Không lọc ứng dụng theo tên, tài khoản, CPU, dung lượng hoặc số lượng tiến trình.
App yêu cầu Windows trim working set toàn hệ thống; Windows quyết định những trang
bộ nhớ nào có thể thu hồi. Không đóng ứng dụng hoặc xóa dữ liệu của ứng dụng.

## Cơ chế

Gọi trực tiếp `NtSetSystemInformation` với `SystemMemoryListInformation = 80`
và `MemoryEmptyWorkingSets = 2`. Bật `SeProfileSingleProcessPrivilege` quanh
lời gọi rồi khôi phục trạng thái privilege trước đó.

- Không chạy CMD, không thả chương trình dọn RAM bên thứ ba.
- Giao diện phản hồi trong khi dọn, không chạy các lượt chồng nhau.
- Bộ đếm monotonic không lệch do chỉnh giờ Windows, hỗ trợ đến 100 giờ.
- Kiểm tra lỗi quyền và NTSTATUS; không báo thành công khi API thất bại.
- Ghi RAM khả dụng trước/sau; số thay đổi toàn máy có thể chịu ảnh hưởng ứng dụng khác.

Trim working set không sửa memory leak và không bảo đảm tăng tốc. Dữ liệu cần dùng
có thể được nạp lại. Cơ chế dùng NT API nội bộ nên cần kiểm thử lại khi đổi phiên bản Windows.

## Build từ mã nguồn

Cần Windows x64, Git, PowerShell và [.NET 10 SDK](https://dotnet.microsoft.com/en-us/download/dotnet/10.0).

```powershell
git clone https://github.com/duykhang020806/cleanram.git
cd cleanram
powershell -NoProfile -ExecutionPolicy Bypass -File .\build-modern.ps1 -Test
```

Build các kiểu đóng gói khác:

```powershell
.\build-modern.ps1 -Package Compressed
.\build-modern.ps1 -Package Lite
```

EXE xuất ra `artifacts/CleanRAM-2026-Classic-2.0.2/`, hoặc thư mục tương ứng có hậu tố
`-Compressed` / `-Lite`. Script không cần tải tool tùy biến hoặc binary dọn RAM bên ngoài.

## Kiểm tra

```powershell
dotnet run --project tests/CleanRam2026.Tests -c Release
```

Kiểm tra bộ đếm, quy trình gọi backend toàn hệ thống, hủy trước native call, khôi phục
privilege, xử lý NTSTATUS và số liệu hiển thị. Các đường thành công/lỗi được kiểm tra
bằng backend giả lập; trên tài khoản thường có kiểm tra lỗi privilege thật.

Kiểm thử có chủ đích trên toàn máy cần terminal đã nâng quyền:

```powershell
dotnet run --project tests/CleanRam2026.Tests -c Release -- --system-integration
```

Lệnh này thực sự trim working set toàn hệ thống và kiểm tra tác động lên tiến trình mẫu.
Chưa xác nhận lượt global integration có quyền Administrator trong môi trường build ban đầu.

## Dữ liệu cục bộ

Lưu ở `%LOCALAPPDATA%\CleanRam2026\`:

- `Time.txt`: thời gian đã chọn, định dạng `giờ-phút-giây`.
- `activity.jsonl`: kết quả API và RAM khả dụng trước/sau; xoay khi vượt 1 MB.

Ứng dụng không gửi dữ liệu ra mạng, tự đăng ký khởi động hay thay cấu hình antivirus.
EXE chưa ký Authenticode. Không công bố cam kết mọi engine antivirus đều không cảnh báo;
kết quả quét phụ thuộc đúng file/hash và thời điểm quét.

Xem [ghi chú kỹ thuật](src/CleanRam2026/README.md),
[phân tích bản gốc](docs/ORIGINAL-ANALYSIS.md) và [nguồn gốc tài nguyên](NOTICE.md).
