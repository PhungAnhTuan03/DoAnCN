-- Tài khoản demo mới chưa có mật khẩu. Chạy lại giữ nguyên mật khẩu đã cấp cho các công ty mẫu.
SET QUOTED_IDENTIFIER ON;
SET XACT_ABORT ON;
SET NOCOUNT ON;
IF ISNULL(CONVERT(nvarchar(128), SERVERPROPERTY('InstanceName')), '') <> 'SQLEXPRESS'
    OR (DB_NAME() <> 'TIMVIECTHONGMINH' AND DB_NAME() NOT LIKE 'TimViec[_]Test[_]%')
    THROW 50001, 'Local demo database only', 1;
BEGIN TRANSACTION;
DECLARE @now datetime2 = SYSDATETIME();
DECLARE @users TABLE (code varchar(20), contact nvarchar(60), company nvarchar(80), city nvarchar(40), specialty nvarchar(100), intro nvarchar(500));
INSERT INTO @users VALUES
('songlam',N'Hoàng Thu Hà',N'Sông Lam Digital',N'Hà Nội',N'Phần mềm doanh nghiệp',N'Phát triển nền tảng quản lý kho và bán hàng đa kênh cho các doanh nghiệp vừa và nhỏ.'),
('mayviet',N'Nguyễn Thanh Sơn',N'Mây Việt Cloud',N'Hồ Chí Minh',N'Điện toán đám mây',N'Xây dựng dịch vụ hạ tầng, giám sát và tự động hóa triển khai ứng dụng.'),
('bienxanh',N'Lê Hải Yến',N'Biển Xanh Studio',N'Đà Nẵng',N'Ứng dụng di động',N'Thiết kế sản phẩm du lịch và đặt dịch vụ trực tuyến trên thiết bị di động.'),
('cangso',N'Vũ Minh Đức',N'Cảng Số Logistics',N'Hải Phòng',N'Vận tải và logistics',N'Kết nối kho hàng, đội xe và khách hàng trên một hệ thống điều phối vận tải.'),
('mehong',N'Trần Mỹ An',N'Mê Hồng Analytics',N'Cần Thơ',N'Dữ liệu và AI',N'Phân tích dữ liệu vùng trồng và dự báo nhu cầu nông sản theo mùa.'),
('machviet',N'Phạm Quốc Huy',N'Mạch Việt Automation',N'Bắc Ninh',N'Tự động hóa',N'Tích hợp cảm biến và phần mềm theo dõi chất lượng tại nhà máy.'),
('company',N'Đội tuyển dụng Sao Mai',N'Công ty Công nghệ Sao Mai',N'Hồ Chí Minh',N'Phát triển phần mềm',N'Phát triển ứng dụng web và phần mềm quản lý cho doanh nghiệp.'),
('linh',N'Ngô Khánh Linh',NULL,N'Hà Nội',N'Lập trình viên Frontend',N'Tôi xây dựng giao diện web với React và TypeScript.'),
('tuan',N'Lý Anh Tuấn',NULL,N'Hồ Chí Minh',N'Lập trình viên Backend',N'Tôi phát triển API bằng C# và tối ưu truy vấn SQL Server.'),
('mai',N'Tạ Ngọc Mai',NULL,N'Đà Nẵng',N'Chuyên viên phân tích dữ liệu',N'Tôi dùng SQL, Python và Power BI để phân tích hiệu quả bán hàng.');

INSERT AspNetUsers (Id, UserName,NormalizedUserName,Email,NormalizedEmail,SecurityStamp,ConcurrencyStamp,
    EmailConfirmed,PhoneNumberConfirmed,TwoFactorEnabled,LockoutEnabled,AccessFailedCount,is_active,create_at,
    fullname,company_name,city,address,location_id,category,introduce_company,poisition_user,introduce_yourself,PostCount)
SELECT NEWID(), a.email, UPPER(a.email),a.email,UPPER(a.email),NEWID(),NEWID(),0,0,0,1,0,1,DATEADD(day,-40,@now),
    u.contact,u.company,u.city,u.city,l.Id,
    IIF(u.company IS NOT NULL,u.specialty,NULL),IIF(u.company IS NOT NULL,u.intro,NULL),
    IIF(u.company IS NULL,u.specialty,NULL),IIF(u.company IS NULL,u.intro,NULL),0
FROM @users u JOIN job_location l ON l.province_name=u.city
CROSS APPLY (SELECT IIF(u.code='company','company@timviec.test','demo.'+u.code+'@example.invalid') email) a
WHERE NOT EXISTS (SELECT 1 FROM AspNetUsers WHERE NormalizedUserName=UPPER(a.email));

DECLARE @ids TABLE (code varchar(20) PRIMARY KEY, id nvarchar(450), roleName varchar(10));
INSERT @ids SELECT u.code,a.Id,IIF(u.company IS NULL,'User','Company') FROM @users u
JOIN AspNetUsers a ON a.Email=IIF(u.code='company','company@timviec.test','demo.'+u.code+'@example.invalid')
    AND (a.fullname=u.contact OR (u.code='company' AND a.company_name=u.company))
WHERE a.PasswordHash IS NULL OR (u.company IS NOT NULL AND a.company_name=u.company AND EXISTS (
    SELECT 1 FROM AspNetUserRoles ur JOIN AspNetRoles r ON ur.RoleId=r.Id
    WHERE ur.UserId=a.Id AND r.Name='Company'
));
IF (SELECT COUNT(*) FROM @ids)<>10 THROW 50002,'Demo data conflict',1;
INSERT AspNetUserRoles (UserId,RoleId)
SELECT u.id,r.Id FROM @ids u JOIN AspNetRoles r ON r.Name=u.roleName
WHERE NOT EXISTS (SELECT 1 FROM AspNetUserRoles ur WHERE ur.UserId=u.id);

DECLARE @jobs TABLE (n int, code varchar(20), title nvarchar(120), city nvarchar(40), exp nvarchar(50), major nvarchar(60), lo int, hi int, skills nvarchar(150), task nvarchar(300));
INSERT @jobs VALUES
(1,'songlam',N'Lập trình viên .NET Core',N'Hà Nội',N'2 năm',N'Công nghệ phần mềm',20,30,N'C#, ASP.NET Core, SQL Server, Entity Framework',N'Phát triển API quản lý đơn hàng và tối ưu truy vấn tồn kho.'),
(2,'mayviet',N'Kỹ sư DevOps',N'Hồ Chí Minh',N'3 năm',N'Công nghệ thông tin',30,45,N'Linux, Docker, Kubernetes, CI/CD',N'Vận hành cụm dịch vụ và thiết lập cảnh báo cho hệ thống sản xuất.'),
(3,'bienxanh',N'Thực tập sinh Frontend React',N'Đà Nẵng',N'Không yêu cầu kinh nghiệm',N'Công nghệ phần mềm',4,7,N'HTML, CSS, JavaScript và Git cơ bản',N'Phát triển giao diện đặt phòng theo thiết kế Figma dưới sự hướng dẫn của nhóm.'),
(4,'cangso',N'Chuyên viên phân tích nghiệp vụ (BA)',N'Hải Phòng',N'1 năm',N'Hệ thống thông tin',14,21,N'BPMN, SQL, viết tài liệu yêu cầu',N'Khảo sát quy trình giao nhận hàng và viết tiêu chí nghiệm thu.'),
(5,'mehong',N'Data Analyst',N'Cần Thơ',N'Dưới 1 năm',N'Hệ thống thông tin',10,15,N'Excel, Power BI, SQL',N'Chuẩn hóa dữ liệu từ các điểm thu mua và lập báo cáo theo tuần.'),
(6,'machviet',N'Kỹ sư phần mềm nhúng',N'Bắc Ninh',N'2 năm',N'Công nghệ thông tin',23,32,N'C/C++, STM32, UART, I2C',N'Lập trình vi điều khiển và kiểm tra độ ổn định của bộ thu thập dữ liệu.'),
(7,'songlam',N'Nhân viên kiểm thử phần mềm QA',N'Hà Nội',N'Dưới 1 năm',N'Công nghệ phần mềm',9,14,N'Postman, SQL, viết test case',N'Kiểm thử quy trình bán hàng, ghi nhận và xác minh lỗi sau khi sửa.'),
(8,'mayviet',N'Kiến trúc sư giải pháp Cloud',N'Hồ Chí Minh',N'Trên 5 năm',N'Hệ thống thông tin',48,65,N'AWS hoặc Azure, Terraform, thiết kế hệ thống',N'Thiết kế kiến trúc triển khai đa vùng và lập phương án dự phòng.'),
(9,'bienxanh',N'Lập trình viên Flutter',N'Đà Nẵng',N'1 năm',N'Công nghệ phần mềm',15,23,N'Dart, Flutter, REST API',N'Tích hợp bản đồ và lịch trình trên ứng dụng du lịch iOS và Android.'),
(10,'cangso',N'Chuyên viên hỗ trợ IT',N'Đồng Nai',N'Không yêu cầu kinh nghiệm',N'Công nghệ thông tin',8,12,N'Windows, mạng LAN, hỗ trợ người dùng',N'Hỗ trợ máy trạm và thiết bị quét mã tại trung tâm phân phối.'),
(11,'mehong',N'Machine Learning Engineer',N'Cần Thơ',N'3 năm',N'Trí tuệ nhân tạo',28,40,N'Python, PyTorch, xử lý chuỗi thời gian',N'Huấn luyện và đánh giá mô hình dự báo nhu cầu nông sản.'),
(12,'machviet',N'Kỹ sư thị giác máy tính',N'Bắc Ninh',N'4 năm',N'Trí tuệ nhân tạo',35,50,N'OpenCV, Python, ONNX',N'Triển khai mô hình nhận dạng lỗi linh kiện trên dây chuyền sản xuất.'),
(13,'songlam',N'Java Backend Developer',N'Hà Nội',N'1 năm',N'Công nghệ phần mềm',13,19,N'Java, Spring Boot, PostgreSQL',N'Xây dựng API tra cứu đơn hàng, tối ưu truy vấn khi có nhiều khách truy cập.'),
(14,'songlam',N'Frontend Vue.js',N'Hà Nội',N'1 năm',N'Công nghệ phần mềm',20,27,N'Vue 3, TypeScript, CSS',N'Thiết kế giao diện quản lý chiến dịch và biểu đồ tương tác cho khách hàng.'),
(15,'songlam',N'Kỹ sư kiểm thử tự động',N'Hà Nội',N'2 năm',N'Công nghệ phần mềm',27,35,N'Playwright, JavaScript, Git',N'Tự động hóa kiểm thử đăng nhập và báo cáo lỗi trên nhiều trình duyệt.'),
(16,'songlam',N'Chuyên viên phân tích nghiệp vụ CRM',N'Hà Nội',N'1 năm',N'Hệ thống thông tin',18,27,N'BPMN, SQL, Figma',N'Phỏng vấn người dùng và đặc tả quy trình chăm sóc khách hàng.'),
(17,'songlam',N'UI Designer',N'Hà Nội',N'2 năm',N'Công nghệ phần mềm',25,35,N'Figma, Auto Layout, WCAG',N'Chuẩn hóa bộ thành phần giao diện cho các cổng thông tin.'),
(18,'songlam',N'Lập trình viên Node.js',N'Hà Nội',N'1 năm',N'Công nghệ phần mềm',16,27,N'Node.js, Redis, REST',N'Phát triển dịch vụ thông báo và xử lý hàng đợi tác vụ.'),
(19,'songlam',N'Intern Web MVC (Thực tập sinh)',N'Hà Nội',N'Không yêu cầu kinh nghiệm',N'Công nghệ phần mềm',3,5,N'C#, HTML, Git',N'Cùng mentor viết trang quản lý khách hàng và kiểm tra biểu mẫu nhập liệu.'),
(20,'songlam',N'Intern QA Manual (Thực tập sinh)',N'Hà Nội',N'Không yêu cầu kinh nghiệm',N'Công nghệ phần mềm',4,6,N'Test case, Excel, Postman',N'Lập bộ tình huống kiểm thử tìm kiếm sản phẩm và ghi nhận lỗi.'),
(21,'bienxanh',N'Lập trình viên iOS',N'Đà Nẵng',N'1 năm',N'Công nghệ phần mềm',15,21,N'Swift, SwiftUI, Git',N'Phát triển màn hình đặt phòng và lịch trình du lịch trên iPhone.'),
(22,'bienxanh',N'Android Developer',N'Đà Nẵng',N'2 năm',N'Công nghệ phần mềm',22,29,N'Kotlin, Jetpack Compose, REST',N'Tích hợp bản đồ và lưu điểm đến ngoại tuyến cho ứng dụng di động.'),
(23,'bienxanh',N'UX Researcher',N'Đà Nẵng',N'1 năm',N'Công nghệ phần mềm',13,21,N'Figma, User interview, Prototype',N'Tổ chức thử nghiệm thao tác đặt tour và tổng hợp kết quả.'),
(24,'bienxanh',N'Unity Developer',N'Đà Nẵng',N'1 năm',N'Công nghệ phần mềm',20,29,N'Unity, C#, Blender',N'Dựng trải nghiệm tham quan bảo tàng tương tác trên điện thoại.'),
(25,'bienxanh',N'Backend Python',N'Đà Nẵng',N'2 năm',N'Công nghệ phần mềm',27,37,N'Django, Python, PostgreSQL',N'Xây dựng dịch vụ quản lý lịch đặt chỗ và xử lý yêu cầu trùng giờ.'),
(26,'bienxanh',N'Mobile Tester',N'Đà Nẵng',N'1 năm',N'Hệ thống thông tin',18,29,N'Appium, Android, iOS',N'Kiểm tra luồng đồng bộ dữ liệu khi mất kết nối mạng.'),
(27,'bienxanh',N'Thiết kế đồ họa số',N'Đà Nẵng',N'2 năm',N'Công nghệ phần mềm',25,31,N'Illustrator, Photoshop, Figma',N'Thiết kế bộ biểu tượng, hình minh họa và banner cho ứng dụng.'),
(28,'bienxanh',N'Intern UI UX (Thực tập sinh)',N'Đà Nẵng',N'Không yêu cầu kinh nghiệm',N'Công nghệ phần mềm',4,6,N'Figma, Wireframe, Typography',N'Thiết kế bản mẫu trang chọn điểm đến và cải thiện theo phản hồi người dùng.'),
(29,'cangso',N'Kỹ sư tích hợp ERP',N'Hải Phòng',N'1 năm',N'Hệ thống thông tin',16,22,N'SQL Server, REST, C#',N'Đồng bộ đơn hàng giữa phần mềm kho và hệ thống điều phối xe.'),
(30,'cangso',N'Lập trình viên hệ thống kho',N'Hải Phòng',N'2 năm',N'Công nghệ phần mềm',23,30,N'ASP.NET Core, EF Core, SQL',N'Phát triển tính năng kiểm kê theo mã vạch và quản lý vị trí hàng.'),
(31,'cangso',N'Quản trị mạng',N'Hải Phòng',N'1 năm',N'Công nghệ thông tin',14,22,N'TCP/IP, VLAN, Linux',N'Theo dõi độ ổn định của kết nối giữa kho hàng và văn phòng.'),
(32,'cangso',N'Data Engineer Logistics',N'Hải Phòng',N'1 năm',N'Hệ thống thông tin',21,30,N'Python, SQL, Airflow',N'Tổng hợp thời gian giao nhận từ các nguồn dữ liệu vận tải.'),
(33,'cangso',N'Chuyên viên triển khai phần mềm',N'Hải Phòng',N'1 năm',N'Trí tuệ nhân tạo',12,22,N'SQL, Excel, UAT',N'Hướng dẫn đội điều phối sử dụng phần mềm theo dõi container.'),
(34,'cangso',N'Kỹ sư IoT',N'Hải Phòng',N'1 năm',N'Công nghệ thông tin',19,30,N'MQTT, Python, GPS',N'Thu thập vị trí xe và hiển thị cảnh báo giao nhận chậm.'),
(35,'cangso',N'Intern Phân tích vận tải (Thực tập sinh)',N'Hải Phòng',N'Không yêu cầu kinh nghiệm',N'Hệ thống thông tin',3,5,N'Excel, Power BI, SQL',N'Lập báo cáo so sánh thời gian vận chuyển giữa các tuyến.'),
(36,'cangso',N'Intern IT Helpdesk (Thực tập sinh)',N'Hải Phòng',N'Không yêu cầu kinh nghiệm',N'Công nghệ thông tin',4,6,N'Windows, LAN, Office',N'Hỗ trợ cài đặt máy trạm và lập sổ theo dõi thiết bị kho.'),
(37,'machviet',N'Kỹ sư PLC',N'Bắc Ninh',N'1 năm',N'Công nghệ phần mềm',18,24,N'Siemens, TIA Portal, HMI',N'Lập trình và mô phỏng quy trình phân loại sản phẩm theo kích thước.'),
(38,'machviet',N'Kỹ sư phần mềm MES',N'Bắc Ninh',N'2 năm',N'Công nghệ phần mềm',25,32,N'C#, WPF, SQL Server',N'Xây dựng màn hình theo dõi sản lượng theo từng ca làm việc.'),
(39,'machviet',N'Kỹ sư kiểm thử firmware',N'Bắc Ninh',N'1 năm',N'Công nghệ phần mềm',16,24,N'C, Python, UART',N'Viết kịch bản kiểm thử tự động cho bo mạch cảm biến.'),
(40,'machviet',N'Kỹ sư thiết kế PCB',N'Bắc Ninh',N'2 năm',N'Công nghệ phần mềm',23,32,N'Altium, KiCad, SPI',N'Thiết kế mạch thu thập tín hiệu và kiểm tra mẫu thử.'),
(41,'machviet',N'Kỹ sư dữ liệu cảm biến',N'Bắc Ninh',N'1 năm',N'Hệ thống thông tin',14,24,N'Python, InfluxDB, Grafana',N'Thiết kế bảng theo dõi nhiệt độ và độ rung theo thời gian.'),
(42,'machviet',N'Lập trình viên C++ Linux',N'Bắc Ninh',N'1 năm',N'Công nghệ thông tin',21,32,N'C++, Linux, Qt',N'Xây dựng giao diện điều khiển thiết bị và ghi nhật ký vận hành.'),
(43,'machviet',N'Intern Embedded (Thực tập sinh)',N'Bắc Ninh',N'Không yêu cầu kinh nghiệm',N'Công nghệ phần mềm',3,5,N'C, STM32, Git',N'Đọc tín hiệu cảm biến trên bộ thực hành và hiển thị dữ liệu qua UART.'),
(44,'machviet',N'Intern Thị giác máy tính (Thực tập sinh)',N'Bắc Ninh',N'Không yêu cầu kinh nghiệm',N'Trí tuệ nhân tạo',4,6,N'Python, OpenCV, NumPy',N'Gắn nhãn ảnh mẫu và đo độ chính xác nhận dạng linh kiện.'),
(45,'mayviet',N'Site Reliability Engineer',N'Hồ Chí Minh',N'1 năm',N'Hệ thống thông tin',14,20,N'Kubernetes, Prometheus, Go',N'Theo dõi độ trễ dịch vụ và cải tiến quy trình xử lý sự cố.'),
(46,'mayviet',N'Kỹ sư nền tảng',N'Hồ Chí Minh',N'1 năm',N'Công nghệ phần mềm',21,28,N'Terraform, Linux, Docker',N'Chuẩn hóa môi trường thử nghiệm và triển khai tự động cho nhóm phát triển.'),
(47,'mayviet',N'Quản trị cơ sở dữ liệu',N'Hồ Chí Minh',N'1 năm',N'Công nghệ phần mềm',12,20,N'PostgreSQL, SQL, Linux',N'Tối ưu truy vấn và diễn tập khôi phục dữ liệu định kỳ.'),
(48,'mayviet',N'Backend Golang',N'Hồ Chí Minh',N'1 năm',N'Công nghệ phần mềm',19,28,N'Go, gRPC, Redis',N'Xây dựng dịch vụ đo mức sử dụng tài nguyên đám mây.'),
(49,'mayviet',N'Cloud Support Engineer',N'Hồ Chí Minh',N'2 năm',N'Công nghệ thông tin',26,36,N'Linux, DNS, Docker',N'Phân tích nhật ký dịch vụ và hướng dẫn khách hàng xử lý sự cố.'),
(50,'mayviet',N'Kỹ sư tự động hóa CI/CD',N'Hồ Chí Minh',N'1 năm',N'Công nghệ phần mềm',17,28,N'GitHub Actions, Bash, Docker',N'Tối ưu thời gian build và kiểm thử trước mỗi đợt phát hành.'),
(51,'mayviet',N'Intern DevOps (Thực tập sinh)',N'Hồ Chí Minh',N'Không yêu cầu kinh nghiệm',N'Công nghệ thông tin',3,5,N'Git, Linux, Docker',N'Đóng gói ứng dụng mẫu và cấu hình chạy kiểm thử tự động.'),
(52,'mayviet',N'Intern Cloud Support (Thực tập sinh)',N'Hồ Chí Minh',N'Không yêu cầu kinh nghiệm',N'Công nghệ thông tin',4,6,N'Linux, TCP/IP, Bash',N'Theo dõi trạng thái máy chủ thử nghiệm và viết hướng dẫn vận hành.'),
(53,'mehong',N'Chuyên viên BI',N'Cần Thơ',N'1 năm',N'Hệ thống thông tin',17,23,N'Power BI, DAX, SQL',N'Thiết kế báo cáo doanh số và theo dõi mức tồn kho theo chi nhánh.'),
(54,'mehong',N'Analytics Engineer',N'Cần Thơ',N'2 năm',N'Công nghệ phần mềm',24,31,N'dbt, SQL, Git',N'Chuẩn hóa bảng dữ liệu và xây dựng bộ chỉ số kinh doanh dùng chung.'),
(55,'mehong',N'Data Scientist',N'Cần Thơ',N'1 năm',N'Trí tuệ nhân tạo',15,23,N'Python, Pandas, Statistics',N'Dự báo nhu cầu tiêu thụ theo mùa và đánh giá sai số mô hình.'),
(56,'mehong',N'Kỹ sư xử lý ngôn ngữ',N'Cần Thơ',N'2 năm',N'Trí tuệ nhân tạo',22,31,N'Python, PyTorch, NLP',N'Phân loại phản hồi khách hàng bằng tiếng Việt và đánh giá kết quả.'),
(57,'mehong',N'Kỹ sư chất lượng dữ liệu',N'Cần Thơ',N'1 năm',N'Công nghệ phần mềm',13,23,N'SQL, Python, ETL',N'Tìm bản ghi trùng và xây dựng quy tắc kiểm tra dữ liệu đầu vào.'),
(58,'mehong',N'Kỹ sư MLOps',N'Cần Thơ',N'1 năm',N'Công nghệ phần mềm',20,31,N'Docker, MLflow, Python',N'Theo dõi phiên bản mô hình và độ chính xác theo từng lần triển khai.'),
(59,'mehong',N'Intern Data Analyst (Thực tập sinh)',N'Cần Thơ',N'Không yêu cầu kinh nghiệm',N'Hệ thống thông tin',3,5,N'Excel, SQL, Power BI',N'Làm sạch dữ liệu bán hàng và trực quan hóa doanh thu theo tuần.'),
(60,'mehong',N'Intern AI (Thực tập sinh)',N'Cần Thơ',N'Không yêu cầu kinh nghiệm',N'Trí tuệ nhân tạo',4,6,N'Python, NumPy, Pandas',N'Chuẩn bị tập dữ liệu và so sánh các mô hình phân loại cơ bản.'),
(61,'company',N'Backend ASP.NET Core',N'Hồ Chí Minh',N'1 năm',N'Công nghệ phần mềm',14,20,N'C#, ASP.NET Core, EF Core',N'Phát triển API quản lý hồ sơ và phân quyền theo vai trò.'),
(62,'company',N'Frontend React Developer',N'Hồ Chí Minh',N'1 năm',N'Công nghệ phần mềm',21,28,N'React, TypeScript, CSS',N'Phát triển giao diện tìm kiếm có bộ lọc và phân trang.'),
(63,'company',N'Kỹ sư kiểm thử API',N'Hồ Chí Minh',N'1 năm',N'Công nghệ phần mềm',12,20,N'Postman, SQL, REST',N'Xây dựng bộ kiểm thử API quản lý tài khoản và hồ sơ.'),
(64,'company',N'Full Stack Developer',N'Hồ Chí Minh',N'1 năm',N'Công nghệ phần mềm',19,28,N'Vue, C#, SQL Server',N'Hoàn thiện trang quản trị nhân sự và chức năng xuất báo cáo.'),
(65,'company',N'Chuyên viên phân tích hệ thống',N'Hồ Chí Minh',N'2 năm',N'Hệ thống thông tin',26,36,N'UML, SQL, BPMN',N'Đặc tả quy trình tuyển dụng và thiết kế sơ đồ dữ liệu.'),
(66,'company',N'Lập trình viên ứng dụng desktop',N'Hồ Chí Minh',N'1 năm',N'Công nghệ phần mềm',17,28,N'C#, WPF, SQLite',N'Phát triển phần mềm chấm công nội bộ có khả năng làm việc ngoại tuyến.'),
(67,'company',N'Kỹ sư tìm kiếm',N'Hồ Chí Minh',N'2 năm',N'Công nghệ phần mềm',24,30,N'Elasticsearch, Python, SQL',N'Xây dựng bộ lọc từ khóa và cải thiện chất lượng xếp hạng kết quả.'),
(68,'company',N'Chuyên viên hỗ trợ ứng dụng',N'Hồ Chí Minh',N'1 năm',N'Công nghệ phần mềm',15,22,N'SQL Server, Windows, Excel',N'Tiếp nhận sự cố và kiểm tra dữ liệu cho khách hàng doanh nghiệp.'),
(69,'company',N'Intern Frontend (Thực tập sinh)',N'Hồ Chí Minh',N'Không yêu cầu kinh nghiệm',N'Công nghệ phần mềm',5,7,N'HTML, CSS, JavaScript',N'Xây dựng giao diện hồ sơ thích ứng với điện thoại và máy tính.'),
(70,'company',N'Intern .NET Backend (Thực tập sinh)',N'Hồ Chí Minh',N'Không yêu cầu kinh nghiệm',N'Công nghệ phần mềm',3,5,N'C#, SQL, Git, Docker',N'Viết chức năng tìm kiếm, phân trang và kiểm thử API cùng nhóm ASP.NET Core.');

INSERT post_Jobs (job_name,job_description,required_skill,benefit,employmentType,salary_min,salary_max,detail_location,
    create_at,update_at,apply_date,is_active,job_LocationId,experienceId,applicationUserId,majorId)
SELECT j.title,j.task,j.skills,N'Đào tạo chuyên môn, hỗ trợ ăn trưa và đánh giá năng lực định kỳ.',
    IIF(j.n=3 OR j.title LIKE N'Intern %','Intern','Full-Time'),j.lo,j.hi,j.city,DATEADD(hour,(j.n-70)*3,@now),@now,DATEADD(day,30+j.n%30,@now),1,l.Id,e.Id,u.id,m.Id
FROM @jobs j JOIN @ids u ON j.code=u.code JOIN job_location l ON l.province_name=j.city
JOIN experience e ON e.experience_name=j.exp JOIN majors m ON m.major_name=j.major
WHERE NOT EXISTS (SELECT 1 FROM post_Jobs p WHERE p.applicationUserId=u.id AND p.job_name=j.title);
IF (SELECT COUNT(*) FROM post_Jobs p JOIN @ids u ON u.id=p.applicationUserId JOIN @jobs j ON j.code=u.code AND p.job_name=j.title)<>70
    THROW 50003,'Unexpected job count',1;
INSERT saved_Jobs(ApplicationUserId,PostJobId,CreatedAt)
SELECT c.id,p.Id,@now FROM @ids c JOIN @jobs j ON j.n=CASE c.code WHEN 'linh' THEN 3 WHEN 'mai' THEN 5 WHEN 'tuan' THEN 1 END
JOIN @ids u ON u.code=j.code JOIN post_Jobs p ON p.applicationUserId=u.id AND p.job_name=j.title
WHERE NOT EXISTS (SELECT 1 FROM saved_Jobs s WHERE s.ApplicationUserId=c.id AND s.PostJobId=p.Id);
COMMIT;
