<script setup lang="ts">
import { computed, ref, watch } from 'vue'
import { useRoute } from 'vue-router'

const route = useRoute()
const menuOpen = ref(false)
const sidebarCollapsed = ref(false)
function toggleNavigation() {
  if (window.matchMedia('(max-width: 960px)').matches) menuOpen.value = !menuOpen.value
  else sidebarCollapsed.value = !sidebarCollapsed.value
}
watch(() => route.fullPath, () => { menuOpen.value = false })
const navigation = [
  { heading: '總覽', items: [{ to: '/', label: '系統總覽', icon: 'M3 3h7v7H3z M14 3h7v7h-7z M3 14h7v7H3z M14 14h7v7h-7z' }] },
  { heading: '工程作業', items: [
    { to: '/estimation', label: '工程與材料估算', icon: 'M5 3h14v18H5z M8 7h8 M8 11h2 M14 11h2 M8 15h2 M14 15h2 M8 18h2 M14 18h2' },
    { to: '/analysis-cases', label: '標單異常偵測', icon: 'M11 3a8 8 0 1 0 0 16a8 8 0 0 0 0-16 M17 17l4 4 M8 11l2 2 4-4' },
    { to: '/final-bid', label: '決標回寫', icon: 'M6 3h9l4 4v14H6z M14 3v5h5 M9 14l2 2 5-5' },
  ] },
  { heading: '資料管理', items: [{ to: '/projects', label: '建案管理', icon: 'M3 21h18 M5 21V5h9v16 M14 10h5v11 M8 8h3 M8 12h3 M8 16h3' }] },
  { heading: '系統管理', items: [
    { to: '/settings', label: '參數管理', icon: 'M4 6h16 M4 12h16 M4 18h16 M8 3v6 M16 9v6 M10 15v6' },
    { to: '/audit-logs', label: '操作紀錄', icon: 'M3 12a9 9 0 1 0 3-7 M3 4v5h5 M12 7v5l4 2' },
  ] },
]
const pageTitle = computed(() => String(route.meta.title ?? '系統'))
const sectionTitle = computed(() => navigation.find(group => group.items.some(item => item.to === '/' ? route.path === '/' : route.path === item.to || route.path.startsWith(item.to + '/')))?.heading ?? '總覽')
</script>

<template>
  <div class="app-shell" :class="{ 'sidebar-collapsed': sidebarCollapsed }">
    <aside id="main-navigation" class="sidebar" :class="{ open: menuOpen }">
      <RouterLink to="/" class="sidebar-brand" @click="menuOpen = false">
        <span class="brand-title">崴正營造</span>
        <span class="brand-subtitle">工程估算與標單檢核</span>
      </RouterLink>
      <nav class="sidebar-section" aria-label="主選單">
        <template v-for="group in navigation" :key="group.heading">
          <div class="sidebar-heading">{{ group.heading }}</div>
          <RouterLink v-for="item in group.items" :key="item.to" :to="item.to" class="sidebar-link"
            :class="{ 'section-active': item.to !== '/' && route.path.startsWith(item.to + '/') }" @click="menuOpen = false">
            <svg class="sidebar-icon" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.6" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true"><path :d="item.icon" /></svg>
            <span>{{ item.label }}</span>
          </RouterLink>
        </template>
      </nav>
    </aside>
    <button v-if="menuOpen" class="nav-backdrop" type="button" aria-label="關閉主選單" @click="menuOpen = false"></button>
    <section class="main-wrapper">
      <header class="topbar">
        <button class="topbar-menu" type="button" aria-label="展開或收合主選單" aria-controls="main-navigation" @click="toggleNavigation">
          <svg width="21" height="21" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.8" stroke-linecap="round" aria-hidden="true"><path d="M4 6h16 M4 12h16 M4 18h16"/></svg>
        </button>
        <div class="topbar-location"><span>{{ sectionTitle }}</span><span aria-hidden="true">/</span><strong>{{ pageTitle }}</strong></div>
      </header>
      <div class="main-shell"><main><RouterView /></main></div>
    </section>
  </div>
</template>
