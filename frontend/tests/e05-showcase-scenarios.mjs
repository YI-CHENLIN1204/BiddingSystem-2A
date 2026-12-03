// Actual HTTP/Vue; deterministic scenario contract, NOT a new accuracy study.
import assert from 'node:assert/strict'
import { execFileSync } from 'node:child_process'
import { chromium } from 'playwright'
import { readFile,writeFile } from 'node:fs/promises'
const dir='/tmp/e05-showcase',base='http://127.0.0.1:19973'
const {cases,ids}=JSON.parse(await readFile(dir+'/cases.json','utf8'))
const variants=JSON.parse(await readFile(dir+'/variants.json','utf8'))
const baseline=JSON.parse(await readFile('/tmp/d067/d067-observations.json','utf8'))
const c=cases.find(x=>x.id==='RC-001')
assert.ok(c)
const browser=await chromium.launch({headless:true})
const page=await browser.newPage({viewport:{width:1440,height:1000}})
const errors=[],report=[],savedRuns=[]
// This test is pinned to the ephemeral GitHub Actions service. Never use an app/production connection string.
function fixtureSql(sql){
 assert.equal(process.env.GITHUB_ACTIONS,'true')
 assert.equal(process.env.ConnectionStrings__DefaultConnection,'Host=127.0.0.1;Port=5432;Database=e05_traceable_fixture;Username=e05_traceable_fixture;Password=e05_traceable_fixture')
 return execFileSync('psql',['-X','-h','127.0.0.1','-p','5432','-U','e05_traceable_fixture','-d','e05_traceable_fixture','-v','ON_ERROR_STOP=1','-Atq','-c',sql],{encoding:'utf8',env:{...process.env,PGPASSWORD:'e05_traceable_fixture'}}).trim()
}
let eligibilitySuspended=false
function restoreEligibility(){
 if(eligibilitySuspended){
  assert.equal(fixtureSql("WITH updated AS (UPDATE public.project_master SET close_date=DATE '2026-01-22' WHERE project_type='住宅' AND close_date IS NULL RETURNING 1) SELECT count(*) FROM updated"),'12')
  eligibilitySuspended=false
 }
}
page.on('pageerror',e=>errors.push(String(e)))
page.on('response',r=>{if(r.url().startsWith(base+'/api/')&&r.status()>=400)errors.push(r.status()+' '+r.url())})
const api=async(path,opts={})=>{
 const r=await page.request.fetch(base+'/api'+path,{...opts,headers:{'X-2A-Request':'1',...opts.headers}})
 assert.ok(r.ok(),path+' '+r.status()+' '+await r.text());return r.json()
}
const wait=async(locator)=>locator.waitFor({state:'visible',timeout:20000})
const near=(a,b,label)=>{assert.equal(typeof a,'number',label);assert.equal(typeof b,'number',label);assert.ok(Math.abs(a-b)<=0.011,label+' '+a+' vs '+b)}
const file=async n=>({name:n+'.xlsx',mimeType:'application/vnd.openxmlformats-officedocument.spreadsheetml.sheet',buffer:await readFile(dir+'/'+n+'.xlsx')})
const create=async(name,date)=>api('/analysis-cases/from-upload',{method:'POST',multipart:{excelFile:await file(c.id),caseName:name,projectType:c.use,structureType:'RC',city:'臺南市',totalFloorArea:String(c.area),siteArea:String(c.site),floorCount:String(c.floors),basementFloorCount:'0',projectDate:date,includedSheetNames:JSON.stringify(['結構體工程'])}})
function compare(scope,observed,expected,range,light,lo,mid,hi,expectedLight,gray){
 near(observed,expected,'observed '+scope)
 assert.equal(light,expectedLight)
 const e=baseline.find(x=>x.Id===c.id&&x.Scope===scope&&x.Factor===1)
 assert.ok(e)
 if(gray){assert.equal(lo??null,null);assert.equal(mid??null,null);assert.equal(hi??null,null);assert.equal(range?.referenceProjectCount??0,0)}
 else{
  near(lo,e.Lower,'lower');near(mid,e.Median,'median');near(hi,e.Upper,'upper')
  assert.deepEqual(range.references.map(x=>ids[x.projectId]).sort(),[...e.References].sort())
 }
 return {scope,observed,lower:lo??null,median:mid??null,upper:hi??null,light,referenceCount:range?.referenceProjectCount??0}
}
async function runScenario(id,vid,tag,expected,lights){
 const gray=lights[0]==='Gray'
 const qpending=page.waitForResponse(r=>r.url().endsWith('/quantity-analysis')&&r.request().method()==='POST')
 await page.getByRole('button',{name:'數量估算',exact:true}).click()
 const qr=await qpending;assert.equal(qr.status(),200);const q=await qr.json()
 assert.equal(q.analysisBidVersionId,vid);assert.equal(q.result.items.length,2)
 const taiwanToday=new Date(Date.now()+8*3600*1000).toISOString().slice(0,10)
 assert.equal(q.asOfDate.slice(0,10),taiwanToday,'analysis uses actual Taiwan estimation day, not project metadata date')
 const results=[]
 for(const [scope,n,v] of [[0,'混凝土',expected.concrete],[1,'鋼筋',expected.steel]]){
  const x=q.result.items.find(z=>z.detectionCategoryName===n);assert.ok(x)
  results.push(compare(scope,x.observedQuantity,v,x.range,x.trafficLight,x.range?.lowerQuantity,x.range?.medianQuantity,x.range?.upperQuantity,lights[scope],gray))
  if(!gray) await wait(page.getByRole('row').filter({has:page.getByText(n,{exact:true})}).filter({has:page.locator('.traffic.'+x.trafficLight.toLowerCase())}).first())
 }
 if(gray){
  const unavailable=page.getByTestId('unavailable-analysis');await wait(unavailable)
  assert.equal(await unavailable.locator('.traffic.gray').count(),2)
  assert.equal(await page.locator('.traffic.green,.traffic.red').count(),0)
 }
 await page.screenshot({path:dir+'/'+tag+'-quantity.png',fullPage:true})
 const ppending=page.waitForResponse(r=>r.url().endsWith('/major-price-analysis')&&r.request().method()==='POST')
 await page.getByRole('button',{name:'價格異常',exact:true}).click()
 const pr=await ppending;assert.equal(pr.status(),200);const p=await pr.json()
 results.push(compare(2,p.result.observedAmount,expected.price,p.result,p.result.trafficLight,p.result.lowerAmount,p.result.medianAmount,p.result.upperAmount,lights[2],gray))
 if(gray){await wait(page.getByTestId('unavailable-analysis').locator('.traffic.gray'));assert.equal(await page.locator('.traffic.green,.traffic.red').count(),0);assert.equal(await page.locator('.price-grid').count(),0)}
 else await wait(page.locator('.result-status .traffic.'+lights[2].toLowerCase()))
 await page.screenshot({path:dir+'/'+tag+'-price.png',fullPage:true})
 const runs=await api('/analysis-cases/'+id+'/runs')
 const thisVersion=runs.filter(x=>x.analysisBidVersionId===vid)
 assert.equal(thisVersion.length,2);assert.ok(thisVersion.every(x=>x.status==='Completed'))
 for(const run of thisVersion){const detail=await api('/analysis-cases/'+id+'/runs/'+run.analysisRunId);savedRuns.push({id,runId:run.analysisRunId,result:detail.result})}
 report.push({tag,id,vid,results})
 console.log('SCENARIO PASS '+JSON.stringify(report.at(-1)))
}
try{
 const normal=await create('SYNTHETIC E05 RC-001 scenarios','2026-01-25')
 const id=normal.analysisCaseId
 assert.equal(normal.itemCount,28)
 await page.goto(base+'/analysis-cases/'+id)
 await wait(page.getByRole('heading',{name:'SYNTHETIC E05 RC-001 scenarios'}))
 await runScenario(id,normal.analysisBidVersionId,'normal',c,['Green','Green','Green'])
 for(const [tag,lights] of [['quantity-only',['Red','Red','Green']],['price-only',['Green','Green','Red']]]){
  const add=await api('/analysis-cases/'+id+'/versions/upload',{method:'POST',multipart:{excelFile:await file(tag),includedSheetNames:JSON.stringify(['結構體工程'])}})
  assert.equal(add.versionNo,tag==='quantity-only'?2:3)
  await page.reload();await wait(page.getByRole('heading',{name:'Version '+add.versionNo}))
  await runScenario(id,add.analysisBidVersionId,tag,variants[tag],lights)
 }
 const detail=await api('/analysis-cases/'+id);assert.equal(detail.versions.length,3);assert.equal(detail.versions.filter(x=>x.isCurrent).length,1)
 assert.equal((await api('/analysis-cases/'+id+'/runs')).length,6)
 await page.getByRole('button',{name:'歷次偵錯',exact:true}).click()
 const old=page.getByRole('row').filter({hasText:'V1'}).filter({hasText:'數量偵錯'})
 await old.getByRole('button',{name:'查看結果'}).click()
 await wait(page.getByRole('row').filter({has:page.getByText('鋼筋',{exact:true})}).filter({has:page.locator('.traffic.green')}).first())
 await page.screenshot({path:dir+'/restored-v1.png',fullPage:true})
 // The date on a case is metadata, not an as-of override (E02-R20 contract).
 // Temporarily suspend only the 12 residential fixture histories; factory histories remain.
 assert.equal(fixtureSql("SELECT count(*) FROM public.project_master WHERE project_type='住宅' AND close_date=DATE '2026-01-22'"),'12')
 assert.equal(fixtureSql("WITH updated AS (UPDATE public.project_master SET close_date=NULL WHERE project_type='住宅' AND close_date=DATE '2026-01-22' RETURNING 1) SELECT count(*) FROM updated"),'12')
 eligibilitySuspended=true
 assert.equal(fixtureSql("SELECT count(*) FROM public.project_master WHERE project_type='廠房' AND close_date=DATE '2026-01-22'"),'12')
 const gray=await create('SYNTHETIC E05 RC-001 insufficient history','2026-01-21')
 assert.equal((await api('/analysis-cases/'+gray.analysisCaseId)).case.projectDate.slice(0,10),'2026-01-21')
 await page.goto(base+'/analysis-cases/'+gray.analysisCaseId)
 await wait(page.getByRole('heading',{name:'SYNTHETIC E05 RC-001 insufficient history'}))
 await runScenario(gray.analysisCaseId,gray.analysisBidVersionId,'insufficient',c,['Gray','Gray','Gray'])
 for(const s of savedRuns){const actual=await api('/analysis-cases/'+s.id+'/runs/'+s.runId);assert.deepEqual(actual.result,s.result)}
 assert.equal(savedRuns.length,8);assert.equal(report.length,4);assert.deepEqual(errors,[])
 restoreEligibility()
 const qready=await api('/detection-category/readiness'),pready=await api('/major-category-price/readiness')
 assert.equal(qready.readyCount,2);assert.equal(pready.availableProjectCount,24)
 await writeFile(dir+'/scenarios.json',JSON.stringify({report,errors,savedRuns:savedRuns.length},null,2))
 console.log('E05 R02 COMPLETE '+JSON.stringify(report))
}finally{try{restoreEligibility()}finally{await browser.close()}}
