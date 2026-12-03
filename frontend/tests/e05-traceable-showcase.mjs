// Frozen D067 baseline is evidence, not a new accuracy evaluation.
import assert from 'node:assert/strict'
import { chromium } from 'playwright'
import { readFile,writeFile } from 'node:fs/promises'
const dir='/tmp/e05-showcase',base='http://127.0.0.1:19973'
const {cases,ids}=JSON.parse(await readFile(dir+'/cases.json','utf8'))
const baseline=JSON.parse(await readFile('/tmp/d067/d067-observations.json','utf8'))
const browser=await chromium.launch({headless:true})
const page=await browser.newPage({viewport:{width:1440,height:1000}})
const errors=[],report=[]
page.on('pageerror',e=>errors.push(String(e)))
page.on('response',r=>{if(r.url().startsWith(base+'/api/')&&r.status()>=400)errors.push(r.status()+' '+r.url())})
const api=async(path,opts={})=>{
 const r=await page.request.fetch(base+'/api'+path,{...opts,headers:{'X-2A-Request':'1',...opts.headers}})
 assert.ok(r.ok(),path+' '+r.status()+' '+await r.text())
 return r.json()
}
const wait=async(locator)=>locator.waitFor({state:'visible',timeout:20000})
const near=(a,b,label)=>{assert.equal(typeof a,'number',label);assert.equal(typeof b,'number',label);assert.ok(Math.abs(a-b)<=0.011,label+' '+a+' vs '+b)}
function compare(c,scope,observed,range,light,lo,mid,hi){
 const e=baseline.find(x=>x.Id===c.id&&x.Scope===scope&&x.Factor===1)
 assert.ok(e,'frozen baseline observation')
 near(observed,e.Observed,'observed')
 near(lo,e.Lower,'lower');near(mid,e.Median,'median');near(hi,e.Upper,'upper')
 assert.equal(light,e.Light)
 assert.deepEqual(range.references.map(x=>ids[x.projectId]).sort(),[...e.References].sort())
 report.push({case:c.id,use:c.use,scope,observed,lower:lo,median:mid,upper:hi,light,referenceIds:range.references.map(x=>ids[x.projectId]),directBaseline:{observed:e.Observed,lower:e.Lower,median:e.Median,upper:e.Upper,light:e.Light}})
}
try{
 const qready=await api('/detection-category/readiness'),pready=await api('/major-category-price/readiness')
 assert.equal(qready.readyCount,2);assert.equal(pready.availableProjectCount,24)
 for(const c of cases){
  const name='SYNTHETIC E05 '+c.id
  const file={name:c.id+'.xlsx',mimeType:'application/vnd.openxmlformats-officedocument.spreadsheetml.sheet',buffer:await readFile(dir+'/'+c.id+'.xlsx')}
  const created=await api('/analysis-cases/from-upload',{method:'POST',multipart:{excelFile:file,caseName:name,projectType:c.use,structureType:'RC',city:'臺南市',totalFloorArea:String(c.area),siteArea:String(c.site),floorCount:String(c.floors),basementFloorCount:'0',projectDate:'2026-01-25',includedSheetNames:JSON.stringify(['結構體工程'])}})
  assert.equal(created.itemCount,28)
  const id=created.analysisCaseId,vid=created.analysisBidVersionId
  await page.goto(base+'/analysis-cases/'+id)
  await wait(page.getByRole('heading',{name}))
  const qtyResponse=page.waitForResponse(r=>r.url().endsWith('/quantity-analysis')&&r.request().method()==='POST')
  await page.getByRole('button',{name:'數量估算',exact:true}).click()
  const qres=await qtyResponse;assert.equal(qres.status(),200);const q=(await qres.json()).result
  assert.equal(q.items.length,2)
  for(const [scope,n,value] of [[0,'混凝土',c.concrete],[1,'鋼筋',c.steel]]){
   const x=q.items.find(z=>z.detectionCategoryName===n)
   near(x.observedQuantity,value,n+' truth')
   compare(c,scope,x.observedQuantity,x.range,x.trafficLight,x.range.lowerQuantity,x.range.medianQuantity,x.range.upperQuantity)
   await wait(page.getByRole('row').filter({has:page.getByText(n,{exact:true})}).filter({has:page.locator('.traffic.'+x.trafficLight.toLowerCase())}).first())
  }
  await page.screenshot({path:dir+'/'+c.id+'-quantity.png',fullPage:true})
  const priceResponse=page.waitForResponse(r=>r.url().endsWith('/major-price-analysis')&&r.request().method()==='POST')
  await page.getByRole('button',{name:'價格異常',exact:true}).click()
  const pres=await priceResponse;assert.equal(pres.status(),200);const p=(await pres.json()).result
  near(p.observedAmount,c.price,'price truth')
  compare(c,2,p.observedAmount,p,p.trafficLight,p.lowerAmount,p.medianAmount,p.upperAmount)
  await wait(page.locator('.result-status .traffic.'+p.trafficLight.toLowerCase()))
  await page.screenshot({path:dir+'/'+c.id+'-price.png',fullPage:true})
  const runs=await api('/analysis-cases/'+id+'/runs');assert.equal(runs.length,2)
  for(const run of runs){assert.equal(run.analysisBidVersionId,vid);assert.equal(run.status,'Completed')}
  console.log('PASS actual Excel -> saved browser quantity/price runs, unchanged D067 ranges',c.id,c.use)
 }
 assert.equal(report.length,6);assert.deepEqual(errors,[])
 await writeFile(dir+'/comparison.json',JSON.stringify({report,errors},null,2))
 console.log('E05 BROWSER COMPLETE '+JSON.stringify(report))
}finally{await browser.close()}
