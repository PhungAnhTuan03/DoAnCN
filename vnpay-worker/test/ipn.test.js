import test from 'node:test'
import assert from 'node:assert/strict'
import {createHmac, randomUUID} from 'node:crypto'
import worker from '../src/index.js'

const home='https://test.invalid'
const url=home+'/Company/Checkout/Ipn'
const secret=randomUUID()
const cache=new Map()
const env={VNP_TMN_CODE:'TEST0001',VNP_HASH_SECRET:secret,
  RECEIPTS:{get:k=>cache.get(k), put:(k,v,opt)=>{assert.equal(opt.expirationTtl,86400);cache.set(k,v)}}}
const signed=(amount='4900000')=>{
  const p=new URLSearchParams({vnp_TmnCode:env.VNP_TMN_CODE,vnp_Amount:amount,vnp_TxnRef:'a'.repeat(32),
    vnp_ResponseCode:'00',vnp_TransactionNo:'123456',vnp_TransactionStatus:'00',vnp_OrderInfo:'Nap 5 luot dang tin'})
  p.sort()
  p.set('vnp_SecureHash',createHmac('sha512',secret).update(p.toString()).digest('hex'))
  return p.toString()
}
async function send(q,e=env){return (await (await worker.fetch(new Request(url+'?'+q),e)).json()).RspCode}
test('public page and restricted routes',async()=>{
  const page=await worker.fetch(new Request(home),env)
  const html=await page.text()
  assert.match(html,/Quản lý tuyển dụng/)
  assert.doesNotMatch(html,/thanh toán|vnpay|₫|nạp tiền/i)
  assert.equal((await worker.fetch(new Request(home+'/appsettings.json'),env)).status,404)
  assert.equal((await worker.fetch(new Request(url,{method:'POST'}),env)).status,405)
})
test('reject missing settings, tampered fields, duplicates and wrong amount',async()=>{
  assert.equal(await send(''),'97')
  assert.equal(await send(signed(),{}),'99')
  assert.equal(await send(signed().replace('4900000','9900000')),'97')
  assert.equal(await send(signed()+'&vnp_Amount=4900000'),'97')
  assert.equal(await send(signed('123')),'04')
  assert.equal(cache.size,0)
})
test('save only signed notification, acknowledge retry and fail closed on storage error',async()=>{
  assert.equal(await send(signed(),{...env,RECEIPTS:{get:()=>null,put:()=>{throw Error()}}}),'99')
  assert.equal(await send(signed()),'00')
  assert.equal(await send(signed()),'02')
  assert.equal(cache.size,1)
})
