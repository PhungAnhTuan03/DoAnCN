import assert from 'node:assert/strict'
import {unlinkSync} from 'node:fs'

// Runs only in AdminPayment's isolated SQL database after the CV test.
export async function testFeatures({guest,admin,user,company,other,stranger,candidateId,companyId,sql,form}) {
    const [first,second]=sql('SELECT TOP 2 Id FROM post_Jobs ORDER BY Id').split(/\s+/)
    for(const path of ['/', '/Home/About','/Home/Contact','/Home/ListJob','/Home/SearchJobs?job_name=demo',
        '/Home/ListCompany','/Home/DetailsCompany/'+companyId,'/Home/Details/'+first,
        '/Home/Compare?ids='+first+'&ids='+second]) await guest(path)
    await guest('/Home/DetailsCompany/'+candidateId,null,404)
    await guest('/Home/Compare?ids='+first,null,400)
    await guest('/Home/Details/99999',null,404)
    await guest('/api/Jobs/99999',null,404)
    assert.equal(JSON.parse((await guest('/api/Jobs/'+first)).html).id,Number(first))
    assert.equal(JSON.parse((await guest('/api/Jobs')).html).length,3)
    for(const [visit,path,total] of [[company,'MonthlyStatsCompany',3],[other,'MonthlyStatsCompany',0],[admin,'MonthlyStats',3]]) {
        const months=JSON.parse((await visit('/api/Jobs/'+path)).html)
        assert.equal(months.length,12)
        assert.equal(months.reduce((a,b)=>a+b,0),total)
    }
    console.log('PASS public pages, search, companies, comparison, job API, 12 monthly totals by role')

    for(const [visit,role,id,fields] of [[company,'Company',companyId,{Email:'employer@example.invalid',company_name:'KingJob Test'}],
        [user,'User',candidateId,{address:'Test City'}]]) {
        const path='/'+role+'/Profile/UpdateProfile'
        const fullname=role+' Updated'
        const data={Id:id,fullname,...fields}
        const upload=new FormData()
        for(const [key,value] of Object.entries(data)) upload.set(key,value)
        upload.set('__RequestVerificationToken',(await visit(path)).token)
        upload.set('image_url',new Blob(['bad']),'bad.txt')
        await visit(path,upload)
        assert.equal(sql("SELECT COUNT(*) FROM AspNetUsers WHERE fullname='"+fullname+"'"),'0')
        const png=(await guest('/img/hih.png')).bytes
        upload.set('image_url',new Blob([png],{type:'image/png'}),'test.png')
        await visit(path,upload,302)
        const avatar=()=>sql("SELECT image_url FROM AspNetUsers WHERE Id='"+id+"'")
        const url=avatar()
        assert.match(url,/^\/img\/[a-f0-9]{32}\.png$/)
        try {
            assert.deepEqual((await guest(url)).bytes,png)
            await form(visit,path,path,data)
            assert.equal(avatar(),url)
        } finally {
            sql("UPDATE AspNetUsers SET image_url=NULL WHERE Id='"+id+"'")
            unlinkSync('WebTimViecThongMinh/wwwroot'+url)
        }
        assert.equal(sql("SELECT fullname FROM AspNetUsers WHERE Id='"+id+"'"),fullname)
        await visit('/'+role+'/Profile')
    }
    sql("INSERT INTO universities(university_name) VALUES ('Demo University'); INSERT INTO majors(major_name) VALUES ('Demo Major')")
    const education={universityId:sql('SELECT MAX(Id) FROM universities'),MajorId:sql('SELECT MAX(Id) FROM majors'),
        start_date:'2021-01-01',end_date:'2025-01-01',gpa:'3'}
    const profile='/User/Profile',add=profile+'/AddEducation'
    await form(user,add,add,{...education,end_date:'2020-01-01'},200)
    assert.equal(sql('SELECT COUNT(*) FROM educations'),'0')
    await form(user,add,add,education)
    const id=sql('SELECT Id FROM educations')
    const edit=profile+'/UpdateEducation/'+id,remove=profile+'/DeleteEducation/'+id
    await stranger(edit,null,404)
    await form(stranger,add,remove,{},404)
    await form(user,edit,edit,{...education,gpa:'4'})
    assert.ok((await user(profile)).html.includes('Demo University'))
    assert.equal(sql('SELECT COUNT(*) FROM educations WHERE gpa=4'),'1')
    await form(user,profile,remove,{})
    assert.equal(sql('SELECT COUNT(*) FROM educations'),'0')
    console.log('PASS avatar upload, update without image, invalid upload, education dates, add/edit/delete and ownership')

    const cart='/User/JobCart',api='/api/saved-jobs'
    await company(api,null,403)
    for(let i=0;i<2;i++) await user(api,{postJobId:Number(first)})
    assert.deepEqual(JSON.parse((await user(api+'/ids')).html),[Number(first)])
    assert.equal(JSON.parse((await user(api)).html).length,1)
    assert.deepEqual(JSON.parse((await stranger(api)).html),[])
    await user(api+'/'+first,null,200,'DELETE')
    await user(api+'/'+first,null,404,'DELETE')
    await user(cart+'/AddToCart',{Id:first},302)
    assert.deepEqual(JSON.parse((await user(cart+'/CheckCartItem')).html),[first])
    await user(cart)
    await user(cart+'/RemoveFromJobCart/'+first,null,302)
    assert.deepEqual(JSON.parse((await user(api+'/ids')).html),[])
    console.log('PASS save, duplicate, per-account lists and removal via web and API')

    const post='/Company/Home/',change=post+'Edit/'+first,del=post+'Delete/'+first
    await company(post+'Details/'+first)
    await other(change,null,404)
    await form(other,'/Company/Home',del,{},404)
    await form(company,change,change,{job_name:'Edited intern',salary_min:14,salary_max:15})
    assert.equal(sql('SELECT job_name FROM post_Jobs WHERE Id='+first),'Edited intern')
    await form(company,del,del,{})
    await admin('/Admin/Home/Details/'+second)
    await form(admin,'/Admin/Home/ViewPost','/Admin/Home/Delete/'+second,{})
    assert.equal(sql('SELECT COUNT(*) FROM post_Jobs'),'1')
    console.log('PASS company detail/edit/delete, account isolation, admin detail/delete')
}
