# CleanRAM 2026 Classic — 2.0.2

Giữ cửa sổ và biểu tượng gốc, ba ô Giờ/Phút/Giây, nút Chạy/Dừng và bộ đếm ngược.

## Sửa lỗi bản 2.0.0 không dọn được RAM

Bản trước chuyển sang lọc từng tiến trình, mặc định loại trình duyệt và nhiều ứng dụng,
đòi working set >= 64 MB, CPU thấp, và nghỉ 60 giây mỗi tiến trình. Vì vậy nhiều lượt
không có tiến trình nào để dọn. Đây không phải cơ chế của EXE gốc.

Bản 2.0.2 khôi phục đúng thao tác của chương trình native nhúng trong EXE gốc:
`NtSetSystemInformation(SystemMemoryListInformation = 80, MemoryEmptyWorkingSets = 2, 4 byte)`.
Gọi trực tiếp từ C#, không nhúng/thả executable phụ và không chạy CMD.
Đã xóa toàn bộ lớp lọc từng tiến trình và cấu hình loại trừ khỏi bản build;
không giới hạn theo tên app, tài khoản, CPU, dung lượng hoặc số lượng tiến trình.
Windows quyết định những trang bộ nhớ nào có thể trim trong thao tác toàn hệ thống.

## Cách dùng

Đóng bản 2.0.0, mở `artifacts/CleanRAM-2026-Classic-2.0.2/CleanRam2026.exe`,
chấp nhận yêu cầu Administrator của Windows rồi đặt thời gian và bấm Chạy.
Manifest yêu cầu quyền cao ngay khi mở, tương tự hành vi xin quyền của bản gốc.
Không thao tác tự động vào hộp thoại UAC.

- Mỗi lần đếm hết giờ gọi lệnh trim working set toàn hệ thống.
- Không áp dụng danh sách loại trừ, ngưỡng CPU/RAM hoặc cooldown 60 giây của 2.0.0.
  `settings.json` cũ vẫn được giữ trên máy nhưng không điều khiển chế độ này.
- Bật `SeProfileSingleProcessPrivilege` chỉ quanh lời gọi API rồi khôi phục trạng thái trước đó.
- Kiểm tra cả kết quả bật privilege (kể cả ERROR_NOT_ALL_ASSIGNED) và NTSTATUS.
- Nếu thiếu quyền hoặc lỗi, dừng lịch, cho phép sửa thời gian và hiển thị lỗi;
  không báo thành công khi chưa thực hiện.
- Thành công: nhãn ngắn hiển thị thay đổi RAM khả dụng nếu tăng, rồi tiếp tục đếm ngược.
  Di chuột lên nhãn để xem số liệu trước/sau và chi tiết.
- Xử lý trên worker, không dọn chồng nhau. Nút Dừng hủy trước khi bắt đầu native call;
  lời gọi Windows đã bắt đầu không thể hủy giữa chừng.
- Đếm monotonic, lưu thời gian vào `%LOCALAPPDATA%\CleanRam2026\Time.txt`.
  Đọc được Time.txt cũ cạnh EXE nếu chưa có cấu hình riêng.

Nhật ký ở `%LOCALAPPDATA%\CleanRam2026\activity.jsonl`, bản 2.0.2 ghi version,
mode `system-working-sets`, NTSTATUS, Win32 error và RAM khả dụng trước/sau.
Nhật ký xoay khi vượt 1 MB; giữ thêm một file trước đó. Không gửi dữ liệu ra mạng.

## Kiểm chứng

### Các kiểu đóng gói

Không đổi mã ứng dụng hoặc cơ chế dọn RAM; cả ba gói có cùng SHA-256 của DLL ứng dụng.

| Gói | Dung lượng EXE | Điều kiện chạy |
|---|---:|---|
| Standalone | 116,44 MB | Kèm .NET runtime, không cần cài riêng |
| Compressed | 51,91 MB | Kèm runtime; dùng nén single-file chính thức của .NET |
| Lite | 0,50 MB | Cần .NET 10 Desktop Runtime x64 phù hợp cài trên máy |

Build với `build-modern.ps1 -Package Compressed` hoặc `build-modern.ps1 -Package Lite`.
Gói Standalone không đổi vẫn là mặc định. Các gói mới nằm trong thư mục artifacts có
hậu tố `-Compressed` và `-Lite` tương ứng.

Gói Compressed bật `EnableCompressionInSingleFile` và `IncludeNativeLibrariesForSelfExtract`.
Các DLL native đi kèm được runtime .NET giải nén vào thư mục con của `%TEMP%\.net`.
Các assembly được nạp/giải nén theo cơ chế bundle của .NET; không có bộ nạp tùy biến,
không tạo lại executable dọn RAM dưới tên DLL và không chạy CMD.

Nén giúp giảm kích thước file trên đĩa, có thể tăng thời gian khởi động và RAM cần để
giải nén assembly. Chưa benchmark mức tăng này trên ứng dụng GUI với quyền Administrator.
Không bật chế độ giải nén toàn bộ nội dung cũ `IncludeAllContentForSelfExtract`.

Đã chạy 17 kiểm tra từ test host đóng gói theo cùng chế độ nén. Đã kiểm tra bundle,
giải nén dữ liệu để so hash, giữ manifest Administrator và xác nhận DLL ứng dụng giống nhau.
Đây là kiểm tra đóng gói/chức năng, không phải kết quả quét antivirus. Các EXE đóng gói mới
có hash khác bản người dùng đã quét; chưa upload/quét VirusTotal lại các file này và
không bảo đảm số detection bằng 0.

Tham khảo: [Microsoft single-file deployment](https://learn.microsoft.com/en-us/dotnet/core/deploying/single-file/overview).

### Kiểm tra cơ chế dọn RAM

Build: `powershell -NoProfile -ExecutionPolicy Bypass -File .\build-modern.ps1 -Test`.
Cần .NET 10 SDK để build. EXE phát hành kèm runtime, dành cho Windows x64.

Bộ kiểm tra xác nhận bộ đếm, gọi backend toàn hệ thống mỗi chu kỳ, khôi phục privilege,
xử lý NTSTATUS lỗi, hủy trước native call, báo MB theo số đo và không bịa số RAM đã giảm.
Đường thành công/lỗi toàn hệ thống được kiểm tra bằng backend giả lập. Trên token thường
của môi trường build đã xác minh lỗi 1300 (không được cấp privilege), không báo thành công giả.
Các kiểm tra này không thay thế kiểm thử global API bằng token cao.

Chưa chạy thành công global API với quyền Administrator trong môi trường công cụ hiện tại.
Để kiểm tra có chủ đích trên toàn máy từ terminal đã nâng quyền, có thể chạy test executable
với `--system-integration`; hoặc dùng EXE phát hành và xem nhật ký phiên bản 2.0.2.

Đây là trim working set, không sửa memory leak. Dữ liệu có thể được nạp lại; biến động
RAM khả dụng còn chịu ảnh hưởng ứng dụng khác. Bản mới chưa ký số và chưa quét lại VirusTotal.

Tài liệu API: [phnt](https://github.com/winsiderss/systeminformer/blob/master/phnt/include/ntexapi.h),
[Microsoft AdjustTokenPrivileges](https://learn.microsoft.com/en-us/windows/win32/api/securitybaseapi/nf-securitybaseapi-adjusttokenprivileges).
