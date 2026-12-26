// npm install --prefix obj/browsercheck --no-save playwright-core
// node tests/AdminPayment.mjs --free-posting --browser
import assert from 'node:assert/strict'
import {mkdirSync} from 'node:fs'
import {resolve} from 'node:path'
import {chromium} from '../obj/browsercheck/node_modules/playwright-core/index.mjs'
import {sampleCv} from './RecruitmentFlow.mjs'

export async function testBrowser({sql,base,password,companyId}){
    const browser=await chromium.launch({channel:'chrome',headless:true})
    const dir=resolve('obj/browsercheck/shots')
    mkdirSync(dir,{recursive:true})
    const problems=new Set()
    const desktop={width:1366,height:850}, mobile={width:390,height:844}
    const go=async(page,path)=>page.goto(base+path,{waitUntil:'domcontentloaded'})
    const snap=async(page,name)=>{
        await page.waitForTimeout(250)
        const overflow=await page.evaluate(()=>document.documentElement.scrollWidth-innerWidth)
        if(overflow>2)problems.add(name+' overflow '+overflow)
        await page.screenshot({path:resolve(dir,name+'.jpg'),quality:76,animations:'disabled'})
    }
    const login=async name=>{
        const page=await browser.newPage({viewport:desktop,locale:'vi-VN'})
        page.setDefaultTimeout(18000)
        page.on('response',r=>{
            if(r.url().startsWith(base) && r.status()>=400 && !r.url().includes('/Apply_job/'))
                problems.add(r.status()+' '+r.url().replace(base,'').split('?')[0])
        })
        page.on('pageerror',e=>problems.add(e.message.slice(0,120)))
        await go(page,'/Identity/Account/Login')
        await page.locator('#Input_Email').fill(name+'@example.invalid')
        await page.locator('#Input_Password').fill(password)
        await page.locator('#login-submit').click()
        await page.waitForURL(base+'/')
        return page
    }
    try {
        sql("UPDATE AspNetUsers SET company_name=N'Sao Mai Studio' WHERE Id='"+companyId+"'")
        const [company,user]=await Promise.all([login('employer'),login('candidate')])
        const today=sql('SELECT CONVERT(char(10),GETDATE(),23)')
        const title='Intern Backend ASP.NET Core'
        const viewPost='/Company/Home/ViewPost'
        await go(company,viewPost)
        await company.locator('a[href$="/CreatePostJob"]').last().click()
        const fields={job_name:title,job_description:'Phát triển chức năng tìm kiếm và kiểm tra API cùng nhóm sản phẩm.',
            required_skill:'C#, SQL Server, Git',benefit:'Có mentor hướng dẫn và hỗ trợ xác nhận thực tập.',
            apply_date:today,salary_min:'4',salary_max:'6',detail_location:'Cầu Giấy, Hà Nội'}
        for(const [name,value] of Object.entries(fields))await company.locator('#'+name).fill(value)
        for(const key of ['job_LocationId','experienceId','majorId'])await company.locator('#'+key).selectOption({index:1})
        await company.locator('#employmentType').selectOption('Intern')
        await company.evaluate(()=>scrollTo(0,0))
        await snap(company,'01-create')
        await company.locator('form[action$="/Create"] button[type=submit]').click()
        await company.waitForURL(base+viewPost)
        const id=sql('SELECT MAX(Id) FROM post_Jobs')
        const staleId=Number(id)-1
        const apply='/User/Home/Apply_job/', details='/Home/Details/'
        const input=async()=>{
            await user.locator('#FullName').fill('Nguyễn Minh An')
            await user.locator('#Email').fill('user@timviec.test')
            await user.locator('#cover_letter').fill('Em đã làm dự án quản lý thư viện với ASP.NET Core và SQL Server. Em có thể thực tập ba buổi mỗi tuần.')
            await user.locator('#url_cv').setInputFiles({name:'CV-Mau.pdf',mimeType:'application/pdf',buffer:sampleCv()})
        }
        const send=()=>user.locator('form[enctype="multipart/form-data"] button[type=submit]').click()
        // Tie creation times to exercise the deterministic secondary sort.
        sql('UPDATE post_Jobs SET create_at=(SELECT create_at FROM post_Jobs WHERE Id='+id+') WHERE Id='+staleId)
        await company.reload()
        await snap(company,'02-posts')
        assert.ok((await company.locator('tbody tr').first().innerText()).includes(title))
        await go(user,'/')
        const first=user.locator('.mochi-job-card').first()
        assert.ok((await first.innerText()).includes(title))
        await first.scrollIntoViewIfNeeded()
        await snap(user,'03-home')
        await first.locator('a[href="'+details+id+'"]').first().click()
        await snap(user,'04-details')
        await user.locator('a[href="'+apply+id+'"]').click()
        await input()
        await snap(user,'05-cv')
        await user.setViewportSize(mobile)
        await snap(user,'06-cv-phone')
        await user.setViewportSize(desktop)
        await send()
        await user.waitForURL(base+'/User/Home/ListApply')
        const application=sql('SELECT Id FROM apply_Jobs WHERE post_JobId='+id)
        assert.match(application,/^\d+$/)
        await snap(user,'07-pending')
        assert.ok((await user.locator('body').innerText()).includes('Chờ phản hồi'))
        await company.getByText('Tuyển dụng',{exact:true}).first().hover()
        await company.locator('a[href$="/ViewListApplyJob"]').first().click()
        await snap(company,'08-list')
        await company.locator('a[href$="/DetailsApplyJob/'+application+'"]').click()
        await snap(company,'09-feedback')
        const pdf=company.waitForResponse(r=>r.url().endsWith('/applications/'+application+'/cv'))
        await company.locator('#openPdfButton').click()
        const doc=await pdf
        assert.equal(doc.status(),200)
        assert.equal(doc.headers()['content-type'],'application/pdf')
        await company.waitForTimeout(3500)
        await snap(company,'10-pdf')
        await company.locator('#closePdfButton').click()
        const reply='Cảm ơn Minh An. Nhóm Backend mời bạn phỏng vấn vào sáng thứ Hai. Hãy chuẩn bị demo dự án thư viện nhé!'
        await company.locator('#feedback').fill(reply)
        await company.locator('form[action$="/UpdateFeedback"] button[type=submit]').click()
        await company.waitForURL(base+'/Company/Home/ViewListApplyJob')
        await user.reload()
        await user.getByText('Đã phản hồi',{exact:true}).first().waitFor()
        await user.locator('a[href$="/DetailsApply/'+application+'"]').last().click()
        assert.ok((await user.locator('body').innerText()).includes(reply))
        await snap(user,'11-reply')
        await user.setViewportSize(mobile)
        await snap(user,'12-reply-phone')
        await user.setViewportSize(desktop)
        console.log('PASS Chrome: both logins, post, newest, deadline today, apply, PDF viewer, company response, candidate read')
        const oldTitle=sql('SELECT job_name FROM post_Jobs WHERE Id='+staleId)
        await go(user,'/Home/ListJob')
        const card=user.locator('.job-item').filter({hasText:oldTitle}).first()
        await card.locator('button[data-save-job-id]').click()
        await user.waitForTimeout(500)
        await go(user,apply+staleId)
        await input()
        sql('UPDATE post_Jobs SET apply_date=DATEADD(day,-1,GETDATE()) WHERE Id='+staleId)
        await send()
        await user.waitForURL(base+details+staleId)
        await snap(user,'13-stale')
        assert.equal(sql('SELECT COUNT(*) FROM apply_Jobs WHERE post_JobId='+staleId),'0')
        const expired=async(page,path,name)=>{
            await go(page,path)
            const label=page.getByText('Hết hạn',{exact:true}).first()
            if(await label.count())await label.scrollIntoViewIfNeeded()
            else problems.add(name+' missing expired badge')
            if(await page.locator('a[href="'+apply+staleId+'"]').count())problems.add(name+' active apply link')
            await snap(page,name)
        }
        await expired(user,'/','14-expired-home')
        await expired(user,'/Home/ListJob','15-expired-list')
        assert.ok((await first.innerText()).includes(title))
        await expired(user,'/Home/SearchJobs?job_name=Free','15-search')
        await expired(user,details+staleId,'16-expired-details')
        await expired(user,'/Home/DetailsCompany/'+companyId,'17-expired-company')
        await expired(user,'/User/JobCart','18-expired-saved')
        await expired(company,viewPost,'19-expired-manager')
        await user.setViewportSize(mobile)
        await expired(user,'/Home/ListJob','20-phone-list')
        await company.setViewportSize(mobile)
        await snap(company,'21-phone-company')
        await company.locator('.navbar-toggler').click()
        await company.getByText('Tuyển dụng',{exact:true}).first().click()
        await company.locator('a[href$="/ViewListApplyJob"]').first().click()
        await snap(company,'21-phone-inbox')
        await go(user,apply+staleId)
        assert.equal(user.url(),base+details+staleId)
        assert.equal(await user.locator('input[type=file]').count(),0)
        assert.equal(sql('SELECT COUNT(*) FROM apply_Jobs WHERE post_JobId='+staleId),'0')
        console.log('PASS stale form and direct expired URL blocked')
        await user.setViewportSize(desktop)
        await go(user,'/Home/ListJob?job_name=C%23')
        assert.ok((await first.innerText()).includes(title))
        await go(user,'/Home/ListJob')
        const checkboxes=user.locator('.opening input[data-compare]')
        await checkboxes.first().check()
        assert.ok(await user.locator('.compare-go').isDisabled())
        await checkboxes.nth(1).check()
        await user.locator('.compare-go').click()
        await user.waitForURL('**/Home/Compare?*')
        assert.equal(await user.locator('.compare-table thead a').count(),2)
        assert.equal(await user.locator('a[href="'+apply+staleId+'"]').count(),0)
        await snap(user,'22-compare')
        await go(user,details+id)
        await user.locator('.compare-clear').click()
        assert.equal(await user.locator('input[data-compare]:checked').count(),0)
        console.log('PASS skill search and side-by-side comparison')
    } catch(e){
        for(const [i,ctx] of browser.contexts().entries())for(const page of ctx.pages()){
            console.log('page',i,new URL(page.url()).pathname)
            if(!page.url().includes('/Login'))await snap(page,'failure'+i).catch(()=>{})
        }
        throw e
    } finally {
        console.log('UI notes',Array.from(problems))
        await browser.close()
    }
    assert.equal(problems.size,0)
}
