<script setup lang="ts">
import { ref } from 'vue'
import { useShoppingStore } from '../stores/shoppingStore'

const store = useShoppingStore()
const showPanel = ref(false)

async function handleScrape() {
  // Only Walmart (id: 1) has a scraper implemented
  const walmartStore = store.stores.find(s => s.name === 'Walmart')
  if (!walmartStore) {
    store.error = 'Walmart store not found. Cannot scrape.'
    return
  }
  const storeIds = [walmartStore.id]
  const categoryIds = store.categories
    .filter(c => c.isEnabled)
    .map(c => c.id)

  await store.startScrape(storeIds, categoryIds)

  // Poll for status updates
  const interval = setInterval(async () => {
    await store.refreshScrapeStatus()
    if (store.scrapeStatus && !store.scrapeStatus.isRunning) {
      clearInterval(interval)
      await store.fetchStores()
    }
  }, 2000)
}
</script>

<template>
  <div class="relative">
    <!-- Toggle Button -->
    <button
      @click="showPanel = !showPanel"
      class="flex items-center gap-2 px-4 py-2 text-sm font-medium text-gray-700 bg-gray-100 rounded-lg hover:bg-gray-200 transition-colors"
    >
      <svg class="w-4 h-4" fill="none" stroke="currentColor" viewBox="0 0 24 24">
        <path stroke-linecap="round" stroke-linejoin="round" stroke-width="2"
          d="M4 4v5h.582m15.356 2A8.001 8.001 0 004.582 9m0 0H9m11 11v-5h-.581m0 0a8.003 8.003 0 01-15.357-2m15.357 2H15" />
      </svg>
      Scrape Data
    </button>

    <!-- Panel -->
    <div v-if="showPanel"
      class="absolute right-0 top-full mt-2 w-80 bg-white rounded-xl shadow-lg border border-gray-200 p-5 z-50">
      <h3 class="text-sm font-semibold text-gray-900 mb-3">Live Data Scraper</h3>

      <p class="text-xs text-gray-500 mb-4">
        Scrape product prices from store websites. This will search for items across
        {{ store.categories.filter(c => c.isEnabled).length }} enabled categories.
      </p>

      <!-- Status -->
      <div v-if="store.scrapeStatus" class="mb-4 space-y-2">
        <div class="flex items-center gap-2 text-sm">
          <div :class="[
            'w-2 h-2 rounded-full',
            store.scrapeStatus.isRunning ? 'bg-green-500 animate-pulse' : 'bg-gray-400'
          ]"></div>
          <span class="text-gray-600">
            {{ store.scrapeStatus.isRunning ? 'Scraping in progress...' : 'Idle' }}
          </span>
        </div>

        <div v-if="store.scrapeStatus.totalProductsFound > 0" class="text-xs text-gray-500">
          Total products found: {{ store.scrapeStatus.totalProductsFound }}
        </div>

        <div v-for="status in store.scrapeStatus.storeStatuses" :key="status.storeId"
          class="text-xs flex items-center justify-between py-1">
          <span>{{ status.storeName }}</span>
          <span :class="status.error ? 'text-red-500' : 'text-green-600'">
            {{ status.error ? 'Error' : `${status.productsFound} products` }}
          </span>
        </div>
      </div>

      <!-- Scrape Button -->
      <button
        @click="handleScrape"
        :disabled="store.scrapeLoading || (store.scrapeStatus?.isRunning ?? false)"
        class="w-full py-2 bg-indigo-600 text-white text-sm font-medium rounded-lg hover:bg-indigo-700 disabled:opacity-50 disabled:cursor-not-allowed transition-colors"
      >
        {{ store.scrapeLoading ? 'Starting...' : (store.scrapeStatus?.isRunning ? 'Running...' : 'Start Scrape') }}
      </button>

      <p class="text-xs text-gray-400 mt-3">
        Note: Web scraping may be blocked by some stores. This feature works best with stores that have simple HTML search results.
      </p>
    </div>
  </div>
</template>
