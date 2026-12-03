<script setup lang="ts">
import { computed, ref, watch } from 'vue'
import { taiwanToday } from '../services/estimationDate'
import ProjectFields from '../components/ProjectFields.vue'
import BulkMaterialEstimatePanel from '../components/BulkMaterialEstimatePanel.vue'
import { useSystemOptions } from '../composables/useSystemOptions'
import { api } from '../services/api'
import type { ProjectForm } from '../types'

interface PriceReference {
  projectId: number
  projectName: string
  projectDate: string
  floorAreaM2: number
  floorAreaPing: number
  totalAmount: number
  pricePerPing: number
  similarityScore: number
  ageYears: number
  finalWeight: number
}

interface StructuralEstimationResult {
  majorCategory: string
  candidateProjectCount: number
  availableProjectCount: number
  referenceProjectCount: number
  hasEnoughSamples: boolean
  statusMessage: string
  lowerPricePerPing?: number | null
  medianPricePerPing?: number | null
  upperPricePerPing?: number | null
  lowerAmount?: number | null
  medianAmount?: number | null
  upperAmount?: number | null
  analysisStatus: string
  trafficLight: string
  references: PriceReference[]
}

const { options, error: optionsError } = useSystemOptions()
const form = ref<ProjectForm>(emptyForm())
const bulkTarget = computed(() => ({
  projectType: form.value.projectType, structureType: form.value.structureType, city: form.value.city,
  totalFloorArea: form.value.totalFloorArea, siteArea: form.value.siteArea, floorCount: form.value.floorCount,
  basementFloorCount: form.value.basementFloorCount,
  projectDate: form.value.estimationDate ?? '',
  useCloseDate: form.value.estimationDate !== taiwanToday(),
}))
const result = ref<StructuralEstimationResult | null>(null)
const loading = ref(false)
const error = ref('')

function emptyForm(): ProjectForm {
  return {
    projectName: '',
    projectType: '',
    structureType: '',
    city: '',
    totalFloorArea: null,
    siteArea: null,
    floorCount: null,
    basementFloorCount: 0,
    projectMonth: '', estimationDate: taiwanToday(),
  }
}

function validate() {
  if (!form.value.projectType) throw new Error('請選擇建案類型')
  if (!form.value.structureType) throw new Error('請選擇結構類型')
  if (!form.value.city) throw new Error('請選擇縣市')
  if (!form.value.totalFloorArea || form.value.totalFloorArea <= 0) throw new Error('請輸入有效的總樓地板面積')
  if (!form.value.siteArea || form.value.siteArea <= 0) throw new Error('請輸入有效的基地面積')
  if (!form.value.floorCount || form.value.floorCount <= 0) throw new Error('請輸入有效的地上樓層')
  if (form.value.basementFloorCount == null || form.value.basementFloorCount < 0) throw new Error('請輸入有效的地下樓層')
  if (!form.value.estimationDate || form.value.estimationDate > taiwanToday()) throw new Error('請選擇有效的估算基準日（不得晚於今天）')
}

async function estimate() {
  loading.value = true
  error.value = ''
  result.value = null

  try {
    validate()

    result.value = await api<StructuralEstimationResult>('/major-category-price/range', {
      method: 'POST',
      body: JSON.stringify({
        target: {
          projectType: form.value.projectType,
          structureType: form.value.structureType,
          city: form.value.city,
          totalFloorArea: form.value.totalFloorArea,
          siteArea: form.value.siteArea,
          floorCount: form.value.floorCount,
          basementFloorCount: form.value.basementFloorCount,
          projectDate: form.value.estimationDate,
          useCloseDate: form.value.estimationDate !== taiwanToday(),
        },
        majorCategory: '結構體工程',
        observedAmount: null,
      }),
    })
  } catch (caught) {
    error.value = caught instanceof Error ? caught.message : '結構體工程估算失敗'
  } finally {
    loading.value = false
  }
}

function clear() {
  form.value = emptyForm()
  result.value = null
  error.value = ''
}

function formatNumber(value: number | null | undefined, digits = 2) {
  if (value == null) return '—'
  return Number(value).toLocaleString('zh-TW', { maximumFractionDigits: digits })
}

function formatMonth(value?: string | null) {
  return value ? value.slice(0, 7) : '—'
}
interface CoreCategory { detectionCategoryId: number; majorCategoryName: string; detectionCategoryName: string; unitName: string; isActive: boolean }
interface CoreRange {
  detectionCategoryName: string; unitName: string; hasEnoughSamples: boolean; statusMessage: string;
  candidateProjectCount: number; availableProjectCount: number; referenceProjectCount: number;
  lowerQuantity: number | null; medianQuantity: number | null; upperQuantity: number | null;
  references: { projectId: number; projectName: string; actualQuantity: number; usagePerArea: number; similarityScore: number }[]
}
const analysisMode = ref<'price' | 'core' | 'bulk'>('price')
const coreResults = ref<CoreRange[]>([])
const coreErrors = ref<string[]>([])
const coreLoading = ref(false)
let coreGeneration = 0
watch(bulkTarget, () => { coreGeneration++; coreResults.value = []; coreErrors.value = []; coreLoading.value = false })
async function estimateCore() {
  const generation = ++coreGeneration
  coreResults.value = []; coreErrors.value = []; coreLoading.value = true
  try {
    validate()
    const target = { ...bulkTarget.value }
    const categories = await api<CoreCategory[]>('/detection-category')
    const selected = categories.filter(c => c.isActive && c.majorCategoryName === '結構體工程' &&
      ['鋼筋', '混凝土'].includes(c.detectionCategoryName))
    for (const name of ['鋼筋', '混凝土']) {
      const matches = selected.filter(c => c.detectionCategoryName === name)
      if (matches.length !== 1) {
        if (generation === coreGeneration) coreErrors.value.push(name + '：未設定唯一啟用的偵錯細項')
        continue
      }
      try {
        const response = await api<CoreRange>('/detection-category/' + matches[0].detectionCategoryId + '/range', {
          method: 'POST', body: JSON.stringify({ target })
        })
        if (generation === coreGeneration) coreResults.value.push(response)
      } catch (caught) {
        if (generation === coreGeneration) coreErrors.value.push(name + '：' + (caught instanceof Error ? caught.message : '估算失敗'))
      }
    }
  } catch (caught) {
    if (generation === coreGeneration) coreErrors.value.push(caught instanceof Error ? caught.message : '估算失敗')
  } finally {
    if (generation === coreGeneration) coreLoading.value = false
  }
}
</script>

<template>
  <div class="page-stack structural-estimation">
    <div class="page-intro"><div><h2>工程與材料估算</h2><p>依已核定最終標單估算，不建立案件或寫入歷史。今日採現有核定資料，已知結案日期優先，未知則以開工日期作時間權重依據；過往基準日採嚴格結案日期回測。</p></div></div>
    <div class="estimate-modes" role="group" aria-label="估算類型">
      <button v-for="mode in [{ key: 'price', label: '結構體工程價格' }, { key: 'core', label: '鋼筋與混凝土數量' }, { key: 'bulk', label: '其他大宗工項數量' }] as const" :key="mode.key"
        type="button" :class="{ active: analysisMode === mode.key }" :aria-pressed="analysisMode === mode.key" @click="analysisMode = mode.key">{{ mode.label }}</button>
    </div>
    <div v-if="optionsError || (analysisMode === 'price' && error)" class="notice error">{{ optionsError || error }}</div>
    <section class="card estimate-form">
      <div class="card-header"><h3>建案條件</h3></div>
      <div class="card-body">
        <ProjectFields
          v-model="form"
          estimation-dates
          :options="options"
          area-label="總樓地板面積（m²）"
          site-area-label="基地面積（m²）"
          floor-label="地上樓層"
          basement-floor-label="地下樓層"
        />

        <div v-if="analysisMode === 'price'" class="estimate-options mt-4">
          <div class="action-buttons">
            <button type="button" class="btn btn-outline-secondary" :disabled="loading" @click="clear">清除</button>
            <button type="button" class="btn btn-primary" :disabled="loading" @click="estimate">
              {{ loading ? '估算中...' : '開始估算' }}
            </button>
          </div>
        </div>
      </div>
    </section>
    <section v-if="analysisMode === 'core'" class="card">
      <div class="card-header"><h3>結構體工程材料數量</h3></div>
      <div class="card-body">
        <p class="text-muted">沿用歷史鋼筋、混凝土區間模型，不建立標單、偵錯紀錄或歷史交易。結果為概算，並非圖說精算或實際工程驗證。</p>
        <button class="btn btn-primary" type="button" :disabled="coreLoading" @click="estimateCore">{{ coreLoading ? '估算中...' : '估算鋼筋與混凝土' }}</button>
        <div v-for="err in coreErrors" :key="err" class="notice error mt-3">{{ err }}</div>
        <div v-for="item in coreResults" :key="item.detectionCategoryName" class="range-section">
          <h4>{{ item.detectionCategoryName }}</h4>
          <p>{{ item.statusMessage }}</p>
          <p>候選 {{ item.candidateProjectCount }} 案，有資料 {{ item.availableProjectCount }} 案，有效參考 {{ item.referenceProjectCount }} 案。</p>
          <div v-if="item.references.some(r => r.projectName.includes('SYNTHETIC:'))" class="notice info">參考建案包含合成資料，不能視為真實工程準確率。</div>
          <div v-if="item.hasEnoughSamples" class="range-grid">
            <div><span>下界</span><strong>{{ formatNumber(item.lowerQuantity) }}</strong><small>{{ item.unitName }}</small></div>
            <div class="median"><span>中位估算</span><strong>{{ formatNumber(item.medianQuantity) }}</strong><small>{{ item.unitName }}</small></div>
            <div><span>上界</span><strong>{{ formatNumber(item.upperQuantity) }}</strong><small>{{ item.unitName }}</small></div>
          </div>
          <details v-if="item.references.length" class="mt-3"><summary>參考建案與用量</summary>
            <div class="table-wrap"><table><thead><tr><th>建案</th><th>歷史用量</th><th>每平方公尺用量</th><th>相似度</th></tr></thead>
              <tbody><tr v-for="r in item.references" :key="r.projectId"><td>{{ r.projectName }}</td><td>{{ formatNumber(r.actualQuantity) }} {{ item.unitName }}</td><td>{{ formatNumber(r.usagePerArea, 6) }}</td><td>{{ formatNumber(r.similarityScore) }}%</td></tr></tbody>
            </table></div>
          </details>
        </div>
      </div>
    </section>
    <section v-if="analysisMode === 'bulk'" class="card">
      <div class="card-header"><h3>大宗工項數量（鋼骨、模板、土方）</h3></div>
      <BulkMaterialEstimatePanel :target="bulkTarget" />
    </section>

    <section v-if="analysisMode === 'price' && result" class="card result-card">
      <div class="card-header result-head">
        <div>
          <h3>{{ result.majorCategory }}估算結果</h3>
          <div class="text-muted small mt-1">{{ result.statusMessage }}</div>
        </div>
        <span
          class="status-badge"
          :class="result.hasEnoughSamples ? 'ready' : 'insufficient'"
        >
          {{ result.hasEnoughSamples ? '可估算' : '樣本不足' }}
        </span>
      </div>

      <div class="summary-grid">
        <div>
          <span>候選相似建案</span>
          <strong>{{ result.candidateProjectCount }}</strong>
        </div>
        <div>
          <span>有結構體價格資料</span>
          <strong>{{ result.availableProjectCount }}</strong>
        </div>
        <div>
          <span>本次有效參考</span>
          <strong>{{ result.referenceProjectCount }}</strong>
        </div>
      </div>

      <div class="range-section">
        <div class="range-title">每坪單價合理區間</div>
        <div class="range-grid">
          <div>
            <span>下界</span>
            <strong>{{ formatNumber(result.lowerPricePerPing) }}</strong>
            <small>元 / 坪</small>
          </div>
          <div class="median">
            <span>中位估算</span>
            <strong>{{ formatNumber(result.medianPricePerPing) }}</strong>
            <small>元 / 坪</small>
          </div>
          <div>
            <span>上界</span>
            <strong>{{ formatNumber(result.upperPricePerPing) }}</strong>
            <small>元 / 坪</small>
          </div>
        </div>
      </div>

      <div class="range-section">
        <div class="range-title">依本案樓地板面積換算總價區間</div>
        <div class="range-grid">
          <div>
            <span>下界</span>
            <strong>{{ formatNumber(result.lowerAmount) }}</strong>
            <small>元</small>
          </div>
          <div class="median">
            <span>中位估算</span>
            <strong>{{ formatNumber(result.medianAmount) }}</strong>
            <small>元</small>
          </div>
          <div>
            <span>上界</span>
            <strong>{{ formatNumber(result.upperAmount) }}</strong>
            <small>元</small>
          </div>
        </div>
      </div>

      <details class="reference-section" open>
        <summary class="reference-title">本次參考建案（{{ result.referenceProjectCount }} 案）</summary>
        <div v-if="!result.references?.length" class="empty-state">
          目前沒有可用的結構體工程歷史價格資料。
        </div>
        <div v-else class="table-wrap">
          <table>
            <thead>
              <tr>
                <th>建案</th>
                <th>參考日期</th>
                <th>樓地板面積</th>
                <th>結構體總價</th>
                <th>每坪單價</th>
                <th>相似度</th>
                <th>資料年齡</th>
              </tr>
            </thead>
            <tbody>
              <tr v-for="item in result.references" :key="item.projectId">
                <td><strong>{{ item.projectName }}</strong></td>
                <td>{{ item.projectDate?.slice(0, 10) }}</td>
                <td class="number">{{ formatNumber(item.floorAreaM2) }} m²</td>
                <td class="number">{{ formatNumber(item.totalAmount) }}</td>
                <td class="number">{{ formatNumber(item.pricePerPing) }}</td>
                <td class="number">{{ formatNumber(item.similarityScore) }}%</td>
                <td class="number">{{ formatNumber(item.ageYears) }} 年</td>
              </tr>
            </tbody>
          </table>
        </div>
      </details>
    </section>
  </div>
</template>

<style scoped>
.structural-estimation { width: 100%; min-width: 0; max-width: 1500px; margin: 0 auto; gap: 18px; }
.estimate-modes { display: flex; flex-wrap: wrap; gap: 8px; }
.estimate-modes button { background: #fff; color: #526079; border: 1px solid var(--border); padding: 10px 16px; border-radius: 6px; font-weight: 600; }
.estimate-modes button.active { color: #fff; border-color: var(--wz-primary); background: var(--wz-primary); }
.estimate-form :deep(.form-grid) { grid-template-columns: repeat(4, minmax(0, 1fr)); gap: 16px; }
@media (max-width: 1200px) { .estimate-form :deep(.form-grid) { grid-template-columns: repeat(2, minmax(0, 1fr)); } }
@media (max-width: 640px) { .estimate-form :deep(.form-grid) { grid-template-columns: 1fr; } }
.card-header h3 { margin: 0; font-size: 16px; }
.estimate-options { display: flex; justify-content: flex-end; }

.action-buttons { display: flex; gap: 8px; }
.result-head { display: flex; justify-content: space-between; align-items: flex-start; gap: 16px; }
.status-badge { padding: 6px 10px; border-radius: 999px; font-size: 12px; font-weight: 800; }
.status-badge.ready { color: #176e50; background: #e8f8f1; }
.status-badge.insufficient { color: #8a6511; background: #fff5d9; }
.summary-grid { display: grid; grid-template-columns: repeat(3, 1fr); border-bottom: 1px solid #edf0f4; }
.summary-grid div { padding: 18px; border-right: 1px solid #edf0f4; }
.summary-grid div:last-child { border-right: 0; }
.summary-grid span, .range-grid span { display: block; color: var(--muted); font-size: 12px; }
.summary-grid strong { display: block; margin-top: 5px; font-size: 22px; }
.range-section { padding: 20px; border-bottom: 1px solid #edf0f4; }
.range-title, .reference-title { margin-bottom: 12px; font-weight: 800; }
.range-grid { display: grid; grid-template-columns: repeat(3, 1fr); gap: 0; border: 1px solid #e2e6ec; border-radius: 6px; overflow: hidden; }
.range-grid > div { padding: 16px; border-right: 1px solid #e2e6ec; background: #fff; }
.range-grid > div:last-child { border-right: 0; }
.range-grid > div.median { background: var(--blue-soft); }
.range-grid strong { display: block; margin-top: 7px; font-size: 23px; font-variant-numeric: tabular-nums; }
.range-grid small { color: var(--muted); }
.reference-section { padding: 20px; }
.number { text-align: right; font-variant-numeric: tabular-nums; }
@media (max-width: 800px) {
  .estimate-options { align-items: stretch; flex-direction: column; }

  .action-buttons { justify-content: flex-end; }
  .summary-grid, .range-grid { grid-template-columns: 1fr; }
  .summary-grid div { border-right: 0; border-bottom: 1px solid #edf0f4; }
  .summary-grid div:last-child { border-bottom: 0; }
}
</style>
