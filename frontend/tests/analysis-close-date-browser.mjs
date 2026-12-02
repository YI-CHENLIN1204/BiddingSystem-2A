// Actual built Vue page in Chromium; all API responses are controlled fixtures.
// No production connection or HTTP writes to a real backend.
import assert from 'node:assert/strict'
import { chromium } from 'playwright'

const browser = await chromium.launch({ headless: true })
try {
  const page = await browser.newPage({ viewport: { width: 1440, height: 1000 } })
  const errors = []
  const requests = []
  const bulkPayloads=[]
  const asOfDate='2026-12-02'
  page.on('pageerror', e => errors.push(String(e)))
  const c = { analysisCaseId: 77, caseName: '受控瀏覽器驗收', projectType: '住宅', structureType: 'SRC',
    city: '臺中市', totalFloorArea: 1000, siteArea: 500, floorCount: 4, basementFloorCount: 1,
    projectDate: '2025-01-01', status: 'Draft', versionCount: 1, currentVersionId: 101, updatedAt: '2025-01-01' }
  const v = { analysisBidVersionId: 101, versionNo: 1, sourceType: 'Upload', sourceFileName: 'fixture.xlsx',
    isCurrent: true, itemCount: 1, createdAt: '2025-01-01' }
  const result = { analysisCaseId: 77, totalGroupCount: 2, analyzedGroupCount: 1, insufficientDataCount: 1, skippedGroupCount: 0,
    items: [
      { majorCategoryName: '結構體工程', detectionCategoryName: '鋼筋', observedQuantity: 3000, unitName: 'kg',
        observedUsagePerArea: 3, analysisStatus: 'Normal', trafficLight: 'Green', message: '位於合理範圍',
        range: { lowerQuantity: 1000, medianQuantity: 3000, upperQuantity: 5000, referenceProjectCount: 5, references: [] } },
      { majorCategoryName: '結構體工程', detectionCategoryName: '混凝土', observedQuantity: 100, unitName: 'm3',
        analysisStatus: 'InsufficientData', trafficLight: 'Gray', message: '受控測試：只有四案',
        range: { lowerQuantity: null, medianQuantity: null, upperQuantity: null, referenceProjectCount: 4, references: [] } }
    ] }
  const price = { majorCategory: '結構體工程', candidateProjectCount: 0, availableProjectCount: 0,
    referenceProjectCount: 0, hasEnoughSamples: false, statusMessage: '受控測試：沒有相似建案',
    observedAmount: 50000, lowerPricePerPing: null, medianPricePerPing: null, upperPricePerPing: null,
    analysisStatus: 'InsufficientData', trafficLight: 'Gray' }
  const run = { analysisRunId: 201, analysisBidVersionId: 101, versionNo: 1, runType: 'Quantity',
    status: 'Completed', createdAt: '2025-01-01' }
  const pascal = x => Array.isArray(x) ? x.map(pascal) : x && typeof x === 'object'
    ? Object.fromEntries(Object.entries(x).map(([k,v]) => [k[0].toUpperCase()+k.slice(1),pascal(v)])) : x
  const responses = {
    'GET /api/analysis-cases/77': { case: c, versions: [v] },
    'GET /api/analysis-cases/77/runs': [run],
    'GET /api/one-d/status': { configured: false, message: 'fixture' },
    'GET /api/analysis-cases/policy': { quantityEstimation: { estimableMajorCategories:['結構體工程'], detectionCategories:['鋼筋','混凝土'], rule:'' },
      priceEstimation:{majorCategories:['結構體工程'],rule:''} },
    'GET /api/analysis-cases/77/versions/101': { case:c,version:v,items:[{analysisBidItemId:1,itemName:'鋼筋',majorCategory:'結構體工程',quantity:3000,unit:'kg'}] },
    'GET /api/analysis-cases/77/versions/101/quantity-scope': { itemCount:1,includedItemCount:1,excludedItemCount:0,pendingItemCount:0,excludedQuantityCandidateCount:0,items:[],note:'fixture' },
    'POST /api/analysis-cases/77/versions/101/quantity-analysis': { analysisRunId:201,analysisCaseId:77,analysisBidVersionId:101,versionNo:1,sourceType:'Upload',asOfDate,result },
    'GET /api/bulk-material-estimates/options': { profiles:[{key:'structural-steel',structures:['SRC'],materials:[{materialId:3,materialName:'結構鋼骨',unitName:'kg'}]}] },
    'GET /api/bulk-material-estimates/cases/77/versions/101/quantities': [{profileKey:'structural-steel',materialId:3,materialName:'結構鋼骨',observedQuantity:3000,unit:'kg'}],
    'POST /api/bulk-material-estimates/range': {lowerQuantity:null,medianQuantity:null,upperQuantity:null,message:'fixture'},
    'POST /api/analysis-cases/77/versions/101/major-price-analysis': { analysisRunId:202,result:price },
    'GET /api/analysis-cases/77/runs/201': {...run,result:pascal(result)}
  }
  await page.route('**/api/**', async route => {
    const request=route.request()
    const key=request.method()+' '+new URL(request.url()).pathname
    requests.push(key)
    if(key==='POST /api/bulk-material-estimates/range')bulkPayloads.push(request.postDataJSON())
    if (!Object.hasOwn(responses,key)) { errors.push('unexpected API '+key); await route.fulfill({status:404,json:{message:'unexpected fixture route'}}); return }
    await route.fulfill({json:responses[key]})
  })
  const check = async (locator, text) => {
    await locator.waitFor({state:'visible'})
    assert.ok((await locator.innerText()).includes(text),text)
  }
  await page.goto('http://127.0.0.1:5174/analysis-cases/77')
  await check(page.getByRole('heading',{name:c.caseName}),c.caseName)
  await page.getByRole('button',{name:'數量估算',exact:true}).click()
  const unavailable=page.getByTestId('unavailable-analysis')
  await check(unavailable,'受控測試：只有四案')
  await check(unavailable,'樣本不足')
  const normal=page.getByRole('row').filter({hasText:'3,000'}).filter({hasText:'正常'})
  await check(normal,'5,000')
  assert.equal(await normal.locator('.traffic.green').count(),1)
  assert.equal(await unavailable.locator('.traffic.gray').count(),1)
  console.log('PASS browser quantity mixed valid and gray results')
  await page.getByRole('button',{name:'價格異常',exact:true}).click()
  await check(unavailable,'受控測試：沒有相似建案')
  await check(unavailable,'樣本不足')
  assert.equal(await unavailable.locator('.traffic.gray').count(),1)
  assert.equal(await page.locator('.price-grid').count(),0)
  console.log('PASS browser price no-history result, no invented estimate')
  await page.getByRole('button',{name:'歷次偵錯',exact:true}).click()
  await page.getByRole('button',{name:'查看結果',exact:true}).click()
  await check(unavailable,'受控測試：只有四案')
  await check(normal,'正常')
  console.log('PASS browser saved PascalCase result preserves gray and green')
  assert.ok(requests.includes('POST /api/analysis-cases/77/versions/101/quantity-analysis'))
  assert.ok(requests.includes('POST /api/analysis-cases/77/versions/101/major-price-analysis'))
  assert.equal(bulkPayloads.length,1)
  assert.equal(bulkPayloads[0].target.useCloseDate,true)
  assert.equal(bulkPayloads[0].target.projectDate,asOfDate)
  assert.notEqual(bulkPayloads[0].target.projectDate,c.projectDate)
  console.log('PASS browser additional quantity uses new run as-of date, not original case date')
  assert.deepEqual(errors,[])
  console.log('FRONTEND CLOSE DATE BROWSER PASS: 4 scenarios')
} finally { await browser.close() }
