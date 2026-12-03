<script setup lang="ts">
import type { ProjectForm, SystemOptions } from '../types'

withDefaults(defineProps<{
  modelValue: ProjectForm
  options: SystemOptions
  includeName?: boolean
  nameLabel?: string
  namePlaceholder?: string
  areaLabel?: string
  siteAreaLabel?: string
  floorLabel?: string
  basementFloorLabel?: string
  validate?: boolean
  historicalDates?: boolean
  estimationDates?: boolean
}>(), {
  validate: true,
})

defineEmits<{ 'update:modelValue': [value: ProjectForm] }>()
</script>

<template>
  <div class="form-grid">
    <label v-if="includeName" class="field span-2">
      <span>{{ nameLabel ?? '建案名稱' }}</span>
      <input
        :value="modelValue.projectName"
        :placeholder="namePlaceholder"
        :required="validate"
        @input="$emit('update:modelValue', { ...modelValue, projectName: ($event.target as HTMLInputElement).value })"
      />
    </label>
    <label class="field">
      <span>建案類型</span>
      <select
        :value="modelValue.projectType"
        :required="validate"
        @change="$emit('update:modelValue', { ...modelValue, projectType: ($event.target as HTMLSelectElement).value })"
      >
        <option value="">請選擇</option>
        <option v-for="item in options.projectTypes" :key="item" :value="item">{{ item }}</option>
      </select>
    </label>
    <label class="field">
      <span>結構類型</span>
      <select
        :value="modelValue.structureType"
        :required="validate"
        @change="$emit('update:modelValue', { ...modelValue, structureType: ($event.target as HTMLSelectElement).value })"
      >
        <option value="">請選擇</option>
        <option v-for="item in options.structureTypes" :key="item" :value="item">{{ item }}</option>
      </select>
    </label>
    <label class="field">
      <span>縣市</span>
      <select
        :value="modelValue.city"
        :required="validate"
        @change="$emit('update:modelValue', { ...modelValue, city: ($event.target as HTMLSelectElement).value })"
      >
        <option value="">請選擇</option>
        <option v-for="item in options.cities" :key="item" :value="item">{{ item }}</option>
      </select>
    </label>
    <label class="field">
      <span>{{ areaLabel ?? '總樓地板面積' }}</span>
      <input
        type="number"
        :min="validate ? 0.01 : undefined"
        step="0.01"
        :value="modelValue.totalFloorArea ?? ''"
        :required="validate"
        @input="$emit('update:modelValue', { ...modelValue, totalFloorArea: Number(($event.target as HTMLInputElement).value) || null })"
      />
    </label>
    <label class="field">
      <span>{{ siteAreaLabel ?? '基地面積' }}</span>
      <input
        type="number"
        :min="validate ? 0.01 : undefined"
        step="0.01"
        :value="modelValue.siteArea ?? ''"
        :required="validate"
        @input="$emit('update:modelValue', { ...modelValue, siteArea: Number(($event.target as HTMLInputElement).value) || null })"
      />
    </label>
    <label class="field">
      <span>{{ floorLabel ?? '地上樓層' }}</span>
      <input
        type="number"
        :min="validate ? 1 : undefined"
        :value="modelValue.floorCount ?? ''"
        :required="validate"
        @input="$emit('update:modelValue', { ...modelValue, floorCount: Number(($event.target as HTMLInputElement).value) || null })"
      />
    </label>
    <label class="field">
      <span>{{ basementFloorLabel ?? '地下樓層' }}</span>
      <input
        type="number"
        :min="validate ? 0 : undefined"
        :value="modelValue.basementFloorCount ?? ''"
        :required="validate"
        @input="$emit('update:modelValue', { ...modelValue, basementFloorCount: ($event.target as HTMLInputElement).value === '' ? null : Number(($event.target as HTMLInputElement).value) })"
      />
    </label>
    <label v-if="!estimationDates" class="field">
      <span>{{ historicalDates ? '開工年月（選填）' : '建案年月（基本資料）' }}</span>
      <input
        type="month"
        :value="modelValue.projectMonth"
        :required="validate && !historicalDates"
        @input="$emit('update:modelValue', { ...modelValue, projectMonth: ($event.target as HTMLInputElement).value })"
      />
    </label>
    <label v-if="estimationDates" class="field">
      <span>估算基準日</span>
      <input type="date" :value="modelValue.estimationDate ?? ''" :required="validate"
        @input="$emit('update:modelValue', { ...modelValue, estimationDate: ($event.target as HTMLInputElement).value })" />
      <small class="text-muted">今日採已核定最終標單；過往日期僅參考當時已結案且已核定的標單。</small>
    </label>
    <label v-if="historicalDates" class="field">
      <span>結案日期（依最終標單確認）</span>
      <input type="date" :value="modelValue.closeDate ?? ''"
        @input="$emit('update:modelValue', { ...modelValue, closeDate: ($event.target as HTMLInputElement).value })" />
      <small class="text-muted">日期未知請留白，不以開工日或匯入日代替。</small>
    </label>
  </div>
</template>
