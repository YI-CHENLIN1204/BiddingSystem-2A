import assert from 'node:assert/strict'
import { chromium } from 'playwright'
import { readFile } from 'node:fs/promises'
import { execFileSync } from 'node:child_process'
const id=(await readFile('/tmp/e04-workbooks/d130-draft-id.txt','utf8')).trim()
const base='http://127.0.0.1:19973'
const browser=await chromium.launch({headless:true})
const page=await browser.newPage({viewport:{width:1440,height:1000}})
const errors=[], writes=[]
page.on('pageerror',e=>errors.push(String(e)))
page.on('response',r=>{if(r.url().startsWith(base+'/api/')&&r.status()>=400)errors.push(r.status()+' '+r.url())})
page.on('request',r=>{if(r.method()==='POST'&&r.url().includes('/update-material-mapping'))writes.push(r.postData())})
const get=async()=>{
 const r=await page.request.get(base+'/api/Estimation/mapping-items?projectId='+id+'&status=All&pageSize=200',{headers:{'X-2A-Request':'1'}})
 assert.ok(r.ok(),await r.text())
 return (await r.json()).items
}
const wait=async(l)=>l.waitFor({state:'visible',timeout:20000})
const steel=()=>page.locator('.mapping-card').filter({hasText:'竹節鋼筋材料 2F柱牆'})
const concrete=()=>page.locator('.mapping-card').filter({hasText:'預拌混凝土 2F柱牆'})
const select=(card)=>card.locator('select').last()
const stage=(card)=>card.getByRole('button',{name:/帶入本頁同來源候選/})
const save=(card)=>card.getByRole('button',{name:'人工對應',exact:true})
try{
 const initial=await get()
 assert.equal(initial.length,5)
 assert.equal(initial.filter(x=>x.coreIdentityReview).length,3)
 assert.ok(initial.every(x=>x.mappingStatus==='Pending'&&x.materialId==null&&!x.contributesQuantityHistory))
 await page.goto(base+'/final-bid?projectId='+id)
 await wait(steel().first())
 await wait(stage(steel().first()))
 assert.equal(await steel().count(),2)
 assert.match(await stage(steel().first()).innerText(),/2 筆/)
 const candidate=String(initial.find(x=>x.itemName.startsWith('竹節鋼筋材料')).coreIdentityReview.materialId)
 await stage(steel().first()).click()
 assert.equal(await select(steel().nth(0)).inputValue(),candidate)
 assert.equal(await select(steel().nth(1)).inputValue(),candidate)
 assert.notEqual(await select(concrete()).inputValue(),candidate)
 assert.equal(writes.length,0)
 assert.deepEqual(await get(),initial)
 console.log('PASS D130 batch staging only, no server mutation or unrelated candidate')
 page.once('dialog',d=>d.dismiss())
 await save(steel().first()).click()
 assert.equal(writes.length,0)
 assert.deepEqual(await get(),initial)
 console.log('PASS D130 cancel confirmation has no write')
 page.once('dialog',d=>d.accept())
 const response=page.waitForResponse(r=>r.url().includes('/update-material-mapping')&&r.request().method()==='POST')
 await save(steel().first()).click()
 assert.equal((await response).status(),200)
 await page.waitForFunction(()=>document.querySelectorAll('.mapping-card').length===4)
 assert.equal(await steel().count(),1)
 assert.equal(await select(steel().first()).inputValue(),candidate)
 let rows=await get()
 assert.equal(rows.filter(x=>x.mappingStatus==='Manual').length,1)
 assert.equal(rows.filter(x=>x.coreIdentityReview).length,2)
 assert.equal(writes.length,1)
 assert.match(writes[0],/confirmCoreQuantity/)
 console.log('PASS D130 individual confirmation, other staged row retained')
 page.once('dialog',d=>d.accept())
 const next=page.waitForResponse(r=>r.url().includes('/update-material-mapping')&&r.request().method()==='POST')
 await save(steel().first()).click()
 assert.equal((await next).status(),200)
 await page.waitForFunction(()=>document.querySelectorAll('.mapping-card').length===3)
 rows=await get()
 assert.equal(rows.filter(x=>x.mappingStatus==='Manual').length,2)
 assert.equal(rows.filter(x=>x.coreIdentityReview).length,1)
 assert.equal(rows.filter(x=>x.contributesQuantityHistory).length,2)
 assert.equal(rows.reduce((s,x)=>s+x.amount,0),363000)
 assert.equal(writes.length,2)
 assert.ok(rows.every(x=>x.contributesStructuralPrice))
 assert.deepEqual(errors,[])
 await page.screenshot({path:'/tmp/d130-core-review.png',fullPage:true})
 console.log('D130 CORE REVIEW BROWSER PASS: staging, cancel, two individual saves, source price preserved')
 // Independent HTTP request contexts emulate two clients confirming the same remaining candidate.
 const target=rows.find(x=>x.coreIdentityReview)
 assert.ok(target && target.finalBidItemId && target.coreIdentityReview.materialId)
 // Inspect only the disposable CI PostgreSQL database, not an application or production connection.
 const auditCount=()=>{
   assert.match(String(target.finalBidItemId),/^\d+$/)
   const sql="SELECT count(*) FROM audit_log WHERE entity_type='FinalBidItem' AND action_type='UpdateMapping' AND entity_id='"+target.finalBidItemId+"'"
   return Number(execFileSync('psql',['-X','-h','127.0.0.1','-p','5432','-U','e04_http_fixture','-d','e04_http_fixture','-v','ON_ERROR_STOP=1','-Atc',sql],{encoding:'utf8',env:{...process.env,PGPASSWORD:'e04_http_fixture'}}).trim())
 }
 const beforeAudit=auditCount()
 assert.equal(beforeAudit,0,'untouched candidate has no mapping audit')
 const clients=await Promise.all([browser.newContext(),browser.newContext()])
 try{
   const results=await Promise.all(clients.map(c=>c.request.post(base+'/api/Estimation/update-material-mapping',{
     headers:{'X-2A-Request':'1'},form:{finalBidItemId:String(target.finalBidItemId),materialId:String(target.coreIdentityReview.materialId),confirmCoreQuantity:'true'}
   })))
   const statuses=results.map(r=>r.status()).sort((a,b)=>a-b)
   console.log('D135 concurrent same-row HTTP statuses '+JSON.stringify(statuses))
   assert.deepEqual(statuses,[200,409],'one confirmation must succeed and the other must conflict')
   const after=await get()
   assert.equal(after.filter(x=>x.mappingStatus==='Manual').length,3)
   assert.equal(after.filter(x=>x.coreIdentityReview).length,0)
   assert.deepEqual(after.map(x=>[x.finalBidItemId,x.qty,x.amount]).sort((a,b)=>a[0]-b[0]),rows.map(x=>[x.finalBidItemId,x.qty,x.amount]).sort((a,b)=>a[0]-b[0]))
   console.log('D135 CONCURRENT HTTP PASS: one success, one conflict, source quantities and amounts preserved')
   assert.equal(auditCount(),beforeAudit+1,'only successful confirmation writes an audit record')
   console.log('D137 AUDIT PASS: one mapping audit for two concurrent requests')
 }finally{await Promise.all(clients.map(c=>c.close()))}

}finally{await browser.close()}
