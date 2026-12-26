import {execFileSync} from 'node:child_process'
import {upload,sampleCv} from './RecruitmentFlow.mjs'
import {readFileSync} from 'node:fs'
import assert from 'node:assert/strict'
const file='obj/Tai-khoan-local.txt'
const sql=query=>execFileSync('sqlcmd.exe',['-E','-I','-b','-f','65001','-W','-h','-1','-S','MSI\\SQLEXPRESS','-d','TIMVIECTHONGMINH','-Q','SET NOCOUNT ON; SET XACT_ABORT ON; '+query],{encoding:'utf8',windowsHide:true}).trim()
const register='/Identity/Account/Register',login='/Identity/Account/Login'
const base='http://localhost:5155'
function client(){
  const cookies=new Map()
  return async (path,body)=>{
    const r=await fetch(base+path,{redirect:'manual',method:body?'POST':'GET',headers:{cookie:[...cookies.values()].join('; ')},body:body instanceof FormData?body:body?new URLSearchParams(body):undefined,signal:AbortSignal.timeout(15000)})
    for(const s of r.headers.getSetCookie())cookies.set(s.split('=')[0],s.split(';')[0])
    const bytes=Buffer.from(await r.arrayBuffer()),html=bytes.toString()
    return {bytes,status:r.status,location:r.headers.get('location'),html,token:html.match(/name="__RequestVerificationToken"[^>]*value="([^"]+)"/)?.[1]}
  }
}
const listings=`songlam|1|Cầu Giấy, Hà Nội
Java Backend Developer|Java, Spring Boot, PostgreSQL|Xây dựng API tra cứu đơn hàng, tối ưu truy vấn khi có nhiều khách truy cập.
Frontend Vue.js|Vue 3, TypeScript, CSS|Thiết kế giao diện quản lý chiến dịch và biểu đồ tương tác cho khách hàng.
Kỹ sư kiểm thử tự động|Playwright, JavaScript, Git|Tự động hóa kiểm thử đăng nhập và báo cáo lỗi trên nhiều trình duyệt.
Chuyên viên phân tích nghiệp vụ CRM|BPMN, SQL, Figma|Phỏng vấn người dùng và đặc tả quy trình chăm sóc khách hàng.
UI Designer|Figma, Auto Layout, WCAG|Chuẩn hóa bộ thành phần giao diện cho các cổng thông tin.
Lập trình viên Node.js|Node.js, Redis, REST|Phát triển dịch vụ thông báo và xử lý hàng đợi tác vụ.
Intern Web MVC|C#, HTML, Git|Cùng mentor viết trang quản lý khách hàng và kiểm tra biểu mẫu nhập liệu.
Intern QA Manual|Test case, Excel, Postman|Lập bộ tình huống kiểm thử tìm kiếm sản phẩm và ghi nhận lỗi.
bienxanh|3|Hải Châu, Đà Nẵng
Lập trình viên iOS|Swift, SwiftUI, Git|Phát triển màn hình đặt phòng và lịch trình du lịch trên iPhone.
Android Developer|Kotlin, Jetpack Compose, REST|Tích hợp bản đồ và lưu điểm đến ngoại tuyến cho ứng dụng di động.
UX Researcher|Figma, User interview, Prototype|Tổ chức thử nghiệm thao tác đặt tour và tổng hợp kết quả.
Unity Developer|Unity, C#, Blender|Dựng trải nghiệm tham quan bảo tàng tương tác trên điện thoại.
Backend Python|Django, Python, PostgreSQL|Xây dựng dịch vụ quản lý lịch đặt chỗ và xử lý yêu cầu trùng giờ.
Mobile Tester|Appium, Android, iOS|Kiểm tra luồng đồng bộ dữ liệu khi mất kết nối mạng.
Thiết kế đồ họa số|Illustrator, Photoshop, Figma|Thiết kế bộ biểu tượng, hình minh họa và banner cho ứng dụng.
Intern UI UX|Figma, Wireframe, Typography|Thiết kế bản mẫu trang chọn điểm đến và cải thiện theo phản hồi người dùng.
cangso|4|Ngô Quyền, Hải Phòng
Kỹ sư tích hợp ERP|SQL Server, REST, C#|Đồng bộ đơn hàng giữa phần mềm kho và hệ thống điều phối xe.
Lập trình viên hệ thống kho|ASP.NET Core, EF Core, SQL|Phát triển tính năng kiểm kê theo mã vạch và quản lý vị trí hàng.
Quản trị mạng|TCP/IP, VLAN, Linux|Theo dõi độ ổn định của kết nối giữa kho hàng và văn phòng.
Data Engineer Logistics|Python, SQL, Airflow|Tổng hợp thời gian giao nhận từ các nguồn dữ liệu vận tải.
Chuyên viên triển khai phần mềm|SQL, Excel, UAT|Hướng dẫn đội điều phối sử dụng phần mềm theo dõi container.
Kỹ sư IoT|MQTT, Python, GPS|Thu thập vị trí xe và hiển thị cảnh báo giao nhận chậm.
Intern Phân tích vận tải|Excel, Power BI, SQL|Lập báo cáo so sánh thời gian vận chuyển giữa các tuyến.
Intern IT Helpdesk|Windows, LAN, Office|Hỗ trợ cài đặt máy trạm và lập sổ theo dõi thiết bị kho.
machviet|6|Từ Sơn, Bắc Ninh
Kỹ sư PLC|Siemens, TIA Portal, HMI|Lập trình và mô phỏng quy trình phân loại sản phẩm theo kích thước.
Kỹ sư phần mềm MES|C#, WPF, SQL Server|Xây dựng màn hình theo dõi sản lượng theo từng ca làm việc.
Kỹ sư kiểm thử firmware|C, Python, UART|Viết kịch bản kiểm thử tự động cho bo mạch cảm biến.
Kỹ sư thiết kế PCB|Altium, KiCad, SPI|Thiết kế mạch thu thập tín hiệu và kiểm tra mẫu thử.
Kỹ sư dữ liệu cảm biến|Python, InfluxDB, Grafana|Thiết kế bảng theo dõi nhiệt độ và độ rung theo thời gian.
Lập trình viên C++ Linux|C++, Linux, Qt|Xây dựng giao diện điều khiển thiết bị và ghi nhật ký vận hành.
Intern Embedded|C, STM32, Git|Đọc tín hiệu cảm biến trên bộ thực hành và hiển thị dữ liệu qua UART.
Intern Thị giác máy tính|Python, OpenCV, NumPy|Gắn nhãn ảnh mẫu và đo độ chính xác nhận dạng linh kiện.
mayviet|2|Thủ Đức, TP. Hồ Chí Minh
Site Reliability Engineer|Kubernetes, Prometheus, Go|Theo dõi độ trễ dịch vụ và cải tiến quy trình xử lý sự cố.
Kỹ sư nền tảng|Terraform, Linux, Docker|Chuẩn hóa môi trường thử nghiệm và triển khai tự động cho nhóm phát triển.
Quản trị cơ sở dữ liệu|PostgreSQL, SQL, Linux|Tối ưu truy vấn và diễn tập khôi phục dữ liệu định kỳ.
Backend Golang|Go, gRPC, Redis|Xây dựng dịch vụ đo mức sử dụng tài nguyên đám mây.
Cloud Support Engineer|Linux, DNS, Docker|Phân tích nhật ký dịch vụ và hướng dẫn khách hàng xử lý sự cố.
Kỹ sư tự động hóa CI/CD|GitHub Actions, Bash, Docker|Tối ưu thời gian build và kiểm thử trước mỗi đợt phát hành.
Intern DevOps|Git, Linux, Docker|Đóng gói ứng dụng mẫu và cấu hình chạy kiểm thử tự động.
Intern Cloud Support|Linux, TCP/IP, Bash|Theo dõi trạng thái máy chủ thử nghiệm và viết hướng dẫn vận hành.
mehong|5|Ninh Kiều, Cần Thơ
Chuyên viên BI|Power BI, DAX, SQL|Thiết kế báo cáo doanh số và theo dõi mức tồn kho theo chi nhánh.
Analytics Engineer|dbt, SQL, Git|Chuẩn hóa bảng dữ liệu và xây dựng bộ chỉ số kinh doanh dùng chung.
Data Scientist|Python, Pandas, Statistics|Dự báo nhu cầu tiêu thụ theo mùa và đánh giá sai số mô hình.
Kỹ sư xử lý ngôn ngữ|Python, PyTorch, NLP|Phân loại phản hồi khách hàng bằng tiếng Việt và đánh giá kết quả.
Kỹ sư chất lượng dữ liệu|SQL, Python, ETL|Tìm bản ghi trùng và xây dựng quy tắc kiểm tra dữ liệu đầu vào.
Kỹ sư MLOps|Docker, MLflow, Python|Theo dõi phiên bản mô hình và độ chính xác theo từng lần triển khai.
Intern Data Analyst|Excel, SQL, Power BI|Làm sạch dữ liệu bán hàng và trực quan hóa doanh thu theo tuần.
Intern AI|Python, NumPy, Pandas|Chuẩn bị tập dữ liệu và so sánh các mô hình phân loại cơ bản.
company|2|Quận 3, TP. Hồ Chí Minh
Backend ASP.NET Core|C#, ASP.NET Core, EF Core|Phát triển API quản lý hồ sơ và phân quyền theo vai trò.
Frontend React Developer|React, TypeScript, CSS|Phát triển giao diện tìm kiếm có bộ lọc và phân trang.
Kỹ sư kiểm thử API|Postman, SQL, REST|Xây dựng bộ kiểm thử API quản lý tài khoản và hồ sơ.
Full Stack Developer|Vue, C#, SQL Server|Hoàn thiện trang quản trị nhân sự và chức năng xuất báo cáo.
Chuyên viên phân tích hệ thống|UML, SQL, BPMN|Đặc tả quy trình tuyển dụng và thiết kế sơ đồ dữ liệu.
Lập trình viên ứng dụng desktop|C#, WPF, SQLite|Phát triển phần mềm chấm công nội bộ có khả năng làm việc ngoại tuyến.
Kỹ sư tìm kiếm|Elasticsearch, Python, SQL|Xây dựng bộ lọc từ khóa và cải thiện chất lượng xếp hạng kết quả.
Chuyên viên hỗ trợ ứng dụng|SQL Server, Windows, Excel|Tiếp nhận sự cố và kiểm tra dữ liệu cho khách hàng doanh nghiệp.
Intern Frontend|HTML, CSS, JavaScript|Xây dựng giao diện hồ sơ thích ứng với điện thoại và máy tính.
Intern .NET Backend|C#, SQL, Git, Docker|Viết chức năng tìm kiếm, phân trang và kiểm thử API cùng nhóm ASP.NET Core.`
const accounts=readFileSync(file,'utf8')+'\n'+readFileSync('obj/Tai-khoan-cong-ty-local.txt','utf8')
const address=key=>['company','user'].includes(key)?key+'@timviec.test':'demo.'+key+'@example.invalid'
async function session(key){
    const email=address(key)
    const pass=accounts.split('Email: '+email)[1]?.match(/\r?\nMật khẩu: ([^\r\n]+)/)?.[1]
    assert.ok(pass,email)
    const visit=client(),{token}=await visit(login)
    assert.ok(token)
    const r=await visit(login,{'Input.Email':email,'Input.Password':pass,__RequestVerificationToken:token})
    assert.equal(r.location,'/',email)
    return visit
}
assert.equal(sql("SELECT COUNT(*) FROM __EFMigrationsHistory WHERE MigrationId LIKE '%UniqueJobApplication'"),'1')
const create='/Company/Home/CreatePostJob', submit='/Company/Home/Create', list='/Company/Home/ViewPost'
let demoId,company
for(const block of listings.split(/\n(?=[a-z]+\|\d\|)/)){
    const [heading,...jobs]=block.split('\n')
    const [key,location,detail_location]=heading.split('|')
    const visit=await session(key)
    const page=await visit(create)
    assert.ok(page.token&&page.html.includes('value="Intern"')&&!page.html.includes('Hết lượt đăng tin'))
    const owner="applicationUserId=(SELECT Id FROM AspNetUsers WHERE Email='"+address(key)+"')"
    const names=sql("SELECT CONVERT(varchar(8000),CONVERT(varbinary(4000),job_name),2) FROM post_Jobs WHERE "+owner).split(/\r?\n/).filter(Boolean).map(s=>Buffer.from(s,"hex").toString("utf16le"))
    let total=names.length
    if(key==='bienxanh' && names.includes('Thực tập sinh Frontend React')){
        const id=sql("SELECT TOP(1) Id FROM post_Jobs WHERE "+owner+" AND job_name LIKE N'% sinh Frontend React' AND employmentType='Part-Time'")
        if(id){
            const path='/Company/Home/Edit/'+id
            const edit=await visit(path)
            assert.ok(edit.html.includes('value="Intern"'))
            assert.equal((await visit(path,{employmentType:'Intern',__RequestVerificationToken:edit.token})).location,list)
        }
    }
    for(const [i,row] of jobs.entries()){
        const [title,required_skill,task]=row.split('|')
        const intern=title.startsWith('Intern ')
        const job_name=title+(intern?' (Thực tập sinh)':'')
        if(names.includes(job_name)||total>=10)continue
        const salary_min=intern?3+i%3:12+(i*7+Number(location))%16
        const data={job_name,required_skill,job_description:task+'\n'+(intern?'Tham gia nhóm dự án tối thiểu 3 buổi mỗi tuần trong 12 tuần. Trình bày kết quả với người hướng dẫn vào cuối mỗi tuần.':'Phối hợp với nhóm sản phẩm, viết tài liệu và kiểm tra chất lượng trước khi bàn giao.'),
            benefit:intern?'Có trợ cấp hằng tháng, mentor hướng dẫn và hỗ trợ xác nhận thực tập.':'Làm việc từ thứ Hai đến thứ Sáu, có bảo hiểm và ngân sách học chuyên môn.',
            detail_location,job_LocationId:location,employmentType:intern?'Intern':'Full-Time',salary_min,salary_max:salary_min+(intern?2:6+i%6),
            experienceId:intern?1:salary_min>=22?4:3, majorId:/AI|thị giác|ngôn ngữ|Scientist/i.test(title.replace(/mai/i,''))?3:/SQL|Data|ERP|BI|phân tích/i.test(title)?2:/IT |Cloud|DevOps|IoT|Linux|mạng/i.test(title)?1:4,
            apply_date:new Date(Date.now()+(35+i*2+Number(location))*86400000).toISOString().slice(0,10),__RequestVerificationToken:page.token}
        const result=await visit(submit,data)
        assert.equal(result.location,list,key+' '+title+' HTTP '+result.status)
        total++
    }
    const totals=sql("SELECT COUNT(*),SUM(CASE WHEN employmentType='Intern' THEN 1 ELSE 0 END) FROM post_Jobs WHERE "+owner+" AND is_active=1 AND apply_date>=CONVERT(date,GETDATE())")
    console.log(key,totals,'active / interns')
    assert.equal(totals,'10 2')
    assert.equal((await visit(list)).status,200)
    if(key==='company'){
        company=visit
        demoId=sql("SELECT Id FROM post_Jobs WHERE "+owner+" AND job_name LIKE 'Intern .NET Backend%'")
    }
}
assert.match(demoId,/^\d+$/)
const user=await session('user')
const page='/User/Home/Apply_job/'+demoId
assert.ok((await user('/Home/Details/'+demoId)).html.includes(page))
const apply=await user(page)
const lookup="SELECT Id FROM apply_Jobs WHERE post_JobId="+demoId+" AND applicationUserId=(SELECT Id FROM AspNetUsers WHERE Email='user@timviec.test')"
if(!sql(lookup)){
    assert.ok(apply.token)
    const result=await user(page,upload(apply.token))
    assert.equal(result.location,'/User/Home/ListApply')
}
const id=sql(lookup)
assert.match(id,/^\d+$/)
const details='/Company/Home/DetailsApplyJob/'+id, mine='/User/Home/DetailsApply/'+id, cv='/applications/'+id+'/cv'
assert.ok((await company('/Company/Home/ViewListApplyJob')).html.includes(details))
const profile=await company(details)
assert.ok(profile.html.includes(cv))
for(const visit of [company,user])assert.ok((await visit(cv)).bytes.equals(sampleCv()))
const Feedback='Cảm ơn Minh An đã gửi CV. Nhóm Backend muốn trao đổi thêm về cách em phân trang bằng SQL Server. Em hãy chuẩn bị phần demo quản lý thư viện cho buổi phỏng vấn thử nhé. (Dữ liệu mẫu)'
if(sql("SELECT COUNT(*) FROM apply_Jobs WHERE Id="+id+" AND Feedback IS NULL")==='1'){
    const sent=await company('/Company/Home/UpdateFeedback',{id,Feedback,__RequestVerificationToken:profile.token})
    assert.equal(sent.location,'/Company/Home/ViewListApplyJob')
}
const decode=html=>html.replace(/&#x([0-9a-f]+);/gi,(_,s)=>String.fromCodePoint(parseInt(s,16)))
assert.ok(decode((await user(mine)).html).includes(Feedback))
assert.ok(decode((await user('/User/Home/ListApply')).html).includes('Đã phản hồi'))
assert.ok(decode((await company('/Company/Home/ViewListApplyJob')).html).includes('Đã phản hồi'))
assert.equal((await user(page)).location,mine)
console.log('PASS actual CV bytes, saved feedback, candidate view, duplicate redirect',demoId,id)
