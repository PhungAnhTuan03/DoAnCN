# KingJob và VNPay Sandbox

Trang giới thiệu công khai ở [kingjob-vnpay-sandbox.patbusiness.workers.dev](https://kingjob-vnpay-sandbox.patbusiness.workers.dev). Chỉ triển khai thư mục Worker. Ứng dụng ASP.NET và SQL Server chạy trên laptop.

## Luồng thử thanh toán

Giao diện thanh toán đang ẩn. Để thử lại sau này, đặt `Vnpay:ShowPaymentUi` thành `true` trong cấu hình local. IPN hoạt động độc lập với giao diện.

1. Nhà tuyển dụng tạo đơn trên [trang mua lượt](http://localhost:5155/Company/Payment/Purchase). Máy chủ ghi đơn chờ vào SQL và chuyển trình duyệt sang VNPay Sandbox.
2. IPN công khai là `https://kingjob-vnpay-sandbox.patbusiness.workers.dev/Company/Checkout/Ipn`. Sau khi cấu hình khóa mới, Worker xác minh chữ ký và mã merchant, kiểm tra định dạng đơn và giá gói, rồi lưu trạng thái vào KV trong 24 giờ. Worker không kết nối được với SQL trên laptop. KV có thể nhận thông báo trùng và không quyết định số lượt.
3. Trình duyệt trên laptop trở về `http://localhost:5155/Company/Checkout/PaymentCallbackVnpay` khi dùng profile HTTP. Trên trang kết quả chờ xác nhận, chọn **Kiểm tra giao dịch với VNPay Sandbox** để ứng dụng gọi QueryDr trực tiếp.
4. Ứng dụng kiểm tra chữ ký phản hồi, trạng thái, merchant, mã đơn, số tiền và mã giao dịch trước khi cộng lượt một lần. Kiểm tra [lịch sử nạp](http://localhost:5155/Company/Payment/ListHistoryPayment) trước khi thử mua lại.

## Cấu hình sau khi được VNPay cấp merchant

Dùng đúng thông tin Sandbox của KingJob. Từ thư mục chứa solution, chạy PowerShell bằng tài khoản Windows sở hữu dự án.

```powershell
npm ci --prefix vnpay-worker
.\tests\Set-VnPaySandbox.ps1 -IncludeWorker
```

Lệnh yêu cầu nhập mã website và khóa tại máy. Nó ghi vào .NET User Secrets và tệp dự phòng `obj/vnpay.local.json` dành cho Debug. Tham số `-IncludeWorker` lưu hai giá trị trong Cloudflare Workers Secrets của Worker này. Khởi động lại ứng dụng bằng F5. Không ghi khóa vào Git, ảnh chụp hay nhật ký.

## Kiểm thử

```powershell
node --test vnpay-worker/test/ipn.test.js
dotnet build WebTimViecThongMinh.sln --artifacts-path .\obj\paycheck
node tests/AdminPayment.mjs
node tests/AdminPayment.mjs --sandbox
```

Bộ test local dùng SQL Express và database tạm. Tùy chọn `--sandbox` gửi yêu cầu khởi tạo gói Basic đến cổng thử và kiểm tra chuyển hướng ban đầu. Chỉ khi hoàn thành thanh toán bằng thẻ thử, nhận được xác nhận có chữ ký và kiểm tra số lượt trong SQL mới có thể kết luận giao dịch xuyên suốt thành công.
