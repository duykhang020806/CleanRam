# Phân tích bản gốc

Kiểm tra ngày 09/12/2026. Đầu vào chỉ có `CleanRam.exe`, không có project gốc.
Trong workspace phân tích riêng, `recovered-original/` là mã C# được ILSpy 9.1.0.7988 dịch ngược từ file này;
không phải bản sao mã nguồn nguyên bản của tác giả. Tên biến, bố cục và project
được dựng lại. Chưa khôi phục mã nguồn C/C++ của thành phần native nhúng.

## Biên dịch bản gốc (chỉ trong workspace phân tích riêng)

Các file gốc, mã dịch ngược và script `build.ps1` không được phân phối trong repository công khai.

Chạy `powershell -NoProfile -ExecutionPolicy Bypass -File .\build.ps1` tại thư mục này.
Lệnh chỉ bỏ giới hạn chạy script cho tiến trình build hiện tại, không đổi chính sách máy.
Script dùng C# compiler của .NET Framework đã có trên Windows, không cần .NET SDK.
Kết quả: `artifacts/CleanRam.rebuilt.exe`.

Đã biên dịch thành công. Chưa chạy EXE gốc, EXE dựng lại hoặc chương trình nhúng.
Bản dựng lại giữ cơ chế và các lỗi của bản gốc để đối chiếu, chưa phải bản nâng cấp.
Các thông tin dưới đây là kết quả phân tích mẫu gốc, không mô tả mã nâng cấp trong `src/`.
Không có cam kết byte giống hệt EXE gốc hoặc hết cảnh báo antivirus.

Các file `build-resources/*.resources` được trích nguyên byte từ bảng managed
resources của EXE, không nạp/chạy assembly. Build dùng trực tiếp các file này.
Project SDK do ILSpy tạo cần SDK/reference assemblies phù hợp nếu build bằng IDE;
`build.ps1` là đường build đã kiểm chứng tại máy này.

## Nhận dạng mẫu

| Thuộc tính | Kết quả |
|---|---|
| File gốc | CleanRam.exe, 826880 byte |
| SHA-256 gốc | a28168c5d199a012be10b4889fea4ff749d57ce69a393caca34a907366b75294 |
| Metadata | CleanRam 1.0.0.0, Copyright 2021 |
| Managed | .NET Framework 4.5, Windows Forms, ưu tiên tiến trình 32 bit |
| Authenticode | Không có chữ ký số |
| File native nhúng | PE x86 executable, 192512 byte; không có cờ IMAGE_FILE_DLL |
| SHA-256 native | 53cb36665cb3ea7e1635b03c9940b3441c03e7af0736187491c587cc1bc6a517 |

## Cơ chế thực tế

1. `CleanRam/Program.cs`: tự khởi động lại với `Verb = "runas"` để xin Administrator.
2. `CleanRam/Form1.cs`: hẹn dọn theo giờ/phút/giây; chu kỳ tối thiểu 5 giây.
3. `clean()`: giải mã chuỗi Base64, ghi ra `CleanRam.dll` trong working directory.
   File mang đuôi DLL nhưng PE header xác định nó là executable.
4. Gọi `CMD.exe /c CleanRam.dll workingsets`, giấu cửa sổ rồi `WaitForExit()`.
5. Nhánh native được kiểm tra bằng disassembly: ghi command `2`, bật privilege
   số `13` bằng `RtlAcquirePrivilege`, sau đó gọi `NtSetSystemInformation`
   với information class `0x50`, buffer 4 byte. Theo phnt, đây là
   `SystemMemoryListInformation` + `MemoryEmptyWorkingSets`.

Native có chuỗi `Usage: EmptyStandbyList.exe workingsets|modifiedpagelist|standbylist|priority0standbylist`
và đường dẫn PDB `D:\projects\TestPh\Release\TestPh.pdb`. Điều này phù hợp với
EmptyStandbyList; chưa xác minh nó trùng hoàn toàn bản phát hành chính thức của tác giả.
Wrapper này chỉ gọi `workingsets`, không gọi các chế độ purge standby/flush modified.

Working set là phần trang bộ nhớ của tiến trình hiện đang nằm trong RAM vật lý.
Trim làm nhiều trang rời working set: trang sạch có thể ở standby và còn tái sử dụng;
trang bẩn có thể cần ghi về backing store. Lần sử dụng tiếp theo gây page fault,
có thể là soft fault hoặc hard fault cần I/O.
Con số RAM đang dùng có thể giảm mạnh nhưng bộ nhớ đã commit chưa chắc giảm,
không sửa memory leak, không làm RAM vật lý lớn hơn và không chứng minh máy nhanh hơn.
Dọn lặp lại quá dày có thể gây giật, tải lại dữ liệu và thêm I/O.

## VirusTotal và giới hạn kết luận

Chưa đọc được báo cáo VirusTotal của đúng hash; chưa xác định hãng nào báo,
tên detection, ngày scan hay hành vi sandbox. Tra cứu hash không trả về báo cáo
có thể đọc được qua công cụ web. Không upload mẫu lên dịch vụ bên ngoài.

Các đặc điểm đã xác nhận có thể làm heuristic nghi ngờ: nhúng PE dưới dạng Base64,
thả executable ra đĩa với đuôi DLL, chạy qua shell ẩn, xin quyền cao và gọi NT API
tác động bộ nhớ toàn hệ thống. Đây là giả thuyết giải thích cảnh báo, không phải
nguyên nhân được hãng antivirus xác nhận. Không có chữ ký số làm thiếu bằng chứng
nhận dạng nhà phát hành, tự nó không chứng minh có virus.

Không thấy chức năng tải mạng, gửi dữ liệu, tự khởi động cùng Windows hay đánh cắp
thông tin trong phần C# đã khôi phục. Danh sách import native không có thư viện mạng
phổ biến; điều này không loại trừ mọi cách gọi động hoặc mã độc. Phân tích tĩnh
phần native mới tập trung nhánh dọn RAM, chưa kiểm toán mọi nhánh/hàm thư viện.
Không kết luận mẫu an toàn tuyệt đối hoặc cảnh báo chắc chắn là false positive.

## Lỗi đáng sửa

- Chỉ so kích thước `CleanRam.dll` với 192512, không so nội dung/hash.
  Người có thể ghi vào working directory có thể thay thế bằng PE khác cùng kích thước;
  wrapper sẽ cố chạy file đó với quyền đã được nâng cao.
- Dùng đường dẫn tương đối và shell thay vì đường dẫn tuyệt đối/API trực tiếp.
- Không đọc exit code/kết quả dọn; nhãn "Clean RAM" vẫn hiện dù lệnh thất bại.
- `WaitForExit()` chặn UI, không có timeout hoặc hủy.
- Không đo RAM/commit/page faults trước sau, không xét memory pressure.
- Đọc `Time.txt` nhưng không thấy đường ghi lưu cấu hình trong mã khôi phục.
- Chu kỳ có thể rất ngắn; bộ đếm dựa vào giờ hệ thống có thể bị ảnh hưởng khi đổi giờ.

## Hướng nâng cấp cho năm 2026

Nên dùng .NET 10 LTS hoặc .NET Framework 4.8.1 nếu cần giữ cách triển khai cũ,
kiểm tra tương thích Windows/kiến trúc cụ thể trước khi phát hành.
Theo Microsoft tại ngày kiểm tra, .NET 10 LTS còn hỗ trợ đến 14/11/2028.
Target net45 trong metadata không đồng nghĩa máy hiện tại đang chạy runtime 4.5:
.NET Framework 4.x mới có thể chạy ứng dụng cũ qua cơ chế cập nhật tại chỗ.

Nên thay wrapper native Base64 và CMD bằng mã nguồn API rõ ràng; ưu tiên API
được tài liệu hóa như `EmptyWorkingSet` cho tiến trình được chọn. Chế độ trim toàn
hệ thống dùng NT API nội bộ cần tách thành tùy chọn nâng cao, thử nghiệm theo phiên bản OS.
UI xem số liệu nên chạy quyền thường; thao tác cần quyền cao mới gọi helper riêng.

Hiển thị Available RAM, Commit, working set/private bytes và kết quả trước/sau;
bổ sung tác vụ bất đồng bộ, timeout, log, danh sách loại trừ ứng dụng đang dùng,
giới hạn tần suất và chế độ tự động tắt mặc định. Nếu thêm tự động, dựa trên áp lực
bộ nhớ kéo dài và cooldown thay vì chỉ nhìn phần trăm RAM.

Đánh giá bằng workload cố định: thời gian phản hồi/mở app, hard page faults,
I/O và độ ổn định sau dọn; không chỉ so ảnh Task Manager ngay khi bấm nút.
Ký số với danh tính nhà phát hành hợp lệ, ghi phiên bản/changelog và gửi đề nghị
xem lại false positive đến hãng phát hiện nếu đã xác minh sạch. Không bảo đảm 0 detection.

## Tài liệu đối chiếu

- [Microsoft: Working Set](https://learn.microsoft.com/en-us/windows/win32/memory/working-set)
- [Microsoft: Reference sets và tác động khi empty working sets](https://learn.microsoft.com/en-us/windows-hardware/test/wpt/wpa-reference-set)
- [Microsoft: EmptyWorkingSet](https://learn.microsoft.com/en-us/windows/win32/api/psapi/nf-psapi-emptyworkingset)
- [phnt: SYSTEM_MEMORY_LIST_COMMAND](https://github.com/winsiderss/systeminformer/blob/master/phnt/include/ntexapi.h)
- [VirusTotal: false positives](https://docs.virustotal.com/docs/false-positive)
- [Microsoft: .NET support policy](https://dotnet.microsoft.com/en-us/platform/support/policy/dotnet-core)
- [Microsoft: .NET Framework lifecycle](https://learn.microsoft.com/en-us/lifecycle/faq/dotnet-framework)
