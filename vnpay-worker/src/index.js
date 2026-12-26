import { page } from './page.js'

const headers = {
  'Cache-Control': 'no-store',
  'X-Content-Type-Options': 'nosniff',
  'Referrer-Policy': 'no-referrer',
  'Content-Security-Policy': "default-src 'none'; style-src 'unsafe-inline'; base-uri 'none'; form-action 'none'; frame-ancestors 'none'"
}

const reply = (RspCode, Message) => Response.json({ RspCode, Message }, { headers })
const invalid = () => reply('97', 'Invalid signature or parameters')
const encoder = new TextEncoder()

async function ipn(params, env) {
  const fields = new URLSearchParams()
  const seen = new Set()
  for (const [name, value] of params) {
    if (!/^vnp_[A-Za-z0-9_]+$/.test(name) || seen.has(name)) return invalid()
    seen.add(name)
    if (name !== 'vnp_SecureHash' && name !== 'vnp_SecureHashType' && value) fields.set(name, value)
  }
  const hash = params.get('vnp_SecureHash')
  if (!/^[a-f0-9]{128}$/i.test(hash ?? '')) return invalid()
  if (!env.VNP_HASH_SECRET || !env.VNP_TMN_CODE || !env.RECEIPTS) return reply('99','Not configured')
  fields.sort()
  const key = await crypto.subtle.importKey('raw', encoder.encode(env.VNP_HASH_SECRET),
    { name: 'HMAC', hash: 'SHA-512' }, false, ['verify'])
  const signature = Uint8Array.from(hash.match(/../g), b => parseInt(b, 16))
  if (!await crypto.subtle.verify('HMAC', key, signature, encoder.encode(fields.toString()))
      || fields.get('vnp_TmnCode') !== env.VNP_TMN_CODE) return invalid()

  const id = fields.get('vnp_TxnRef')
  const amount = fields.get('vnp_Amount')
  const status = fields.get('vnp_TransactionStatus')
  const code = fields.get('vnp_ResponseCode')
  const number = fields.get('vnp_TransactionNo')
  if (!/^[a-f0-9]{32}$/.test(id ?? '')) return reply('01','Order not found')
  if (!['4900000','9900000','19900000'].includes(amount)) return reply('04','Invalid amount')
  if (!/^[0-9A-Z]{2}$/.test(code ?? '') || !/^[0-9A-Z]{2}$/.test(status ?? '')) return invalid()
  if (code === '00' && status === '00' && !/^[1-9][0-9]*$/.test(number ?? '')) return invalid()

  // Only acknowledge receipt. The local app independently queries VNPay before granting posts.
  const record = 'ipn:' + id + ':' + hash.toLowerCase()
  if (await env.RECEIPTS.get(record)) return reply('02','Order already confirmed')
  await env.RECEIPTS.put(record, JSON.stringify({amount, status, code}), {expirationTtl: 86400})
  return reply('00','Confirm Success')
}

export default {
  async fetch(request, env) {
    const url = new URL(request.url)
    if (url.pathname === '/' && ['GET','HEAD'].includes(request.method))
      return new Response(request.method === 'GET' ? page : null, {
        headers: {...headers, 'Content-Type': 'text/html; charset=utf-8'}
      })
    if (url.pathname !== '/Company/Checkout/Ipn') return new Response('Not found', {status:404, headers})
    if (request.method !== 'GET') return new Response(null, {status:405, headers:{...headers, Allow:'GET'}})
    if (url.search.length > 8192) return invalid()
    try { return await ipn(url.searchParams, env) }
    catch { return reply('99','Unable to save notification') }
  }
}
