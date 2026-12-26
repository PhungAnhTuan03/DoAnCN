# KingJob

Ứng dụng tuyển dụng dùng ASP.NET Core MVC, Identity, Entity Framework Core và SQL Server Express. Nhà tuyển dụng đăng tin miễn phí khi `Vnpay:ShowPaymentUi` là `false` (mặc định). Các trang mua lượt tạm dừng. Không cần khóa VNPay để chạy luồng tuyển dụng.

## Chạy trên Windows

Cần .NET SDK hỗ trợ .NET 8, SQL Server Express và tài khoản Windows có quyền tạo hoặc cập nhật database phát triển. Mở `WebTimViecThongMinh.sln` hoặc chạy từ thư mục gốc. Cấu hình mặc định trỏ đến `MSI\SQLEXPRESS`. Với instance SQLEXPRESS trên máy khác, đặt biến môi trường cho từng phiên PowerShell.

```powershell
$env:ConnectionStrings__DefaultConnection='Server=.\SQLEXPRESS;Database=TIMVIECTHONGMINH;Integrated Security=True;Encrypt=False;'
dotnet run --project WebTimViecThongMinh --launch-profile http
```

Mở [KingJob trên localhost](http://localhost:5155). Ứng dụng chạy migration và khởi tạo vai trò, danh mục khi khởi động. Nếu database cũ có nhiều đơn của cùng ứng viên cho một tin, hãy sao lưu và xử lý các đơn trùng trước khi tạo chỉ mục duy nhất.

## Dữ liệu demo tùy chọn

Sau khi chạy ứng dụng lần đầu, mở PowerShell thứ hai ở thư mục gốc. Cài công cụ SQL Server `sqlcmd` nếu máy chưa có.

```powershell
sqlcmd -S '.\SQLEXPRESS' -E -I -b -d TIMVIECTHONGMINH -f 65001 -i tests/SeedLocal.sql
```

Script tạo 7 nhà tuyển dụng và 3 ứng viên mẫu trên database trống đã có schema. Mỗi công ty có 10 tin gồm 2 tin thực tập. Chạy lại không nhân đôi tin mẫu. Script không tạo mật khẩu và không ghi đè mật khẩu hiện có. Tự đăng ký một tài khoản nhà tuyển dụng và một tài khoản ứng viên để thử đăng tin, nộp PDF và gửi phản hồi ở hai phiên trình duyệt.

## Chọn việc

- Tìm theo tên hoặc kỹ năng như C#, SQL và React. Bộ lọc Intern nhận cả tin chỉ ghi “Thực tập sinh”.
- Đánh dấu 2 hoặc 3 tin để so sánh. Lựa chọn được giữ trong tab khi chuyển trang. Bảng so sánh tải lại dữ liệu công khai từ SQL theo mã tin.
- Trang chi tiết hiển thị tối đa 3 tin đang nhận hồ sơ. Ứng viên thấy lý do cho từng gợi ý. Các tin phải cùng chuyên ngành hoặc cùng cả khu vực và hình thức. Điểm xếp hạng cộng 3 cho chuyên ngành, 2 cho khu vực và 1 cho hình thức. Khi bằng điểm, tin mới hơn đứng trước.
- Hạn nộp tính đến hết ngày theo máy chủ. CV mới nằm trong `App_Data/Cv`. Chỉ chủ đơn và công ty nhận đơn đọc được qua controller. Khi sao lưu phải giữ cả dữ liệu SQL và tệp CV riêng.

## Kiểm thử

Dùng Node.js 24, Chrome, sqlcmd và SQL Express local. Các bài test sau tạo database tạm riêng và tự dọn khi kết thúc. Không có giao dịch thật.

```powershell
dotnet build WebTimViecThongMinh.sln --artifacts-path .\obj\paycheck
npm install --prefix obj/browsercheck --no-save playwright-core
node tests/AdminPayment.mjs --free-posting --seed-check
node tests/AdminPayment.mjs --free-posting
node tests/AdminPayment.mjs --free-posting --browser
```
