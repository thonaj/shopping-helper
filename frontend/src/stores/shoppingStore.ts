import { defineStore } from 'pinia'
import { ref, computed } from 'vue'
import { api } from '../services/api'
import type { Store, Category, ProductSearchResult, OptimizedResult, ScrapeStatus } from '../types'

export const useShoppingStore = defineStore('shopping', () => {
  // State
  const stores = ref<Store[]>([])
  const categories = ref<Category[]>([])
  const selectedStoreIds = ref<number[]>([])
  const items = ref<string[]>([])
  const newItemInput = ref('')
  const results = ref<OptimizedResult | null>(null)
  const loading = ref(false)
  const error = ref<string | null>(null)

  // Clarification modal state
  const showClarification = ref(false)
  const clarificationSearchTerm = ref('')
  const clarificationResults = ref<ProductSearchResult[]>([])
  const clarificationLoading = ref(false)

  // Scraper state
  const scrapeStatus = ref<ScrapeStatus | null>(null)
  const scrapeLoading = ref(false)

  // Computed
  const hasSelectedStores = computed(() => selectedStoreIds.value.length > 0)
  const hasItems = computed(() => items.value.length > 0)
  const canOptimize = computed(() => hasSelectedStores.value && hasItems.value)

  // Actions
  async function fetchStores() {
    try {
      error.value = null
      stores.value = await api.getStores()
    } catch (e: any) {
      error.value = 'Failed to load stores. Is the backend running?'
      console.error(e)
    }
  }

  async function fetchCategories() {
    try {
      categories.value = await api.getCategories()
    } catch (e: any) {
      console.error('Failed to load categories', e)
    }
  }

  function toggleStore(storeId: number) {
    const idx = selectedStoreIds.value.indexOf(storeId)
    if (idx === -1) {
      selectedStoreIds.value.push(storeId)
    } else {
      selectedStoreIds.value.splice(idx, 1)
    }
  }

  async function addItem() {
    const trimmed = newItemInput.value.trim()
    if (!trimmed || items.value.includes(trimmed)) return

    // Search for matching products
    clarificationLoading.value = true
    try {
      const results = await api.searchProducts(trimmed)
      
      // Determine if clarification is needed:
      // - Multiple categories with results
      // - Or more than 3 results total
      // - Or the top result has a low score (< 60)
      const categories = new Set(results.map(r => r.categoryName))
      const needsClarification = results.length > 3 || categories.size > 1 || (results.length > 0 && results[0].score < 60)

      if (needsClarification && results.length > 0) {
        // Show clarification modal
        clarificationSearchTerm.value = trimmed
        clarificationResults.value = results
        showClarification.value = true
      } else if (results.length === 1 && results[0].score >= 60) {
        // Single clear match - auto-select it
        items.value.push(results[0].name)
        newItemInput.value = ''
      } else {
        // No good matches or no results - add as-is
        items.value.push(trimmed)
        newItemInput.value = ''
      }
    } catch (e: any) {
      // If search fails, just add the item as-is
      console.error('Search failed, adding item as-is:', e)
      items.value.push(trimmed)
      newItemInput.value = ''
    } finally {
      clarificationLoading.value = false
    }
  }

  function selectClarifiedItem(productName: string) {
    items.value.push(productName)
    newItemInput.value = ''
    showClarification.value = false
    clarificationResults.value = []
    clarificationSearchTerm.value = ''
  }

  function cancelClarification() {
    showClarification.value = false
    clarificationResults.value = []
    clarificationSearchTerm.value = ''
  }

  function removeItem(index: number) {
    items.value.splice(index, 1)
  }

  async function optimize() {
    if (!canOptimize.value) return

    loading.value = true
    error.value = null

    try {
      results.value = await api.optimize({
        storeIds: selectedStoreIds.value,
        items: items.value
      })
    } catch (e: any) {
      error.value = 'Failed to optimize. Please try again.'
      console.error(e)
    } finally {
      loading.value = false
    }
  }

  async function startScrape(storeIds: number[], categoryIds: number[]) {
    scrapeLoading.value = true
    try {
      scrapeStatus.value = await api.startScrape({
        storeIds,
        categoryIds,
        mode: 'incremental'
      })
    } catch (e: any) {
      error.value = 'Failed to start scraping.'
      console.error(e)
    } finally {
      scrapeLoading.value = false
    }
  }

  async function refreshScrapeStatus() {
    try {
      scrapeStatus.value = await api.getScrapeStatus()
    } catch (e: any) {
      console.error('Failed to get scrape status', e)
    }
  }

  function reset() {
    results.value = null
    error.value = null
  }

  return {
    // State
    stores,
    categories,
    selectedStoreIds,
    items,
    newItemInput,
    results,
    loading,
    error,
    showClarification,
    clarificationSearchTerm,
    clarificationResults,
    clarificationLoading,
    scrapeStatus,
    scrapeLoading,
    // Computed
    hasSelectedStores,
    hasItems,
    canOptimize,
    // Actions
    fetchStores,
    fetchCategories,
    toggleStore,
    addItem,
    selectClarifiedItem,
    cancelClarification,
    removeItem,
    optimize,
    startScrape,
    refreshScrapeStatus,
    reset
  }
})
