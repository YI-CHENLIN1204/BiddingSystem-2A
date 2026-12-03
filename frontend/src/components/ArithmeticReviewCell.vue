<script setup lang="ts">
import { computed } from 'vue'
import { arithmeticStatus, type ArithmeticReview } from '../types/arithmeticReview'

const props = defineProps<{ review?: ArithmeticReview | null }>()
const status = computed(() => arithmeticStatus(props.review))
const reasons: Record<string, string> = {
  MissingEvidence: '缺少原始公式證據',
  UnsupportedSource: '來源僅有數值，無法核對原始公式',
  ValuesChangedSinceImport: '量價已異於匯入快照，請重新確認',
  UnconfirmedScope: '計價口徑或數值不適用',
  UnconfirmedFormula: '沒有可確認的同列乘法或 ROUND 公式',
  UnconfirmedAddress: '無法確認公式引用位置',
  UnsupportedMagnitude: '數值超出檢查適用範圍',
  RoundingBoundaryUncertain: '四捨五入精度不確定',
  InvalidEvidence: '來源證據無法解析',
  IgnoredRow: '此列已忽略',
}
const reason = computed(() => reasons[props.review?.reason ?? ''] ?? '未提供可用的算術複核結果')
function fmt(value?: number | null) {
  return value == null || !Number.isFinite(value) ? '—' : value.toLocaleString('zh-TW', { maximumFractionDigits: 10 })
}
</script>
<template>
  <div class="arithmetic-review small" :data-arithmetic-status="status">
    <template v-if="status === 'NeedsReview'">
      <strong class="text-warning-emphasis">算術待複核</strong>
      <div>公式預期：{{ fmt(review?.expectedAmount) }}；差額：{{ fmt(review?.difference) }}</div>
      <div class="text-muted">差額＝標單金額－公式預期；不代表已確認錯誤。</div>
    </template>
    <template v-else-if="status === 'Consistent'">
      <span>算術一致</span>
      <div class="text-muted">僅代表公式計算吻合</div>
    </template>
    <template v-else>
      <span class="text-muted">未評估</span>
      <div class="text-muted">{{ reason }}</div>
    </template>
  </div>
</template>
<style scoped>
.arithmetic-review { min-width: 9rem; white-space: normal; line-height: 1.45; }
</style>
