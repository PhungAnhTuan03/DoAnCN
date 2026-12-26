import assert from 'node:assert/strict'

// Synthetic one-page PDF. No personal files or external services are needed.
export function sampleCv() {
    const lines=['NGUYEN MINH AN','Backend Intern   /   user@timviec.test','',
        'SKILLS','C#   /   ASP.NET Core MVC   /   SQL Server   /   Git','',
        'PROJECT   -   LIBRARY MANAGER','Built a search screen with filters and pagination.',
        'Added validation for book returns and wrote integration tests.','',
        'AVAILABILITY','Three days per week for a twelve-week internship.','','KINGJOB    /    DEMO PROFILE']
    const stream=lines.map((s,i)=>'BT /F '+(i===0?26:13)+' Tf 52 '+(770-i*32)+' Td ('+s+') Tj ET\n').join('')
    const objects=['<< /Type /Catalog /Pages 2 0 R >>','<< /Type /Pages /Kids [3 0 R] /Count 1 >>',
        '<< /Type /Page /Parent 2 0 R /MediaBox [0 0 595 842] /Resources << /Font << /F 4 0 R >> >> /Contents 5 0 R >>',
        '<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica >>','<< /Length '+stream.length+' >>\nstream\n'+stream+'endstream']
    let pdf='%PDF-1.4\n',xref='xref\n0 6\n0000000000 65535 f \n'
    objects.forEach((obj,i)=>{xref+=String(pdf.length).padStart(10,'0')+' 00000 n \n';pdf+=(i+1)+' 0 obj\n'+obj+'\nendobj\n'})
    return Buffer.from(pdf+xref+'trailer\n<< /Size 6 /Root 1 0 R >>\nstartxref\n'+pdf.length+'\n%%EOF\n')
}
export function upload(token,bytes=sampleCv(),name='CV.pdf'){
    const data=new FormData()
    data.set('__RequestVerificationToken',token)
    data.set('FullName','Nguyễn Minh An')
    data.set('Email','user@timviec.test')
    data.set('cover_letter','Em đã làm ứng dụng quản lý thư viện bằng ASP.NET Core và SQL Server. Em mong muốn được thực tập ở nhóm Backend và có thể tham gia ba ngày mỗi tuần.')
    data.set('url_cv',new Blob([bytes],{type:'application/pdf'}),name)
    return data
}
export async function recruitmentTest({company,user,other,stranger,guest,sql,form}){
    const job=sql('SELECT MAX(Id) FROM post_Jobs')
    const path='/User/Home/Apply_job/'+job
    const {token}=await user(path)
    await user('/User/Home/Match/'+job,upload(token,'not pdf'),400)
    await user('/User/Home/Match/'+job,upload(token),422)
    const count=()=>Number(sql('SELECT COUNT(*) FROM apply_Jobs'))
    await user(path,upload(token,'invalid pdf'))
    await user(path,upload(token,sampleCv(),'cv.txt'))
    const invalid=upload(token)
    invalid.set('Email','wrong');invalid.set('FullName',' ');invalid.set('cover_letter',' ')
    await user(path,invalid)
    assert.equal(count(),0)
    for(const [field,value] of [['apply_date',"'2020-01-01'"],['is_active','0']]){
        sql('UPDATE post_Jobs SET '+field+'='+value+' WHERE Id='+job)
        const expected=field==='apply_date'?302:404
        for(const response of [await user(path,null,expected),await user(path,upload(token),expected)])
            if(expected===302)assert.equal(response.location,'/Home/Details/'+job)
        assert.equal(count(),0)
        sql("UPDATE post_Jobs SET apply_date=CONVERT(date,GETDATE()),is_active=1 WHERE Id="+job)
    }
    const responses=await Promise.all([user(path,upload(token),302),user(path,upload(token),302)])
    assert.equal(count(),1)
    const id=sql('SELECT Id FROM apply_Jobs')
    const details='/Company/Home/DetailsApplyJob/'+id, mine='/User/Home/DetailsApply/'+id
    const cv='/applications/'+id+'/cv',action='/Company/Home/UpdateFeedback'
    assert.deepEqual(responses.map(r=>r.location).sort(),[mine,'/User/Home/ListApply'])
    assert.equal((await user(path,null,302)).location,mine)
    assert.equal((await user(path,upload(token),302)).location,mine)
    assert.ok((await company('/Company/Home/ViewListApplyJob')).html.includes(details))
    assert.ok((await company(details)).html.includes(cv))
    for(const visit of [company,user]){
        const doc=await visit(cv)
        assert.equal(doc.type,'application/pdf')
        assert.deepEqual(doc.bytes,sampleCv())
    }
    await guest(cv,null,302)
    await guest('/cv/'+sql('SELECT url_cv FROM apply_Jobs'),null,404)
    await other(details,null,404)
    await other(cv,null,404)
    await stranger(mine,null,404)
    await stranger(cv,null,404)
    await form(other,'/Company/Home',action,{id,Feedback:'Other'},404)
    assert.equal(JSON.parse((await stranger('/inbox')).html).unread,0)
    assert.equal(JSON.parse((await other('/inbox')).html).unread,0)
    const advance='/Company/Home/Advance/'+id
    await form(other,'/Company/Home',advance,{stage:'Rejected'},404)
    await form(company,details,advance,{stage:'Hired'},400)
    await form(company,details,advance,{stage:'Screening'})
    await form(company,details,advance,{stage:'Interview',interviewAt:'2020-01-01T08:00'},200)
    await form(company,details,advance,{stage:'Rejected'})
    await form(company,details,advance,{stage:'Screening'},400)
    assert.equal(sql("SELECT Stage FROM apply_Jobs WHERE Id="+id),'5')
    assert.equal(JSON.parse((await user('/inbox')).html).unread,3)
    await form(stranger,'/','/inbox/read',{through:100},204)
    assert.equal(JSON.parse((await user('/inbox')).html).unread,3)
    console.log('PASS notification isolation, invalid transitions, past date, rejection and terminal state')
    const reply='Thanks, please join an interview.'
    await form(company,details,action,{id,Feedback:reply})
    for(const Feedback of ['   ','x'.repeat(3001)])await form(company,details,action,{id,Feedback},200)
    assert.ok((await user(mine)).html.includes(reply))
    assert.ok((await user('/User/Home/ListApply')).html.includes(mine))
    assert.equal(count(),1)
    console.log('PASS invalid PDF/contact, expiry, closed job, same-day, concurrent submit, PDF bytes, ownership, feedback and candidate view')
}
