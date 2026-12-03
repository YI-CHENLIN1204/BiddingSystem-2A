import assert from 'node:assert/strict'
import {chromium} from 'playwright'
const base='http://127.0.0.1:19973', file='/tmp/d086/multi.xlsx'
const browser=await chromium.launch({headless:true})
const page=await browser.newPage({viewport:{width:1440,height:1000}})
const errors=[];page.on('pageerror',e=>errors.push(String(e)))
const wait=async l=>l.waitFor({state:'visible',timeout:20000})
const api=async(path)=>{let r=await page.request.get(base+'/api'+path,{headers:{'X-2A-Request':'1'}});assert.ok(r.ok(),path+' '+await r.text());return r.json()}
const response=async(path,action,status=200)=>{let [r]=await Promise.all([page.waitForResponse(r=>r.url().endsWith(path)&&r.request().method()==='POST'&&(!path.endsWith('/major-price-analysis')||r.request().postDataJSON()?.majorCategory==='結構體工程')),action()]);assert.equal(r.status(),status,path+' '+await r.text());return r.json()}
async function fields(root,name,historical){
 await root.getByLabel(historical?'工程專案名稱':'案件名稱',{exact:true}).fill(name)
 for(const [label,value] of [['建案類型','住宅'],['結構類型','RC'],['縣市','臺中市']])await root.locator('label.field').filter({has:page.getByText(label,{exact:true})}).locator('select').selectOption(value)
 for(const [label,value] of [[historical?'總樓地板面積':'總樓地板面積（m²）','1000'],['基地面積','500'],['地上樓層','4'],['地下樓層','0']])await root.locator('label.field').filter({has:page.getByText(label,{exact:true})}).locator('input').fill(value)
 if(historical)await root.locator('input[type=date]').fill('2025-01-01')
 else await root.locator('input[type=month]').fill('2025-01')
}
async function selectAndInspect(root){
 const picker=root.locator('.workbook-review')
 await response('/tender-import/preview',()=>root.locator('input[type=file]').setInputFiles(file))
 await wait(picker.getByText('未選舊版',{exact:true}))
 for(const name of ['工程總表','甲表','乙表','任意名稱','基礎表','待確認表']){
  await picker.locator('label').filter({has:page.getByText(name,{exact:true})}).locator('input[type=checkbox]').check()
 }
 const report=await response('/tender-import/inspect',()=>picker.getByRole('button',{name:'檢查選取工作表的全部候選明細'}).click())
 assert.equal(report.totalRows,9)
 assert.equal(report.rows.find(x=>x.itemName==="預拌混凝土供料及施工").candidateType,"Excluded")
 assert.equal(report.rows.filter(x=>x.classificationState==='Provisional').length,7)
 assert.equal(report.rows.filter(x=>x.classificationState==='Review').length,1)
 assert.equal(report.rows.reduce((a,x)=>a+x.amount,0),1270)
 await wait(picker.getByText('標準工項及工程大項確認',{exact:true}))
 return picker
}
async function confirm(picker,conflict){
 await picker.getByRole('button',{name:'確認全部未確認的分類建議'}).click()
 await wait(picker.getByText(/已確認 8 筆/))
 const row=picker.getByLabel('確認 待確認表 第 2 列工程大項',{exact:true})
 assert.equal(await row.inputValue(),'')
 if(conflict){await row.selectOption('結構體工程');await wait(picker.getByText(/已確認 9 筆/))}
}
async function observe(id,vid,expected,steelIncluded=true){
 const v=await api('/analysis-cases/'+id+'/versions/'+vid)
 assert.equal(v.items.length,9)
 assert.equal(v.items.reduce((a,x)=>a+x.amount,0),1270)
 assert.equal(v.items.filter(x=>x.majorCategory==='結構體工程').reduce((a,x)=>a+x.amount,0),expected)
 const scope=await api('/analysis-cases/'+id+'/versions/'+vid+'/quantity-scope')
 assert.equal(scope.items.find(x=>x.itemName==='預拌混凝土供料及施工').status,'Excluded')
 assert.equal(scope.items.filter(x=>x.status==='Included'&&x.detectionCategory==='鋼筋').reduce((a,x)=>a+x.normalizedQuantity,0),steelIncluded?100:0)
 assert.equal(scope.items.filter(x=>x.status==='Included'&&x.detectionCategory==='混凝土').reduce((a,x)=>a+x.normalizedQuantity,0),10)
 const q=await response('/quantity-analysis',()=>page.getByRole('button',{name:'數量估算',exact:true}).click())
 assert.equal(q.analysisBidVersionId,vid)
 for(const [n,qty] of [['鋼筋',100],['混凝土',10]]){let x=q.result.items.find(x=>x.detectionCategoryName===n);if(n==='鋼筋'&&!steelIncluded){assert.ok(!x||x.trafficLight==='Gray');continue}assert.ok(x);assert.equal(x.observedQuantity,qty)}
 await page.getByRole('button',{name:'價格異常',exact:true}).waitFor({state:'visible'});
 const p=await response('/major-price-analysis',()=>page.getByRole('button',{name:'價格異常',exact:true}).click())
 assert.equal(p.analysisBidVersionId,vid);assert.equal(p.result.observedAmount,expected)
 console.log('D086 observed',JSON.stringify({vid,price:expected,quantities:[steelIncluded?100:null,10],priceLight:p.result.trafficLight,quantityLights:q.result.items.map(x=>x.trafficLight)}))
 return {v,p,q}
}
try{
 await page.goto(base+'/final-bid')
 const form=page.locator('form.admin-main-card')
 await fields(form,'D086 historical',true)
 let picker=await selectAndInspect(form);await confirm(picker,true)
 const h=await response('/Estimation/upload-final-bid',()=>form.getByRole('button',{name:'匯入並建立審核草稿'}).click())
 const s=await api('/projects/'+h.projectId+'/2a-summary')
 assert.equal(s.historyStatus,'Draft');assert.equal(s.structuralItemCount,8);assert.equal(s.structuralAmount,1190)
 console.log('PASS historical browser confirmation, 1190 structural draft')
 await page.goto(base+'/analysis-cases')
 await page.getByRole('button',{name:'新增待偵錯案件',exact:true}).click()
 let dialog=page.getByRole('dialog');await fields(dialog,'D086 target',false)
 picker=await selectAndInspect(dialog)
 // Unclassified rows rejected; no silent target creation.
 const before=await api('/analysis-cases')
 await response('/analysis-cases/from-upload',()=>dialog.getByRole('button',{name:'建立案件',exact:true}).click(),400)
 assert.deepEqual(await api('/analysis-cases'),before)
 await confirm(picker,false)
 const conflict=await response('/analysis-cases/from-upload',()=>dialog.getByRole('button',{name:'建立案件',exact:true}).click(),400)
 assert.match(conflict.message,/分類衝突/)
 assert.deepEqual(await api('/analysis-cases'),before)
 await picker.getByLabel('確認 待確認表 第 2 列工程大項',{exact:true}).selectOption('門窗工程')
 await wait(picker.getByText(/已確認 9 筆/))
 const v1=await response('/analysis-cases/from-upload',()=>dialog.getByRole('button',{name:'建立案件',exact:true}).click())
 const id=v1.analysisCaseId
 await wait(page.getByRole('heading',{name:'D086 target',exact:true}))
 const old=await observe(id,v1.analysisBidVersionId,1100)
 // Explicitly confirmed alternative classification; show how corrected version changes only the price.
 assert.equal(old.v.items.find(x=>x.sheetName==='待確認表').majorCategory,'門窗工程')
 console.log('PASS conflicting known source blocked until explicit review; confirmed alternative price differs by 90')
 await page.getByRole('button',{name:'新增版本',exact:true}).click()
 dialog=page.getByRole('dialog')
 picker=await selectAndInspect(dialog);await confirm(picker,true)
 await page.screenshot({path:'/tmp/d086/confirm.png',fullPage:true})
 const v2=await response('/versions/upload',()=>dialog.getByRole('button',{name:'建立新版本',exact:true}).click())
 await wait(page.getByRole('heading',{name:'Version 2'}))
 const revised=await observe(id,v2.analysisBidVersionId,1190)
 assert.equal(revised.v.items.find(x=>x.sheetName==='待確認表').sourceCategory1,'門窗工程')
 assert.equal(revised.v.items.find(x=>x.sheetName==='待確認表').majorCategory,'結構體工程')
 const original=await api('/analysis-cases/'+id+'/versions/'+v1.analysisBidVersionId)
 assert.deepEqual(original.items,old.v.items)
 const saved=await api('/analysis-cases/'+id+'/runs/'+old.p.analysisRunId)
 assert.equal(saved.result.observedAmount,1100)
 assert.equal((await api('/projects/'+h.projectId+'/2a-summary')).historyStatus,'Draft')
 await page.getByRole('button',{name:'新增版本',exact:true}).click()
 dialog=page.getByRole('dialog')
 picker=await selectAndInspect(dialog);await confirm(picker,true)
 await picker.getByLabel('確認 乙表 第 2 列材料量',{exact:true}).selectOption('Exclude')
 await wait(picker.getByText(/材料量確認 1 筆/))
 const v3=await response('/versions/upload',()=>dialog.getByRole('button',{name:'建立新版本',exact:true}).click())
 await wait(page.getByRole('heading',{name:'Version 3'}))
 const manual=await observe(id,v3.analysisBidVersionId,1190,false)
 assert.equal(manual.v.items.find(x=>x.itemName==='竹節鋼筋 SD420').quantity,100)
 assert.equal(manual.v.items.find(x=>x.itemName==='竹節鋼筋 SD420').amount,300)
 const manualScope=await api('/analysis-cases/'+id+'/versions/'+v3.analysisBidVersionId+'/quantity-scope')
 assert.equal(manualScope.items.find(x=>x.itemName==='竹節鋼筋 SD420').confirmedQuantityDecision,'Exclude')
 assert.deepEqual((await api('/analysis-cases/'+id+'/versions/'+v2.analysisBidVersionId)).items,revised.v.items)
 assert.deepEqual(errors,[])
 console.log('D088 BROWSER PASS: quantity-only review excluded steel, original quantity and price retained')
 await page.screenshot({path:'/tmp/d086/result.png',fullPage:true})
 console.log('D086 BROWSER PASS: three entries, price correction 1100 to 1190, same quantities and original snapshot')
}catch(e){
 console.log('D086 diagnostic',JSON.stringify({url:page.url(),errors,body:(await page.locator('body').innerText()).slice(-5000)}))
 await page.screenshot({path:'/tmp/d086/failure.png',fullPage:true}).catch(()=>{})
 throw e
}finally{await browser.close()}
