<script setup lang="ts">
defineProps<{ message: string }>()
</script>
<template>
  <div v-if="message" class="alert alert-danger py-2" role="alert" data-testid="tender-import-error">
    <div>{{ message }}</div>
    <div v-if="message.includes('量價欄非有效數字或公式缺少數值結果')" class="small mt-2">
      請依工作表及儲存格位置核對原始標單。若是公式缺少結果，請使用 Excel 開啟原始標單，確認公式與核定量價，重新計算並另存副本，再重新選擇檔案及工作表。
      不要為了通過匯入而將未知金額填成零，或刪除正式明細。系統不會自行補算無法確認的公式結果。
    </div>
  </div>
</template>
