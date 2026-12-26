// Run after dotnet build --artifacts-path .\obj\paycheck
import { execFileSync, spawn } from 'node:child_process'
import { randomUUID, createHmac } from 'node:crypto'
import { createServer } from 'node:http'
import { once } from 'node:events'
import { setTimeout as delay } from 'node:timers/promises'
import { resolve } from 'node:path'
import assert from 'node:assert/strict'
import {recruitmentTest} from './RecruitmentFlow.mjs'
import {rmSync} from 'node:fs'
import ipnWorker from '../vnpay-worker/src/index.js'

const db = 'TimViec_Test_' + randomUUID().replaceAll('-', '')
const sql = (query, catalog = db) => execFileSync('sqlcmd', [
    '-E', '-I', '-b', '-S', '.\\SQLEXPRESS', '-d', catalog, '-W', '-h', '-1',
    '-Q', 'SET NOCOUNT ON; ' + query
], {encoding:'utf8', windowsHide:true}).trim()
const sandbox = process.argv.includes('--sandbox')
const freePosting = process.argv.includes('--free-posting')
assert.ok(!(freePosting && sandbox), 'Choose only one test mode')
const secret = randomUUID()
const base = 'http://127.0.0.1:5167'
const callback = '/Company/Checkout/PaymentCallbackVnpay'
const purchase = '/Company/Payment/Purchase'
const password = 'Ab1!' + randomUUID()
const login = '/Identity/Account/Login'
const register = '/Identity/Account/Register'
const creds = name => ({'Input.Email': name+'@example.invalid','Input.Password': password})
function browser() {
    const cookies = new Map()
    return async function request(path, data, status = 200, method = data ? 'POST' : 'GET') {
        const json = method === 'POST' && path === '/api/saved-jobs'
        const res = await fetch(base+path, {
            method, redirect:'manual',
            body:json?JSON.stringify(data):data instanceof FormData?data:data?new URLSearchParams(data):undefined,
            headers:{cookie:[...cookies.values()].join('; '), ...(json?{'Content-Type':'application/json'}:{})}
        })
        for(const c of res.headers.getSetCookie()) cookies.set(c.split('=')[0], c.split(';')[0])
        const bytes=Buffer.from(await res.arrayBuffer()), html=bytes.toString()
        const location = res.headers.get('location')
        if(status) assert.equal(res.status, status, path.split('?')[0]+' HTTP '+res.status+' expected '+status)
        return {html,bytes,type:res.headers.get('content-type'),location,status:res.status,token:html.match(/name="__RequestVerificationToken"[^>]*value="([^"]+)"/)?.[1]}
    }
}
async function signIn(name) {
    const visit=browser()
    const page=await visit(login)
    await visit(login,{...creds(name), __RequestVerificationToken:page.token},302)
    return visit
}
async function form(visit, page, action, data, status=302) {
    const {token}=await visit(page)
    assert(token,'Missing form token '+page)
    return visit(action,{...data,__RequestVerificationToken:token},status)
}
const dll = resolve('obj/paycheck/bin/WebTimViecThongMinh/debug/WebTimViecThongMinh.dll')
// This loopback fixture uses a per-run key and never receives real merchant credentials.
let queryStub, localQueryUrl, queryMode='paid', queries=0
if (!sandbox) {
    const mac = text => createHmac('sha512',secret).update(text).digest('hex')
    queryStub = createServer(async (req,res)=>{
        let body=''
        for await (const chunk of req) body+=chunk
        const data=JSON.parse(body)
        const input=['RequestId','Version','Command','TmnCode','TxnRef','TransactionDate','CreateDate','IpAddr','OrderInfo']
        const expected=mac(input.map(k=>data['vnp_'+k]).join('|'))
        if(data.vnp_SecureHash!==expected || data.vnp_Command!=='querydr' || data.vnp_TmnCode!=='TEST0001'){
            res.writeHead(400).end()
            return
        }
        queries++
        const response = {
            vnp_ResponseId:randomUUID().replaceAll('-',''),vnp_Command:'querydr',vnp_ResponseCode:'00',
            vnp_Message:'Success',vnp_TmnCode:'TEST0001',vnp_TxnRef:data.vnp_TxnRef,
            vnp_Amount:queryMode==='mismatch'?9900000:4900000,vnp_BankCode:'TEST',vnp_PayDate:data.vnp_CreateDate,
            vnp_TransactionNo:'5678901',vnp_TransactionType:'01',vnp_TransactionStatus:queryMode==='pending'?'01':'00',
            vnp_OrderInfo:data.vnp_OrderInfo,vnp_PromotionCode:'',vnp_PromotionAmount:''
        }
        response.vnp_SecureHash=mac(Object.values(response).join('|'))
        if(queryMode==='invalid') response.vnp_SecureHash='0'.repeat(128)
        res.writeHead(200,{'Content-Type':'application/json'}).end(JSON.stringify(response))
    })
    queryStub.listen(0,'127.0.0.1')
    await once(queryStub,'listening')
    localQueryUrl='http://127.0.0.1:'+queryStub.address().port
}
sql('CREATE DATABASE ['+db+']','master')
const server = spawn('dotnet',['--roll-forward','Major',dll,'--urls',base],{
    cwd:resolve('WebTimViecThongMinh'),windowsHide:true,env:{
        ...process.env, CvDirectory:resolve('obj/paycheck',db), ASPNETCORE_ENVIRONMENT:'Development',
        ConnectionStrings__DefaultConnection:'Server=.\\SQLEXPRESS;Database='+db+';Integrated Security=True;Encrypt=False;',
        Logging__LogLevel__Default:'Warning', Vnpay__PaymentBackReturnUrl:base+callback, Vnpay__ShowPaymentUi:String(!freePosting),
        ...(sandbox?{}:{Vnpay__HashSecret:secret,Vnpay__TmnCode:'TEST0001',Vnpay__LocalQueryUrl:localQueryUrl})
    }
})
let errors=''
for(const stream of [server.stdout,server.stderr])stream.on('data',chunk=>{errors+=chunk})
async function runTests() {
    for(let i=0;i<90;i++){
        if(server.exitCode!==null) throw Error('App failed to start')
        try { if((await fetch(base+'/api/jobs')).ok)break } catch {}
        await delay(400)
    }
    assert.equal(sql("SELECT COUNT(*) FROM AspNetRoles"),'3')
    if (process.argv.includes('--seed-check')) {
        for (let pass = 0; pass < 2; pass++) {
            execFileSync('sqlcmd',['-E','-b','-S','.\\SQLEXPRESS','-d',db,'-f','65001','-i','tests/SeedLocal.sql'],
                {windowsHide:true,stdio:'inherit'})
            assert.equal(sql('SELECT COUNT(*) FROM post_Jobs'),'70')
            assert.equal(sql("SELECT COUNT(*) FROM (SELECT applicationUserId FROM post_Jobs GROUP BY applicationUserId HAVING COUNT(*)=10 AND SUM(CASE WHEN employmentType='Intern' THEN 1 ELSE 0 END)=2) t"),'7')
        }
        console.log('PASS seed twice: 7 x 10 jobs, 14 interns')
        return
    }
    assert.equal(sql("SELECT COUNT(*) FROM __EFMigrationsHistory WHERE MigrationId LIKE '%AddPaymentOrders'"),'1')
    for(const name of ['candidate','manager','employer','second',...(freePosting?['another']:[])]) {
        await form(browser(),register,register,{...creds(name),'Input.ConfirmPassword':password,
            'Input.FullName':'Test '+name,'Input.Role':['employer','second'].includes(name)?'Company':'User'})
    }
    sql("UPDATE AspNetUserRoles SET RoleId=(SELECT Id FROM AspNetRoles WHERE Name='Admin') WHERE UserId=(SELECT Id FROM AspNetUsers WHERE Email='manager@example.invalid')")
    const admin=await signIn('manager'), company=await signIn('employer'), user=await signIn('candidate')
    const id=name=>sql("SELECT Id FROM AspNetUsers WHERE Email='"+name+"@example.invalid'")
    const managerId=id('manager'), candidateId=id('candidate'), companyId=id('employer')
    if (freePosting) {
        if (!process.argv.includes('--browser')) {
            const visitor=browser()
            await form(visitor,login,login,{...creds('candidate'),'Input.Password':'wrong'},200)
            await visitor('/User/Profile',null,302)
            const session=await signIn('another')
            await form(session,'/','/Identity/Account/Logout?returnUrl=%2F',{})
            await session('/User/Profile',null,302)
            console.log('PASS wrong password and sign-out')
        }
        const page='/Company/Home/CreatePostJob', action='/Company/Home/Create'
        const noQuotaText=/lượt đăng|hết lượt|nạp tiền|nạp thêm|MonthlyDeposits|\/Company\/Payment/i
        const balance=()=>Number(sql("SELECT PostCount FROM AspNetUsers WHERE Id='"+companyId+"'"))
        const jobCount=()=>Number(sql("SELECT COUNT(*) FROM post_Jobs WHERE applicationUserId='"+companyId+"'"))
        assert.equal(balance(),0)
        for(const path of ['/', '/Company/Home', '/Company/Profile', page])
            assert.ok(!noQuotaText.test((await company(path)).html),path)
        assert.ok(!noQuotaText.test((await admin('/Admin/Home/DetailsCompany/'+companyId)).html))
        await company(purchase,null,404)
        await user(page,null,302)
        const job={job_name:'Free demo',employmentType:'Intern',salary_min:10,salary_max:14,apply_date:'2030-01-01'}
        await form(company,page,action,{...job,salary_min:20},200)
        assert.equal(jobCount(),0)
        for (const target of [0,0,5]) {
            if (target) sql("UPDATE AspNetUsers SET PostCount=5 WHERE Id='"+companyId+"'")
            const before=jobCount()
            const {html}=await company(page)
            assert.ok(html.includes('name="job_name"') && !noQuotaText.test(html))
            const created=await form(company,page,action,{...job,job_name:'Free demo '+before})
            assert.equal(created.location,'/Company/Home/ViewPost')
            assert.equal(jobCount(),before+1)
            assert.equal(balance(),target)
        }
        console.log('PASS free posting: two posts at zero, one at five, no deductions, validation and permissions intact')
        if (process.argv.includes('--browser')) {
            const {testBrowser}=await import('./BrowserRecruitment.mjs')
            return testBrowser({sql,base,password,companyId})
        }
        await recruitmentTest({company,user,other:await signIn('second'),stranger:await signIn('another'),guest:browser(),sql,form})
        const {testFeatures}=await import('./Features.mjs')
        await testFeatures({guest:browser(),admin,user,company,other:await signIn('second'),stranger:await signIn('another'),candidateId,companyId,sql,form})
    }
    for(const p of ['/Admin','/Admin/Home/ListUser','/Admin/Home/ListCompany','/Admin/Home/ViewPost',
        '/Admin/Home/DetailsUser/'+candidateId,'/Admin/Home/DetailsCompany/'+companyId,
        '/Admin/Profile','/Admin/Profile/UpdateProfile','/api/Jobs/MonthlyStats']) {
        await admin(p)
    }
    await admin('/Admin/Home/ThongKe',null,302)
    await company('/Company/Home')
    if (!freePosting) {
        await admin('/api/Jobs/MonthlyDeposits')
        await company(purchase)
        await company('/Company/Payment/ListHistoryPayment')
    }
    console.log('PASS Admin pages and dashboard')
    const profile='/Admin/Profile/UpdateProfile'
    const update=await form(admin,profile,profile,{Id:managerId,fullname:'Test Admin',Email:'manager@example.invalid',mobile_no:'0900000000'},0)
    const pay = async (amount,status=302)=>form(company,purchase,'/Company/Payment/CreatePaymentUrlVnpay',
        {Amount:amount,Name:'Test',OrderType:'other',OrderDescription:'Test'},status)
    assert.equal(update.status,302)
    assert.equal(sql("SELECT fullname FROM AspNetUsers WHERE Email='manager@example.invalid'"),'Test Admin')
    await user('/Admin/Home/ListUser',null,302)
    await company('/api/Jobs/MonthlyStats',null,403)
    for(const [role, target, session, page] of [
        ['User',candidateId,user,'/User/Profile'],
        ['Company',id('second'),await signIn('second'),'/Company/Home']
    ]) {
        const list='/Admin/Home/List'+role
        const change=active=>form(admin,list,'/Admin/Home/SetActive',{id:target,role,active})
        await change(false)
        await session(page,null,302)
        assert.equal(sql("SELECT is_active FROM AspNetUsers WHERE Id='"+target+"'"),'0')
        await change(true)
        await (await signIn(role==='User'?'candidate':'second'))(page)
    }
    console.log('PASS Admin profile, area permissions, locks, logout and reactivation')
    if (freePosting) return
    await pay(70000,400)
    assert.match((await company(callback)).html,/data-payment-state="invalid"/)
    const order = async amount=>{
        const url = new URL((await pay(amount)).location)
        assert.equal(url.origin,'https://sandbox.vnpayment.vn')
        const fields=url.searchParams
        assert.equal(fields.get('vnp_ReturnUrl'),base+callback)
        assert.equal(fields.get('vnp_Amount'),String(amount*100))
        assert.equal(fields.get('vnp_SecureHash').length,128)
        return url
    }
    if (sandbox) {
        const url=await order(49000)
        const res=await fetch(url,{signal:AbortSignal.timeout(15000),redirect:'manual'})
        const path=new URL(res.headers.get('location')||res.url,url)
        const body=await res.text()
        console.log('Sandbox checkout',res.status,path.hostname,path.pathname,
            'errorCode',path.searchParams.get('code'), 'title',body.match(/<title>([^<]*)/i)?.[1])
        assert.ok(res.status<400 && !/error/i.test(path.pathname),'VNPay Sandbox did not accept checkout')
    } else {
        const ipn='/Company/Checkout/Ipn'
        const notify=async query=>JSON.parse((await browser()(ipn+'?'+query)).html).RspCode
        const signed=(url,number,extra={})=>{
            const p=url.searchParams
            const fields=new URLSearchParams({vnp_TmnCode:p.get('vnp_TmnCode'),vnp_TxnRef:p.get('vnp_TxnRef'),
                vnp_Amount:p.get('vnp_Amount'),vnp_OrderInfo:p.get('vnp_OrderInfo'),
                vnp_TransactionNo:String(number),vnp_ResponseCode:'00',vnp_TransactionStatus:'00',...extra})
            fields.sort()
            const hash=createHmac('sha512',secret).update(fields.toString()).digest('hex')
            return fields.toString()+'&vnp_SecureHash='+hash
        }
        const balance=()=>Number(sql("SELECT PostCount FROM AspNetUsers WHERE Email='employer@example.invalid'"))
        const cancelled=await order(49000)
        assert.equal(await notify(signed(cancelled,4321,{vnp_TmnCode:'OTHER'})),'97')
        assert.equal(await notify(signed(cancelled,4321).replace(/vnp_SecureHash=./,'vnp_SecureHash=z')),'97')
        const cancel=signed(cancelled,0,{vnp_ResponseCode:'24',vnp_TransactionStatus:'02'})
        assert.match((await company(callback+'?'+cancel)).html,/data-payment-state="cancelled"/)
        assert.equal(await notify(cancel),'00')
        const failed=await order(99000)
        assert.equal(await notify(signed(failed,345,{vnp_TransactionStatus:'02'})),'00')
        assert.equal(balance(),0)
        const second=await signIn('second')
        let expected=0
        for(const [amount,posts] of [[49000,5],[99000,15],[199000,35]]) {
            const url=await order(amount)
            const query=signed(url,10000+posts)
            assert.equal(await notify(''),'97')
            assert.equal(await notify(signed(url,12345,{vnp_Amount:'999999'})),'04')
            assert.equal(await notify(signed(url,12345,{vnp_TxnRef:randomUUID().replaceAll('-','')})),'01')
            assert.match((await company(callback+'?'+query)).html,/data-payment-state="pending"/)
            assert.equal(balance(),expected)
            const replies=await Promise.all([notify(query),notify(query)])
            assert.deepEqual(replies.sort(),['00','02'])
            assert.equal(await notify(query),'02')
            expected+=posts
            assert.equal(balance(),expected)
            assert.match((await company(callback+'?'+query)).html,/data-payment-state="paid"/)
            const history=await company('/Company/Payment/ListHistoryPayment')
            assert(history.html.includes(url.searchParams.get('vnp_TxnRef')))
            const receipt='/Company/Payment/DetailPayment/'+sql('SELECT MAX(Id) FROM vnpays')
            await company(receipt)
            await second(receipt,null,404)
            assert.equal(sql('SELECT PostCount FROM vnpays WHERE Id=(SELECT MAX(Id) FROM vnpays)'),String(posts))
        }
        assert.equal(sql('SELECT COUNT(*) FROM vnpays'),'3')
        assert.equal(await notify(signed(await order(49000),10005)),'02')
        assert.equal(balance(),55)
        await company('/Company/Home')
        await admin('/Admin')
        for(const [client,route] of [[admin,'MonthlyDeposits'],[company,'MonthlyDepositsCompany']]){
            const totals=JSON.parse((await client('/api/Jobs/'+route)).html)
            assert.equal(totals.reduce((a,b)=>a+b,0),347000)
        }
        console.log('PASS 3 packages, 55 posts, 347000 VND simulated, valid receipts, cancellation, failure, mismatch and parallel retries')
        await form(company,'/Company/Home/CreatePostJob','/Company/Home/Create',
            {job_name:'Admin fixture',salary_min:10,salary_max:14,apply_date:'2030-01-01'})
        const jobId=sql('SELECT MAX(Id) FROM post_Jobs')
        await admin('/Admin/Home/Details/'+jobId)
        await form(admin,'/Admin/Home/ViewPost','/Admin/Home/Delete/'+jobId,{})
        assert.equal(sql('SELECT COUNT(*) FROM post_Jobs'),'0')
        assert.equal(balance(),54)
        console.log('PASS Posting with purchased quota and admin deletion')
        const localOrder=await order(49000)
        const notification=signed(localOrder,5678901)
        const receipts=new Map()
        const env={VNP_TMN_CODE:'TEST0001',VNP_HASH_SECRET:secret,
            RECEIPTS:{get:k=>receipts.get(k),put:(k,v)=>receipts.set(k,v)}}
        const receive=async q=>(await (await ipnWorker.fetch(new Request('https://worker.invalid'+ipn+'?'+q),env)).json()).RspCode
        assert.equal(await receive(notification.replace('4900000','9900000')),'97')
        assert.equal(await receive(notification),'00')
        assert.equal(await receive(notification),'02')
        assert.equal(receipts.size,1)
        assert.equal(balance(),54)
        console.log('PASS Worker IPN fixture: signed notification, retry and isolation from local SQL')
        const returnPage=callback+'?'+notification
        const recheck='/Company/Checkout/CheckSandbox'
        const payload={id:localOrder.searchParams.get('vnp_TxnRef')}
        assert.match((await company(returnPage)).html,/action="\/Company\/Checkout\/CheckSandbox"/)
        await form(second,purchase,recheck,payload,404)
        for (queryMode of ['invalid','pending','mismatch']) {
            assert.match((await form(company,returnPage,recheck,payload,200)).html,/data-payment-state="pending"/)
            assert.equal(balance(),54)
        }
        queryMode='paid'
        for(let i=0;i<2;i++){
            assert.match((await form(company,returnPage,recheck,payload,200)).html,/data-payment-state="paid"/)
            assert.equal(balance(),59)
        }
        assert.equal(queries,4)
        assert.equal(await notify(signed(localOrder,5678901)),'02')
        assert.equal(balance(),59)
        console.log('PASS Local QueryDr fixture: authorized company, valid signature and amount, single credit without public IPN')
    }
}
try {
    await runTests()
    if (freePosting) assert.deepEqual(errors.match(/^(?:warn|fail|crit):.*$/gm) ?? [], [])
} catch(e) {
    console.error(errors.split(/\r?\n/).filter(s=>s.includes('Exception:')).map(s=>s.slice(0,160)).slice(-3))
    throw e
} finally {
    const diagnostics = errors.split(/\r?\n/).filter(line => /^(warn|fail|crit):/.test(line))
    if (diagnostics.length) console.warn('Server diagnostics', [...new Set(diagnostics)])
    queryStub?.close()
    if(server.exitCode===null) {
        const done=once(server,'exit')
        server.kill()
        await done
    }
    sql('ALTER DATABASE ['+db+'] SET SINGLE_USER WITH ROLLBACK IMMEDIATE; DROP DATABASE ['+db+']','master')
    rmSync(resolve('obj/paycheck',db),{force:true,recursive:true})
    console.log('Removed isolated SQL test database')
}
