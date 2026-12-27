<script setup lang="ts">
import { computed, ref, watch } from 'vue'
import type { TenderColumnSelection, TenderRowClassification } from '../types/tenderColumns'
import { apiForm } from '../services/api'
import TenderImportError from './TenderImportError.vue'

interface SheetPreview {
  name: string
  itemCount: number
  sampleItems: string[]
  recommendation: string
  reason: string
}
interface PreviewResult { fileName: string; sheets: SheetPreview[]; message: string }

type CandidateType = 'Rebar' | 'Concrete' | 'Excluded' | 'Other'
interface InspectionRow {
  sheetName: string
  rowNumber: number
  itemCode: string
  itemName: string
  spec: string
  unit: string
  qty: number | null
  unitPrice: number | null
  amount: number | null
  category1: string
  category2: string
  category3: string
  effectiveMajorCategory: string | null
  candidateType: CandidateType
  standardQuantity: number | null
  standardUnit: string | null
  warnings: string[]
  rowToken?: string
  standardWorkName?: string | null
  suggestedMajorCategory?: string | null
  classificationState?: string
  classificationReason?: string
  confirmedMajorCategory?: string | null
  quantityReviewOptions?: string[]
  confirmedQuantityDecision?: string | null
  requiresDetailReview?: boolean
  confirmedDetailDecision?: string | null
  explicitNote?: string
  chargeCandidate?: string
  chargeReason?: string
}
interface QuantitySummary {
  candidateType: CandidateType
  label: string
  unit: string
  candidateRowCount: number
  convertedRowCount: number
  reviewRowCount: number
  candidateQuantity: number
}
interface InspectionResult {
  totalRows: number
  warningRows: number
  quantitySummaries: QuantitySummary[]
  rows: InspectionRow[]
  notice: string
  majorCategoryOptions?: string[]
}

const props = defineProps<{ file: File | null; modelValue: string[]; columnSelections?: TenderColumnSelection[]; quantityReview?: boolean }>()
const emit = defineEmits<{
  'update:modelValue': [value: string[]]
  'update:ready': [value: boolean]
  'update:columnSelections': [value: TenderColumnSelection[]]
}>()

const manual = ref<TenderColumnSelection[]>([])
const confirmed = ref<Record<string, TenderRowClassification & { sheetName: string }>>({})
function rowKey(row: InspectionRow) { return JSON.stringify([row.sheetName, row.rowNumber]) }
function emptyColumns(sheetName: string): TenderColumnSelection {
  return {sheetName,headerRow:0,nameColumn:0,unitColumn:0,quantityColumn:0,priceColumn:0,amountColumn:0,codeColumn:0,specColumn:0,majorColumn:0,noteColumn:0}
}
function selectedSettings(): TenderColumnSelection[] {
  return props.modelValue.flatMap(sheetName => {
    const columns = manual.value.find(x=>x.sheetName===sheetName)
    const rows = Object.values(confirmed.value).filter(x=>x.sheetName===sheetName)
      .map(({rowNumber,rowToken,majorCategory,quantityDecision,detailDecision})=>({rowNumber,rowToken,majorCategory,quantityDecision,detailDecision}))
    if (!columns && !rows.length) return []
    return [{...(columns ?? emptyColumns(sheetName)),rowClassifications:rows}]
  })
}
function publishSettings() { emit('update:columnSelections', selectedSettings()) }
function confirmRow(row: InspectionRow, majorCategory: string) {
  const key = rowKey(row)
  const prior=confirmed.value[key]
  const quantityDecision=(majorCategory || row.effectiveMajorCategory)!=='結構體工程' ? undefined : prior?.quantityDecision
  if (!majorCategory && !quantityDecision && !prior?.detailDecision) delete confirmed.value[key]
  else if (row.rowToken) confirmed.value[key] = {sheetName:row.sheetName,rowNumber:row.rowNumber,rowToken:row.rowToken,majorCategory,quantityDecision,detailDecision:prior?.detailDecision}
  publishSettings()
}
function confirmQuantity(row: InspectionRow, quantityDecision: string) {
  const key=rowKey(row), prior=confirmed.value[key]
  if (!quantityDecision && !prior?.majorCategory && !prior?.detailDecision) delete confirmed.value[key]
  else if(row.rowToken) confirmed.value[key]={sheetName:row.sheetName,rowNumber:row.rowNumber,rowToken:row.rowToken,majorCategory:prior?.majorCategory ?? '',quantityDecision:quantityDecision || undefined,detailDecision:prior?.detailDecision}
  publishSettings()
}
function confirmDetail(row: InspectionRow, detailDecision: string) {
  const key=rowKey(row), prior=confirmed.value[key]
  if (!detailDecision && !prior?.majorCategory && !prior?.quantityDecision) delete confirmed.value[key]
  else if(row.rowToken) confirmed.value[key]={sheetName:row.sheetName,rowNumber:row.rowNumber,rowToken:row.rowToken,
    detailDecision:detailDecision || undefined,majorCategory:detailDecision==='Exclude'?'':prior?.majorCategory ?? '',
    quantityDecision:detailDecision==='Exclude'?undefined:prior?.quantityDecision}
  publishSettings()
}
function canClassify(row: InspectionRow) {
  return !row.requiresDetailReview || confirmed.value[rowKey(row)]?.detailDecision==='Include'
}
function confirmSuggested() {
  for (const row of inspection.value?.rows ?? []) {
    if (canClassify(row) && row.rowToken && row.suggestedMajorCategory && ['Candidate','Provisional'].includes(row.classificationState ?? '') && !confirmed.value[rowKey(row)]?.majorCategory) {
      confirmed.value[rowKey(row)] = {sheetName:row.sheetName,rowNumber:row.rowNumber,rowToken:row.rowToken,majorCategory:row.suggestedMajorCategory,quantityDecision:row.suggestedMajorCategory==='結構體工程'?confirmed.value[rowKey(row)]?.quantityDecision:undefined,detailDecision:confirmed.value[rowKey(row)]?.detailDecision}
    }
  }
  publishSettings()
}

const fields = [{key:'headerRow',label:'表頭列'},{key:'nameColumn',label:'名稱欄'},{key:'unitColumn',label:'單位欄'},{key:'quantityColumn',label:'數量欄'},{key:'priceColumn',label:'單價欄（選填）'},{key:'amountColumn',label:'複價欄（選填）'},{key:'codeColumn',label:'項次欄'},{key:'specColumn',label:'規格欄'},{key:'majorColumn',label:'工程大項欄'},{key:'noteColumn',label:'備註欄'}] as const
function enableManual(name: string, checked: boolean) {
  manual.value = checked ? [...manual.value, {sheetName:name, headerRow:1,nameColumn:2,unitColumn:3,quantityColumn:4,priceColumn:5,amountColumn:6,codeColumn:1,specColumn:0,majorColumn:0,noteColumn:0}] : manual.value.filter(x=>x.sheetName!==name)
}
watch(manual, () => {
  ++inspectionRequestId; inspection.value = null; inspectionError.value = ''; inspecting.value = false
  confirmed.value = {}
  publishSettings()
}, {deep:true})
const sheets = ref<SheetPreview[]>([])
const loading = ref(false)
const error = ref('')
const inspection = ref<InspectionResult | null>(null)
const inspectionError = ref('')
const inspecting = ref(false)
const filter = ref<'All' | 'Rebar' | 'Concrete' | 'Review'>('All')
let requestId = 0
let inspectionRequestId = 0

const unrecognizedSelected = computed(() =>
  props.modelValue.filter(name => sheets.value.some(sheet => sheet.name === name && sheet.itemCount === 0))
)

function selectRecognized() {
  emit('update:modelValue', sheets.value.filter(sheet => sheet.itemCount > 0).map(sheet => sheet.name))
}

const shownRows = computed(() => {
  const rows = inspection.value?.rows ?? []
  if (filter.value === 'All') return rows
  if (filter.value === 'Review') return rows.filter(row => row.warnings.length > 0)
  return rows.filter(row => row.candidateType === filter.value)
})

watch(() => props.file, async (file) => {
  const id = ++requestId
  ++inspectionRequestId
  manual.value = []
  confirmed.value = {}
  emit('update:columnSelections', [])
  sheets.value = []
  inspection.value = null
  inspectionError.value = ''
  error.value = ''
  loading.value = false
  inspecting.value = false
  emit('update:modelValue', [])
  emit('update:ready', false)
  if (!file) return

  loading.value = true
  try {
    const data = new FormData()
    data.append('excelFile', file)
    const result = await apiForm<PreviewResult>('/tender-import/preview', data)
    if (id !== requestId) return
    sheets.value = result.sheets
    // 多工作表不自動選取；單工作表仍須確認來源。
    if (result.sheets.length === 1 && result.sheets[0].itemCount > 0)
      emit('update:modelValue', [result.sheets[0].name])
    emit('update:ready', true)
  } catch (caught) {
    if (id === requestId)
      error.value = caught instanceof Error ? caught.message : '無法預覽 Excel 工作表'
  } finally {
    if (id === requestId) loading.value = false
  }
}, { immediate: true })

watch(() => props.modelValue.join('\u001f'), () => {
  ++inspectionRequestId
  manual.value = manual.value.filter(x=>props.modelValue.includes(x.sheetName))
  confirmed.value = {}
  publishSettings()
  inspecting.value = false
  inspection.value = null
  inspectionError.value = ''
  filter.value = 'All'
})

function toggle(name: string, checked: boolean) {
  const current = props.modelValue
  emit('update:modelValue', checked ? [...current, name] : current.filter(x => x !== name))
}

async function inspectSelected() {
  if (!props.file || !props.modelValue.length) return
  const id = ++inspectionRequestId
  const originalFile = props.file
  const selected = [...props.modelValue]
  inspecting.value = true
  inspectionError.value = ''
  inspection.value = null
  try {
    const data = new FormData()
    data.append('excelFile', originalFile)
    data.append('includedSheetNames', JSON.stringify(selected))
    data.append('columnSelections', JSON.stringify(selectedSettings()))
    const result = await apiForm<InspectionResult>('/tender-import/inspect', data)
    if (id !== inspectionRequestId || originalFile !== props.file) return
    inspection.value = result
    filter.value = 'All'
  } catch (caught) {
    if (id === inspectionRequestId)
      inspectionError.value = caught instanceof Error ? caught.message : '無法檢查候選明細'
  } finally {
    if (id === inspectionRequestId) inspecting.value = false
  }
}

function number(value: number | null | undefined) {
  if (value === null || value === undefined) return '—'
  return new Intl.NumberFormat('zh-TW', { maximumFractionDigits: 3 }).format(value)
}

function chargeLabel(value?: string) {
  return ({material:'純材料候選',labor:'純工資候選',bundle:'工料合列候選',unknown:'工料待確認'} as Record<string,string>)[value ?? ''] ?? '尚未判斷'
}
function chargeReasonLabel(value?: string) {
  return ({
    contract_change_review:'有契約變更或前後版本文字',
    qualifier_or_uncertain:'有例外或不確定說明',
    other_charge:'其他費用線索，須核對',
    other_or_mixed_charge_review:'其他費用或混合工項',
    multi_charge_negation_review:'同時提及多項否定範圍',
    complex_negation_review:'複合否定，須核對完整文字',
    unhandled_negation_review:'否定或另計範圍不明',
    supplier_scope_unconfirmed:'供料責任尚未確認',
    labor_with_material_evidence:'工資與含料證據矛盾',
    conflicting_charge_evidence:'工料證據互相矛盾',
    labor_charge_evidence:'工資或不含料文字',
    material_charge_evidence:'材料費或工資另計文字',
    bundle_charge_evidence:'工料合列或供料施工文字',
    weak_material_name:'僅有材料名稱線索',
    insufficient_charge_evidence:'文字不足以判斷工料範圍'
  } as Record<string,string>)[value ?? ''] ?? '請核對名稱、規格及備註'
}
function typeName(type: CandidateType) {
  if (type === 'Rebar') return '鋼筋候選'
  if (type === 'Concrete') return '混凝土候選'
  if (type === 'Excluded') return '輔助項排除'
  return '其他工項'
}
</script>

<template>
  <section v-if="file" class="workbook-review mt-3 p-3 border rounded bg-light">
    <div class="fw-bold mb-2">上傳前檢查：選擇真正的工程明細工作表</div>
    <p class="small text-muted mb-2">
      只會匯入勾選的工作表。總表、說明、廠商詢價與比價資料不可直接當成決標工程明細。
      工作表候選筆數不代表數量、價格都正確；可先檢查每筆明細與鋼筋／混凝土候選用量，不必先建立建案。
    </p>
    <div v-if="loading" class="text-muted small">正在預覽工作表，請稍候...</div>
    <TenderImportError :message="error" />
    <div v-if="!loading && !error && sheets.length" class="d-grid gap-2">
      <div class="d-flex align-items-center gap-2 flex-wrap">
        <button type="button" class="btn btn-sm btn-outline-primary"
          :disabled="!sheets.some(sheet => sheet.itemCount > 0)"
          @click="selectRecognized">
          勾選已辨識明細（選填）
        </button>
        <span class="small text-muted">
          0 筆表示解析器未辨識出有效明細，不代表工作表一定為空。可手動勾選並進行唯讀檢查。
        </span>
      </div>
      <label v-for="sheet in sheets" :key="sheet.name"
        class="d-flex align-items-start gap-2 border rounded p-2 bg-white"
        style="min-width: 0;"
        :class="{ 'border-warning': sheet.itemCount === 0 }">
        <input type="checkbox" class="form-check-input mt-1" :checked="modelValue.includes(sheet.name)"
          @change="toggle(sheet.name, ($event.target as HTMLInputElement).checked)" />
        <span class="flex-grow-1" style="min-width: 0; overflow-wrap: anywhere; white-space: normal;">
          <span class="fw-semibold">{{ sheet.name }}</span>
          <span class="small text-muted ms-2">候選明細 {{ sheet.itemCount }} 筆</span>
          <span v-if="sheet.itemCount === 0" class="badge bg-warning text-dark ms-2">未辨識，可人工選取</span>
          <span class="small d-block text-muted">{{ sheet.reason }}</span>
          <span v-if="sheet.reason.includes('量價欄非有效數字或公式缺少數值結果')" class="small d-block text-warning-emphasis">請核對公式結果並另存副本後重新選檔；不要略過必要的正式明細。</span>
          <span v-if="sheet.sampleItems.length" class="small d-block text-muted">
            範例：{{ sheet.sampleItems.join('、') }}
          </span>
        </span>
      </label>
      <div class="small fw-semibold" :class="modelValue.length ? 'text-success' : 'text-danger'">
        已選 {{ modelValue.length }} 張工作表。
        {{ modelValue.length ? '請確認全數屬於同一工程及相同階段的正式明細。' : '請至少勾選一張真正的工程明細工作表。' }}
      </div>
      <div v-if="unrecognizedSelected.length" class="alert alert-warning py-2 mb-0">
        已選取 {{ unrecognizedSelected.length }} 張目前辨識為 0 筆的工作表：
        {{ unrecognizedSelected.join('、') }}。建議先按「檢查選取工作表的全部候選明細」。
        若仍是 0 筆，請核對表頭與量價欄位；選取工作表不受候選筆數限制。
      </div>
      <details v-if="modelValue.length" class="border rounded p-2 bg-white">
        <summary>必要時人工指定欄位</summary>
        <p class="small text-muted mt-2">先開啟原始 Excel 確認表頭列與欄位位置。A=1、B=2、C=3；選填欄位不使用填 0。以下起始值只是編輯預設，不代表已辨識結果。指定後請先檢查明細。</p>
        <div v-for="name in modelValue" :key="name" class="border-bottom py-2">
          <label><input type="checkbox" :checked="manual.some(m=>m.sheetName===name)" @change="enableManual(name, ($event.target as HTMLInputElement).checked)" /> {{name}}：人工指定</label>
          <div v-for="m in manual.filter(x=>x.sheetName===name)" :key="m.sheetName" class="row g-2 mt-1">
            <label v-for="field in fields" :key="field.key" class="col-6 col-md-4 small">{{field.label}}
              <input class="form-control form-control-sm" type="number" min="0" step="1" v-model.number="m[field.key]" />
            </label>
          </div>
        </div>
      </details>
      <div class="d-flex gap-2 align-items-center flex-wrap mt-2">
        <button type="button" class="btn btn-sm btn-outline-primary"
          :disabled="!modelValue.length || inspecting" @click="inspectSelected">
          {{ inspecting ? '檢查中...' : '檢查選取工作表的全部候選明細' }}
        </button>
        <span class="small text-muted">唯讀檢查，不建立案件、不回寫歷史，也不需填寫建案基本資料。</span>
      </div>
      <TenderImportError :message="inspectionError" />
      <div v-if="inspection" class="mt-2 bg-white rounded border p-3 workbook-inspection">
        <h6 class="fw-bold mb-2">候選量價明細與數量預檢</h6>
        <div v-if="inspection.rows.some(r=>r.requiresDetailReview)" class="alert alert-warning py-2 small">
          明細／摘要仍待確認 {{ inspection.rows.filter(r=>r.requiresDetailReview && !confirmed[rowKey(r)]?.detailDecision).length }} 筆。
          請核對原始標單，逐列確認是否為獨立工程明細；未確認時不能匯入。選擇後可重新檢查以更新候選合計。
        </div>
        <p class="small text-warning-emphasis mb-3">{{ inspection.notice }}</p>
        <div class="row g-2 mb-3">
          <div v-for="summary in inspection.quantitySummaries" :key="summary.candidateType" class="col-md-6">
            <div class="border rounded p-2 h-100">
              <div class="small text-muted">{{ summary.label }}候選合計（未審核）</div>
              <div class="fw-bold fs-5">{{ number(summary.candidateQuantity) }} {{ summary.unit }}</div>
              <div class="small text-muted">
                候選 {{ summary.candidateRowCount }} 筆，成功換算 {{ summary.convertedRowCount }} 筆；
                其中 {{ summary.reviewRowCount }} 筆有警示
              </div>
            </div>
          </div>
        </div>
        <div class="small text-muted mb-2">
          共 {{ inspection.totalRows }} 筆候選明細，{{ inspection.warningRows }} 筆有注意事項。
          可選擇鋼筋、混凝土或需檢視列，逐筆核對 Excel 來源。
        </div>
        <div class="d-flex gap-2 flex-wrap mb-2">
          <button v-for="choice in [
            { key: 'All', name: '全部' }, { key: 'Rebar', name: '鋼筋' },
            { key: 'Concrete', name: '混凝土' }, { key: 'Review', name: '需要檢視' }
          ]" :key="choice.key" type="button" class="btn btn-sm"
            :class="filter === choice.key ? 'btn-primary' : 'btn-outline-secondary'"
            @click="filter = choice.key as 'All' | 'Rebar' | 'Concrete' | 'Review'">
            {{ choice.name }}
          </button>
        </div>
        <div v-if="inspection.majorCategoryOptions?.length" class="border rounded p-2 mb-2">
          <strong>標準工項及工程大項確認</strong>
          <p class="small text-muted mb-2">系統依工項及規格提出分類建議，施工範圍不足者為暫定；原始分類保留。請核對後逐列選擇，或確認本次所有有建議且尚未確認的明細。歧義及無建議列不會自動改類；純工項仍可計價。已確認 {{ Object.values(confirmed).filter(x=>x.majorCategory).length }} 筆工程大項。<span v-if="props.quantityReview">材料量確認 {{ Object.values(confirmed).filter(x=>x.quantityDecision).length }} 筆；原始數量與價格不變。</span></p>
          <button type="button" class="btn btn-sm btn-outline-primary" @click="confirmSuggested"
            :disabled="!inspection.rows.some(r=>canClassify(r) && r.rowToken && r.suggestedMajorCategory && ['Candidate','Provisional'].includes(r.classificationState ?? '') && !confirmed[rowKey(r)]?.majorCategory)">確認全部未確認的分類建議</button>
        </div>
        <p class="small text-muted mb-1">表格可左右捲動，最右欄為注意事項；可使用下方水平捲軸查看完整內容。</p>
        <div class="table-responsive inspection-scroll" tabindex="0" aria-label="候選明細表，可左右及上下捲動">
          <table class="table table-sm table-striped table-bordered align-middle small" style="min-width: 1740px; table-layout: auto; margin-bottom: 0;">
            <thead class="table-light" style="position: sticky; top: 0; z-index: 1;">
              <tr>
                <th>來源</th><th>工項／規格</th><th>目前工程大項</th><th>標準工項／工程大項確認</th><th>辨識</th>
                <th class="text-end">原始數量</th><th>單位</th>
                <th class="text-end">單價</th><th class="text-end">複價</th>
                <th class="text-end">候選標準量</th><th>注意事項</th>
              </tr>
            </thead>
            <tbody>
              <tr v-for="row in shownRows" :key="row.sheetName + ':' + row.rowNumber">
                <td class="text-nowrap">{{ row.sheetName }} 第 {{ row.rowNumber }} 列</td>
                <td style="min-width: 320px; max-width: 480px; white-space: normal; overflow-wrap: anywhere;">{{ row.itemName }}<div v-if="row.spec" class="text-muted">{{ row.spec }}</div><div v-if="row.explicitNote" class="small text-muted">備註 {{ row.explicitNote }}</div></td>
                <td class="text-nowrap">{{ confirmed[rowKey(row)]?.majorCategory ?? row.effectiveMajorCategory ?? '未辨識' }}</td>
                <td style="min-width: 220px">
                  <div>{{ row.standardWorkName ?? '尚無標準工項建議' }}</div>
                  <div class="small text-muted">{{ row.suggestedMajorCategory ?? '待確認' }}{{ row.classificationState === 'Provisional' ? '（暫定）' : row.classificationState === 'Review' ? '（需核對）' : '' }}</div>
                  <select v-if="canClassify(row) && row.rowToken && inspection.majorCategoryOptions?.length" class="form-select form-select-sm mt-1"
                    :aria-label="'確認 ' + row.sheetName + ' 第 ' + row.rowNumber + ' 列工程大項'"
                    :value="confirmed[rowKey(row)]?.majorCategory ?? ''"
                    @change="confirmRow(row, ($event.target as HTMLSelectElement).value)">
                    <option value="">沿用原分類（未人工確認）</option>
                    <option v-for="category in inspection.majorCategoryOptions" :key="category" :value="category">{{ category }}</option>
                  </select>
                </td>
                <td style="min-width: 190px">
                  {{ typeName(row.candidateType) }}
                  <div v-if="row.chargeCandidate" class="small text-muted mt-1"><strong>{{ chargeLabel(row.chargeCandidate) }}</strong><div>{{ chargeReasonLabel(row.chargeReason) }}</div><div>僅供工料核對，不改材料量或價格</div></div>
                  <div v-if="row.requiresDetailReview" class="mt-1">
                    <label class="small fw-bold text-warning-emphasis">明細／摘要必須確認</label>
                    <select class="form-select form-select-sm" :aria-label="'確認 '+row.sheetName+' 第 '+row.rowNumber+' 列明細或摘要'"
                      :value="confirmed[rowKey(row)]?.detailDecision ?? ''" @change="confirmDetail(row, ($event.target as HTMLSelectElement).value)">
                      <option value="">待確認</option>
                      <option value="Include">確為獨立工程明細</option>
                      <option value="Exclude">摘要或重複列，不匯入</option>
                    </select>
                  </div>
                  <select v-if="canClassify(row) && props.quantityReview && row.rowToken && row.quantityReviewOptions?.length && (confirmed[rowKey(row)]?.majorCategory || row.effectiveMajorCategory)==='結構體工程'"
                    class="form-select form-select-sm mt-1" :aria-label="'確認 ' + row.sheetName + ' 第 ' + row.rowNumber + ' 列材料量'"
                    :value="confirmed[rowKey(row)]?.quantityDecision ?? ''" @change="confirmQuantity(row, ($event.target as HTMLSelectElement).value)">
                    <option value="">沿用自動辨識</option>
                    <option v-for="choice in row.quantityReviewOptions" :key="choice" :value="choice">{{ choice==='Exclude'?'不納入材料量（保留價格）':choice==='Rebar'?'確認為鋼筋材料量':'確認為混凝土材料量' }}</option>
                  </select>
                </td>
                <td class="text-end">{{ number(row.qty) }}</td>
                <td>{{ row.unit || '—' }}</td>
                <td class="text-end">{{ number(row.unitPrice) }}</td>
                <td class="text-end">{{ number(row.amount) }}</td>
                <td class="text-end text-nowrap">
                  {{ number(row.standardQuantity) }} {{ row.standardQuantity === null ? '' : row.standardUnit }}
                </td>
                <td style="min-width: 270px; max-width: 420px; white-space: normal; overflow-wrap: anywhere;">
                  <span v-if="!row.warnings.length" class="text-muted">—</span>
                  <div v-for="warning in row.warnings" :key="warning" class="text-warning-emphasis">{{ warning }}</div>
                </td>
              </tr>
              <tr v-if="!shownRows.length">
                <td colspan="11" class="text-center text-muted">此篩選條件沒有候選明細</td>
              </tr>
            </tbody>
          </table>
        </div>
        <p class="small text-muted mt-2 mb-0">
          未被歸類為鋼筋／混凝土的工項仍會顯示，但不加入候選用量。疑似續接器、加工或澆置等輔助項目不自動計重；
          同工項重複、工程大項及單位問題仍須人工確認。這不是 P15/P50/P85 異常判定。
        </p>
      </div>
    </div>
  </section>
</template>

<style scoped>
.workbook-inspection { min-width: 0; max-width: 100%; box-sizing: border-box; }
.inspection-scroll { display: block; width: 100%; max-width: 100%; min-width: 0; max-height: 480px; overflow: auto; overscroll-behavior: contain; scrollbar-gutter: auto; }
.inspection-scroll table { width: max-content; max-width: none; }
.inspection-scroll th:last-child, .inspection-scroll td:last-child { min-width: 270px; white-space: normal; overflow-wrap: anywhere; }
</style>
