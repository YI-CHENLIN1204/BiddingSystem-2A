import assert from 'node:assert/strict'
import {chromium} from 'playwright'
const base='http://127.0.0.1:19973'
const browser=await chromium.launch({headless:true})
const page=await browser.newPage({viewport:{width:1440,height:1000}})
const errors=[];page.on('pageerror',e=>errors.push(String(e)))
const api=async path=>{const r=await page.request.get(base+'/api'+path,{headers:{'X-2A-Request':'1'}});assert.ok(r.ok(),await r.text());return r.json()}
const posts=async(path,action,count=1)=>{const seen=[];const listener=r=>{if(r.request().method()==='POST'&&path.test(r.url()))seen.push(r)};page.on('response',listener);try{await action();await page.waitForFunction(()=>!document.body.innerText.includes('估算中...'));await page.waitForTimeout(300);assert.equal(seen.length,count);return await Promise.all(seen.map(async r=>{assert.ok(r.ok(),await r.text());return {data:await r.json(),request:r.request().postDataJSON()}}))}finally{page.off('response',listener)}}
try{
 const before={cases:await api('/analysis-cases'),projects:await api('/projects')}
 await page.goto(base+'/estimation')
 await page.getByRole('heading',{name:'工程與材料估算',exact:true}).waitFor()
 assert.equal(await page.locator('input[type=file]').count(),0)
 for(const [label,value] of [['建案類型','住宅'],['結構類型','RC'],['縣市','臺中市']])await page.locator('label.field').filter({has:page.getByText(label,{exact:true})}).locator('select').selectOption(value)
 for(const [label,value] of [['總樓地板面積（m²）','1000'],['基地面積（m²）','500'],['地上樓層','4'],['地下樓層','0']])await page.locator('label.field').filter({has:page.getByText(label,{exact:true})}).locator('input').fill(value)
 const today=await page.locator('input[type=date]').inputValue()
 let [p]=await posts(/\/major-category-price\/range$/,()=>page.getByRole('button',{name:'開始估算',exact:true}).click())
 assert.equal(p.request.target.useCloseDate,false);assert.equal(p.request.target.projectDate,today);assert.equal(p.request.observedAmount,null)
 assert.equal(p.data.hasEnoughSamples,true);assert.equal(p.data.referenceProjectCount,5);assert.equal(p.data.medianAmount,348000)
 assert.equal(p.data.trafficLight,'Gray')
 await page.getByText('可估算',{exact:true}).waitFor()
 await page.screenshot({path:'/tmp/d089/price.png',fullPage:true})
 console.log('PASS no-upload price',JSON.stringify({median:p.data.medianAmount,refs:p.data.referenceProjectCount,light:p.data.trafficLight}))
 await page.getByRole('button',{name:'鋼筋與混凝土數量',exact:true}).click()
 let q=await posts(/\/detection-category\/\d+\/range$/,()=>page.getByRole('button',{name:'估算鋼筋與混凝土',exact:true}).click(),2)
 for(const [name,value] of [['鋼筋',1000],['混凝土',100]]){const x=q.find(x=>x.data.detectionCategoryName===name);assert.ok(x);assert.equal(x.request.target.useCloseDate,false);assert.equal(x.data.referenceProjectCount,5);assert.equal(x.data.medianQuantity,value);assert.equal(x.data.hasEnoughSamples,true)}
 await page.screenshot({path:'/tmp/d089/quantity.png',fullPage:true})
 console.log('PASS no-upload quantity',JSON.stringify(q.map(x=>({name:x.data.detectionCategoryName,median:x.data.medianQuantity,refs:x.data.referenceProjectCount}))))
 await page.getByRole('button',{name:'結構體工程價格',exact:true}).click()
 await page.locator('input[type=date]').fill('2020-01-01')
 ;[p]=await posts(/\/major-category-price\/range$/,()=>page.getByRole('button',{name:'開始估算',exact:true}).click())
 assert.equal(p.request.target.useCloseDate,true);assert.equal(p.data.hasEnoughSamples,false);assert.equal(p.data.referenceProjectCount,0);assert.equal(p.data.medianAmount,null)
 await page.getByText('樣本不足',{exact:true}).waitFor()
 await page.getByRole('button',{name:'鋼筋與混凝土數量',exact:true}).click()
 q=await posts(/\/detection-category\/\d+\/range$/,()=>page.getByRole('button',{name:'估算鋼筋與混凝土',exact:true}).click(),2)
 assert.ok(q.every(x=>x.request.target.useCloseDate===true&&!x.data.hasEnoughSamples&&x.data.referenceProjectCount===0&&x.data.medianQuantity==null))
 assert.equal(await page.locator('.range-grid').count(),0)
 await page.screenshot({path:'/tmp/d089/insufficient.png',fullPage:true})
 assert.deepEqual(await api('/analysis-cases'),before.cases);assert.deepEqual(await api('/projects'),before.projects)
 assert.deepEqual(errors,[])
 console.log('D089 PASS standalone estimate, date exclusion, no case or project writes, no browser errors')
}catch(e){console.log('D089 diagnostic',JSON.stringify({url:page.url(),errors,body:(await page.locator('body').innerText()).slice(-4000)}));await page.screenshot({path:'/tmp/d089/failure.png',fullPage:true}).catch(()=>{});throw e}finally{await browser.close()}
