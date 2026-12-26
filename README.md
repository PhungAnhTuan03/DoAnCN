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

## CV, trạng thái ứng tuyển và thông báo

Khi chạy bản mới lần đầu, KingJob áp dụng bản cập nhật SQL `HiringWorkflow`. Hai cột mới theo dõi trạng thái và giờ phỏng vấn. Bảng `HiringNotices` lưu thông báo và lịch sử các bước. Đơn cũ giữ nguyên phản hồi và bắt đầu ở “Đã nộp” vì chưa có lịch sử chuyển trạng thái.

1. Đăng nhập ứng viên, chọn một tin còn hạn, chọn **Ứng tuyển**, chọn PDF và bấm **Chấm thử CV**. Điểm chỉ hiện cho ứng viên. Chấm thử không ghi hồ sơ vào SQL hay thư mục CV. Bấm **Ứng tuyển ngay** để gửi đơn.
2. Trong phiên đăng nhập riêng của công ty, mở **Quản lý CV**. Lần đầu mở PDF của hồ sơ mới sẽ đánh dấu “Đã xem CV”. Chọn **Sàng lọc**, sau đó **Phỏng vấn** kèm thời gian theo giờ Việt Nam, cuối cùng **Trúng tuyển** hoặc **Từ chối**. Có thể từ chối sớm. Kết quả cuối không thể đổi lại qua giao diện. Gửi địa điểm hoặc đường dẫn phỏng vấn ở phần phản hồi.
3. Mở chuông để xem 30 thông báo mới nhất. SignalR báo cho từng tài khoản khi có thay đổi. Nội dung tải từ hộp thư riêng sau khi đăng nhập. Khi mở lại trang, thông báo vẫn có trong SQL. Xóa tin kèm hồ sơ cũng xóa các thông báo liên quan.

### Cách đối chiếu kỹ năng

Nhà tuyển dụng nên nhập từng cụm kỹ năng cách nhau bằng dấu phẩy, dấu chấm phẩy hoặc xuống dòng. Hệ thống xét tối đa 60 cụm, đọc tối đa 10 trang đầu của PDF có văn bản và lấy tối đa 500 tin đang tuyển để tính tần suất. CV dạng ảnh cần được chuyển thành văn bản trước.

Với N tin và df là số tin có kỹ năng đó, trọng số IDF bằng `1 + ln((N + 1) / (df + 1))`. Tần suất từ trong mỗi văn bản được tính theo có hoặc không. Trên tập kỹ năng của tin, điểm cosine bằng `100 × sqrt(tổng trọng số bình phương đã khớp / tổng trọng số bình phương)`, làm tròn đến số nguyên. Điểm phản ánh từ khóa, không đánh giá trình độ hoặc dự đoán quyết định tuyển dụng.

## SEO

- Khi chạy Development trên localhost, kiểm tra `/robots.txt`, `/sitemap.xml` và dữ liệu JSON-LD trên trang chủ và trang chi tiết tin đủ thông tin. Các tin đóng hoặc hết hạn bị loại khỏi sitemap và không xuất JobPosting.
- Khi có tên miền thật, đặt biến môi trường `Seo__BaseUrl` thành URL HTTPS gốc của trang. Nếu thiếu địa chỉ chuẩn, bản Production sẽ tắt lập chỉ mục.
- Chỉ bật `Seo__PublishJobPosting=true` khi đã thay dữ liệu mẫu bằng tin tuyển dụng có thật, đang mở và đầy đủ nội dung. Xác minh tên miền với Google Search Console trước khi gửi sitemap. Kiểm tra theo [hướng dẫn của Google về tin tuyển dụng](https://developers.google.com/search/docs/appearance/structured-data/job-posting).

## Kiểm thử

Dùng Node.js 24, Chrome, sqlcmd và SQL Express local. Các bài test sau tạo database tạm riêng và tự dọn khi kết thúc. Không có giao dịch thật.

```powershell
dotnet build WebTimViecThongMinh.sln --artifacts-path .\obj\paycheck -warnaserror -p:NuGetAudit=true
npm install --prefix obj/browsercheck --no-save playwright-core
node tests/AdminPayment.mjs --free-posting --seed-check
node tests/AdminPayment.mjs --free-posting
node tests/AdminPayment.mjs --free-posting --browser
```

Chạy lần lượt vì các bài kiểm thử dùng chung cổng 5167. Khi chạy với `--free-posting`, các cảnh báo và lỗi từ máy chủ sẽ làm bài kiểm thử thất bại.

- `--seed-check` chạy dữ liệu mẫu hai lần và kiểm tra đủ 70 tin, gồm 14 tin thực tập.
- `--free-posting` kiểm tra đăng nhập, đăng xuất, phân quyền, khóa và mở tài khoản, hồ sơ, học vấn, lưu tin, đăng và sửa tin, thống kê, nộp CV đồng thời và phản hồi.
- `--browser` mở Chrome để kiểm tra biểu đồ quản trị, menu và bảng trên điện thoại, quy trình ứng tuyển, tin hết hạn, tìm kiếm và so sánh tin. Ảnh chụp nằm trong `obj/browsercheck/shots` khi chạy thành công.
