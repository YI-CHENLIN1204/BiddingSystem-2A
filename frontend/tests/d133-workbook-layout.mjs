import assert from 'node:assert/strict'
import { chromium } from 'playwright'
import { readFile } from 'node:fs/promises'
const base='http://127.0.0.1:19973'
const browser=await chromium.launch({headless:true})
const page=await browser.newPage({viewport:{width:1366,height:900}})
const errors=[]
page.on('pageerror',e=>errors.push(String(e)))
const api=async(path,opts={})=>{
 const response=await page.request.fetch(base+'/api'+path,{...opts,headers:{'X-2A-Request':'1',...opts.headers}})
 assert.ok(response.ok(),path+' '+response.status()+' '+await response.text())
 return response.json()
}
const upload=async(name)=>({name,mimeType:'application/vnd.openxmlformats-officedocument.spreadsheetml.sheet',buffer:await readFile('/tmp/e04-workbooks/'+name)})
async function inspect(root,input,name){
 await input.setInputFiles('/tmp/e04-workbooks/'+name)
 const picker=root.locator('.workbook-review')
 await picker.getByText('勾選已辨識明細（選填）',{exact:true}).waitFor({state:'visible'})
 await picker.getByRole('button',{name:'勾選已辨識明細（選填）'}).click()
 await picker.getByRole('button',{name:'檢查選取工作表的全部候選明細'}).click()
 const scroller=picker.locator('.inspection-scroll')
 await scroller.waitFor({state:'visible',timeout:20000})
 assert.equal(await scroller.locator('thead th').count(),11)
 assert.equal(await scroller.locator('thead th').last().innerText(),'注意事項')
 return scroller
}
async function geometry(scroll,label,modal=false){
 const result=await scroll.evaluate(el=>{
   el.scrollLeft=el.scrollWidth
   const r=el.getBoundingClientRect(),right=el.querySelector('thead th:last-child').getBoundingClientRect()
   const body=el.closest('.modal-body'),dialog=el.closest('.modal-dialog')
   return {client:el.clientWidth,scroll:el.scrollWidth,left:el.scrollLeft,headerLeft:right.left,headerRight:right.right,boxLeft:r.left+el.clientLeft,boxRight:r.left+el.clientLeft+el.clientWidth,viewport:innerWidth,
     pageWidth:document.documentElement.scrollWidth,
     bodyWidth:body?.clientWidth,bodyScroll:body?.scrollWidth,dialogLeft:dialog?.getBoundingClientRect().left,dialogRight:dialog?.getBoundingClientRect().right}
 })
 assert.ok(result.scroll>result.client&&result.left>0,label+' must scroll within preview')
 assert.ok(result.headerLeft>=result.boxLeft-2&&result.headerRight<=result.boxRight+2,label+' rightmost header fully reachable '+JSON.stringify(result))
 assert.ok(result.boxLeft>=-2&&result.boxRight<=result.viewport+2,label+' preview stays within viewport')
 if(modal){
   assert.ok(result.bodyScroll<=result.bodyWidth+2,label+' modal body must not overflow horizontally')
   assert.ok(result.dialogLeft>=-2&&result.dialogRight<=result.viewport+2,label+' dialog stays within viewport')
 }
 console.log('PASS D133 '+label+' '+JSON.stringify(result))
}
try{
 await page.goto(base+'/final-bid')
 const finalPreview=await inspect(page,page.locator('#finalBidFile'),'normal.xlsx')
 await geometry(finalPreview,'final bid preview 1366')
 await page.screenshot({path:'/tmp/d133-final-bid.png',fullPage:true})
 const created=await api('/analysis-cases/from-upload',{method:'POST',multipart:{excelFile:await upload('normal.xlsx'),caseName:'D133 layout fixture',projectType:'住宅',structureType:'RC',city:'臺中市',totalFloorArea:'1000',siteArea:'500',floorCount:'4',basementFloorCount:'0',projectDate:'2025-01-01',includedSheetNames:JSON.stringify(['結構體工程'])}})
 await page.goto(base+'/analysis-cases/'+created.analysisCaseId)
 await page.getByRole('button',{name:'新增版本',exact:true}).click()
 const dialog=page.getByRole('dialog')
 const preview=await inspect(dialog,dialog.locator('input[type=file]'),'high.xlsx')
 await geometry(preview,'version modal 1366',true)
 await page.screenshot({path:'/tmp/d133-version-modal.png',fullPage:true})
 await page.setViewportSize({width:1024,height:768})
 await geometry(preview,'version modal 1024',true)
 await dialog.getByRole('button',{name:'取消',exact:true}).click()
 assert.equal(await dialog.count(),0)
 const detail=await api('/analysis-cases/'+created.analysisCaseId)
 assert.equal(detail.versions.length,1)
 assert.deepEqual(errors,[])
 console.log('D133 WORKBOOK LAYOUT PASS: preview rightmost column and modal containment; no version submitted')
}finally{await browser.close()}
