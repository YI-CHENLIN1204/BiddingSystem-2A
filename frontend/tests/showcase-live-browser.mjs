// No API interception: actual published ASP.NET Core + PostgreSQL through built Vue.
import assert from 'node:assert/strict'
import { chromium } from 'playwright'
import { readFile } from 'node:fs/promises'
const browser=await chromium.launch({headless:true})
const base='http://127.0.0.1:19973'
const page=await browser.newPage({viewport:{width:1440,height:1000}})
const errors=[]
page.on('pageerror',e=>errors.push(String(e)))
page.on('response',r=>{if(r.url().startsWith(base+'/api/')&&r.status()>=400)errors.push(r.status()+' '+r.url())})
const api=async(path,opts={})=>{
 const r=await page.request.fetch(base+'/api'+path,{...opts,headers:{'X-2A-Request':'1',...opts.headers}})
 assert.ok(r.ok(),path+' '+r.status()+' '+await r.text())
 return r.json()
}
const wait=async(locator)=>locator.waitFor({state:'visible',timeout:20000})
const upload=async(name)=>({name,mimeType:'application/vnd.openxmlformats-officedocument.spreadsheetml.sheet',buffer:await readFile('/tmp/e04-workbooks/'+name)})
try{
 const created=await api('/analysis-cases/from-upload',{method:'POST',multipart:{excelFile:await upload('normal.xlsx'),caseName:'E04 live browser',projectType:'住宅',structureType:'RC',city:'臺中市',totalFloorArea:'1000',siteArea:'500',floorCount:'4',basementFloorCount:'0',projectDate:'2025-01-01',includedSheetNames:JSON.stringify(['結構體工程'])}})
 const id=created.analysisCaseId,v1=created.analysisBidVersionId
 assert.equal(created.itemCount,4)
 await page.goto(base+'/analysis-cases/'+id)
 await wait(page.getByRole('heading',{name:'E04 live browser'}))
 const checkArithmetic=async(versionId,expected)=>{
   const data=await api('/analysis-cases/'+id+'/versions/'+versionId)
   assert.equal(data.items.length,4)
   const counts={Consistent:0,NeedsReview:0,NotEvaluated:0}
   for(const item of data.items)counts[item.arithmeticReview.status]++
   assert.deepEqual(counts,expected)
   await page.getByRole('button',{name:'版本工項',exact:true}).click()
   await wait(page.getByTestId('arithmetic-summary'))
   for(const [status,n] of Object.entries(expected))assert.equal(await page.locator('[data-arithmetic-status="'+status+'"]').count(),n)
   assert.match(await page.getByTestId('arithmetic-summary').innerText(),/紅綠燈獨立/)
 }
 await checkArithmetic(v1,{Consistent:1,NeedsReview:1,NotEvaluated:2})
 const mismatch=page.getByRole('row').filter({hasText:'鋼筋綁紮工資'}).locator('[data-arithmetic-status="NeedsReview"]')
 await wait(mismatch)
 assert.match(await mismatch.innerText(),/9,000/)
 assert.match(await mismatch.innerText(),/-1,000/)
 await page.screenshot({path:'/tmp/e04-arithmetic.png',fullPage:true})
 console.log('PASS actual V1 arithmetic UI: mismatch alongside valid and unassessed rows')
 const runQuantity=async(light,quantity,concrete)=>{
   const p=page.waitForResponse(r=>r.url().endsWith('/quantity-analysis')&&r.request().method()==='POST')
   await page.getByRole('button',{name:'數量估算',exact:true}).click()
   const res=await p;assert.equal(res.status(),200);const data=(await res.json()).result
   assert.equal(data.items.length,2)
   for(const [name,amount,median] of [['鋼筋',quantity,1000],['混凝土',concrete,100]]){
     const item=data.items.find(x=>x.detectionCategoryName===name)
     assert.equal(item.trafficLight,light);assert.equal(item.observedQuantity,amount);assert.equal(item.range.medianQuantity,median);assert.equal(item.range.referenceProjectCount,5)
     const row=page.getByRole('row').filter({has:page.getByText(name,{exact:true})}).filter({has:page.locator('.traffic.'+light.toLowerCase())})
     await wait(row.first())
     assert.ok((await row.first().innerText()).includes(amount.toLocaleString('en-US')))
   }
 }
 const runPrice=async(light,amount)=>{
   const p=page.waitForResponse(r=>r.url().endsWith('/major-price-analysis')&&r.request().method()==='POST')
   await page.getByRole('button',{name:'價格異常',exact:true}).click()
   const res=await p;assert.equal(res.status(),200);const data=(await res.json()).result
   assert.equal(data.trafficLight,light);assert.equal(data.observedAmount,amount);assert.equal(data.medianAmount,348000);assert.equal(data.referenceProjectCount,5)
   await wait(page.locator('.result-status .traffic.'+light.toLowerCase()))
   await wait(page.locator('.price-grid').getByText(amount.toLocaleString('en-US'),{exact:true}))
 }
 await runQuantity('Green',1000,100);await runPrice('Green',348000)
 console.log('PASS actual HTTP and rendered UI normal quantity and price')
 const added=await api('/analysis-cases/'+id+'/versions/upload',{method:'POST',multipart:{excelFile:await upload('high.xlsx'),includedSheetNames:JSON.stringify(['結構體工程'])}})
 assert.equal(added.versionNo,2)
 await page.reload();await wait(page.getByRole('heading',{name:'Version 2'}))
 await checkArithmetic(added.analysisBidVersionId,{Consistent:2,NeedsReview:0,NotEvaluated:2})
 console.log('PASS actual V2 separate arithmetic states; coherent high bid is not an arithmetic mismatch')
 await runQuantity('Red',1500,150);await runPrice('Red',522000)
 console.log('PASS actual HTTP and rendered UI abnormal revised version')
 const detail=await api('/analysis-cases/'+id);assert.equal(detail.versions.length,2)
 const runs=await api('/analysis-cases/'+id+'/runs');assert.equal(runs.length,4)
 const old=runs.find(r=>r.analysisBidVersionId===v1&&r.runType==='Quantity')
 const saved=await api('/analysis-cases/'+id+'/runs/'+old.analysisRunId)
 assert.equal(saved.result.items.find(x=>x.detectionCategoryName==='鋼筋').observedQuantity,1000)
 await page.getByRole('button',{name:'歷次偵錯',exact:true}).click()
 const oldRow=page.getByRole('row').filter({hasText:'V1'}).filter({hasText:'數量偵錯'})
 await oldRow.getByRole('button',{name:'查看結果'}).click()
 await wait(page.getByRole('row').filter({has:page.getByText('鋼筋',{exact:true})}).filter({has:page.locator('.traffic.green')}).first())
 console.log('PASS persisted V1 restored via actual browser run history')
 await page.screenshot({path:'/tmp/e04-browser.png',fullPage:true})
 const historyId=(await readFile('/tmp/e04-workbooks/history-id.txt','utf8')).trim()
 await page.goto(base+'/final-bid?projectId='+historyId)
 const filter=page.locator('select').filter({has:page.locator('option[value="All"]')}).filter({has:page.locator('option[value="Manual"]')})
 await wait(filter)
 await filter.selectOption('All')
 await wait(page.locator('.mapping-card').filter({hasText:'竹節鋼筋'}))
 assert.equal(await page.locator('.mapping-card [data-arithmetic-status="Consistent"]').count(),2)
 assert.equal(await page.locator('.mapping-card [data-arithmetic-status="NotEvaluated"]').count(),2)
 await page.screenshot({path:'/tmp/e04-history-arithmetic.png',fullPage:true})
 console.log('PASS historical detail UI actual mapping API')
 assert.deepEqual(errors,[])
 console.log('LIVE BROWSER PASS: real backend, no mocked API')
}finally{await browser.close()}
