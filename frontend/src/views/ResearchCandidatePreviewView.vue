<script setup lang="ts">
import { computed, ref } from 'vue'
interface CandidateRow {
  source: { sheet: string; row: number; name: string; spec: string; note: string; unit: string; quantity: number | null; majorCategory: string }
  families: string[]; candidateMaterialId: number | null; previewQuantity: number | null; quantityUnit: string | null
  identityState: string; reason: string; canPublish: boolean
}
const token = ref('')
const projectType = ref('住宅')
const file = ref<File | null>(null)
const sheets = ref<string[]>([])
const selected = ref<string[]>([])
const rows = ref<CandidateRow[]>([])
const busy = ref(false)
const error = ref('')
const done = ref(false)
const page = ref(1)
const onlyPending = ref(false)
const filtered = computed(() => onlyPending.value ? rows.value.filter(r => r.identityState !== 'SINGLE_FAMILY_REVIEW' || r.candidateMaterialId == null) : rows.value)
const visible = computed(() => filtered.value.slice((page.value - 1) * 50, page.value * 50))
const pages = computed(() => Math.max(1, Math.ceil(filtered.value.length / 50)))
function choose(e: Event) {
  file.value = (e.target as HTMLInputElement).files?.[0] ?? null
  sheets.value = []; selected.value = []; clear()
}
function clear() { rows.value = []; done.value = false; error.value = ''; page.value = 1 }
async function send(path: string, form: FormData) {
  const response = await fetch(path, { method: 'POST', headers: { Authorization: 'Bearer ' + token.value }, body: form, cache: 'no-store' })
  if (!response.ok) throw new Error(response.status === 401 ? '測試憑證錯誤' : response.status === 404 ? '候選測試模式未啟用' : '預覽失敗（HTTP ' + response.status + '）')
  return response.json()
}
async function preview(listOnly: boolean) {
  if (!file.value || !/^[a-fA-F0-9]{64}$/.test(token.value) || busy.value) return
  clear(); busy.value = true
  const form = new FormData()
  form.append('excelFile', file.value)
  if (listOnly) { sheets.value = []; selected.value = [] }
  else { form.append('projectType', projectType.value); selected.value.forEach(s => form.append('includedSheetNames', s)) }
  try {
    if (listOnly) sheets.value = (await send('/api/research/candidate-sheets', form)).sheets
    else {
      const result = await send('/api/research/candidate-workbook', form)
      if (result.canPublish !== false || !Array.isArray(result.rows) || result.rows.some((r: CandidateRow) => r.canPublish !== false)) throw new Error('候選結果契約異常')
      rows.value = result.rows; done.value = true
    }
  } catch (e) { error.value = e instanceof Error ? e.message : '預覽失敗' }
  finally { busy.value = false }
}
</script>
<template>
  <section class="container mt-4">
    <h2>決標標單候選辨識預覽</h2>
    <p class="text-muted">隔離測試模式。只使用合成或授權測試資料，不建立建案、不寫入歷史，也不能發布。</p>
    <div class="card p-3 mb-3">
      <label class="form-label">測試憑證（僅本頁記憶體）</label>
      <input v-model="token" type="password" autocomplete="off" class="form-control mb-3" :disabled="busy" @input="clear">
      <label class="form-label">建案類型</label>
      <select v-model="projectType" class="form-select mb-3" :disabled="busy" @change="clear"><option>住宅</option><option>廠房</option></select>
      <label class="form-label">XLSX 標單（最多約 1.8 MB）</label>
      <input type="file" accept=".xlsx" class="form-control mb-3" :disabled="busy" @change="choose">
      <button class="btn btn-outline-primary mb-3" :disabled="busy || !file || !token" @click="preview(true)">讀取工作表</button>
      <div v-for="s in sheets" :key="s" class="form-check">
        <label class="form-check-label"><input v-model="selected" type="checkbox" class="form-check-input" :value="s" :disabled="busy" @change="clear"> {{ s }}</label>
      </div>
      <button class="btn btn-primary mt-3" :disabled="busy || !selected.length || !file || !token" @click="preview(false)">{{ busy ? '處理中…' : '辨識候選（不回寫）' }}</button>
    </div>
    <div v-if="error" class="alert alert-danger">{{ error }}</div>
    <div v-if="done">
      <p>解析 {{ rows.length }} 筆 · 工項族候選 {{ rows.filter(r=>r.families.length).length }} 筆 · 主檔候選 {{ rows.filter(r=>r.candidateMaterialId !== null).length }} 筆 · 數量預覽 {{ rows.filter(r=>r.previewQuantity !== null).length }} 筆</p>
      <label class="form-check-label mb-2"><input v-model="onlyPending" type="checkbox" @change="page=1"> 僅顯示多義／無主檔候選</label>
      <div class="table-responsive"><table class="table table-sm align-middle"><thead><tr><th>來源</th><th>工項／規格</th><th>原始量</th><th>工項族候選</th><th>主檔候選 ID</th><th>待核換算量</th><th>判斷狀態</th></tr></thead>
      <tbody><tr v-for="r in visible" :key="r.source.sheet+':'+r.source.row"><td>{{ r.source.sheet }} #{{ r.source.row }}</td><td>{{ r.source.name }}<div class="small text-muted">{{ r.source.spec }} {{ r.source.note }}</div></td><td>{{ r.source.quantity ?? '—' }} {{ r.source.unit }}</td><td>{{ r.families.join('／') || '待分類' }}</td><td>{{ r.candidateMaterialId ?? '—' }}</td><td>{{ r.previewQuantity ?? '—' }} {{ r.quantityUnit ?? '' }}</td><td>{{ r.reason }}</td></tr></tbody></table></div>
      <button class="btn btn-sm btn-outline-secondary" :disabled="page<=1" @click="page--">上一頁</button> {{ page }} / {{ pages }} <button class="btn btn-sm btn-outline-secondary" :disabled="page>=pages" @click="page++">下一頁</button>
    </div>
  </section>
</template>
