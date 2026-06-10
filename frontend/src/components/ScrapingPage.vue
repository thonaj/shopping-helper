<script setup lang="ts">
import { ref, onMounted, onUnmounted, computed } from 'vue'
import { useShoppingStore } from '../stores/shoppingStore'
import { api } from '../services/api'
import type { ScrapeLogEntry, ScrapeStatus, Product } from '../types'

const store = useShoppingStore()

// State
const logs = ref<ScrapeLogEntry[]>([])
const status = ref<ScrapeStatus | null>(null)
const isScraping = ref(false)
const autoScroll = ref(true)
const logContainer = ref<HTMLElement | null>(null)
const filterLevel = ref<string>('ALL')
const filterStore = ref<string>('ALL')
const productsFound = ref<{ store: string; name: string; price: number }[]>([])
const eventSource = ref<EventSource | null>(null)

// DB Inventory state
const dbProducts = ref<Product[]>([])
const dbLoading = ref(false)
const showInventory = ref(false)
const categoryLookup = ref<Map<number, string>>(new Map())

// Color palette for categories
const categoryPalette = [
  '#6366f1', '#8b5cf6', '#a855f7', '#d946ef',
  '#ec4899', '#f43f5e', '#ef4444', '#f97316',
  '#eab308', '#22c55e', '#14b8a6', '#06b6d4',
  '#3b82f6', '#6366f1', '#8b5cf6', '#a855f7'
]

// Computed - returns array of { category, products } for reliable Vue rendering
const productsByCategory = computed(() => {
  const map = new Map<string, Product[]>()
  for (const p of dbProducts.value) {
    const cat = p.categoryName || categoryLookup.value.get(p.categoryId) || `Category ${p.categoryId}`
    if (!map.has(cat)) map.set(cat, [])
    map.get(cat)!.push(p)
  }
  return Array.from(map.entries()).map(([category, products]) => ({ category, products }))
})

const categoryColors = computed(() => {
  const colors: Record<string, string> = {}
  let i = 0
  for (const item of productsByCategory.value) {
    colors[item.category] = categoryPalette[i % categoryPalette.length]
    i++
  }
  return colors
})

async function loadDbProducts() {
  dbLoading.value = true
  dbProducts.value = []
  try {
    // Fetch categories to build a local lookup map
    const categories = await api.getCategories()
    console.log('CATEGORIES FROM API:', JSON.stringify(categories))
    categoryLookup.value = new Map(categories.map(c => [c.id, c.name]))
    console.log('CATEGORY LOOKUP MAP:', Array.from(categoryLookup.value.entries()))
    
    // Also update the store's categories
    store.categories = categories
    
    // Load ALL products in a single request - the backend returns categoryName with each product
    const allProducts = await api.getProducts()
    console.log(`Loaded ${allProducts.length} products from database`)
    
    // Log first 3 products to see their structure
    if (allProducts.length > 0) {
      console.log('FIRST 3 PRODUCTS:', JSON.stringify(allProducts.slice(0, 3)))
      console.log('FIRST PRODUCT categoryName:', allProducts[0].categoryName)
      console.log('FIRST PRODUCT categoryId:', allProducts[0].categoryId)
      console.log('FIRST PRODUCT has categoryName prop:', 'categoryName' in allProducts[0])
    }
    
    // Check how many products have categoryName vs not
    const withCatName = allProducts.filter(p => p.categoryName).length
    const withoutCatName = allProducts.filter(p => !p.categoryName).length
    console.log(`Products WITH categoryName: ${withCatName}, WITHOUT: ${withoutCatName}`)
    
    // Check unique categoryIds
    const uniqueCatIds = [...new Set(allProducts.map(p => p.categoryId))]
    console.log('UNIQUE categoryIds:', uniqueCatIds.sort((a,b) => a-b))
    
    // Check what categoryLookup returns for each unique categoryId
    for (const id of uniqueCatIds) {
      console.log(`categoryLookup.get(${id}) =`, categoryLookup.value.get(id))
    }
    
    dbProducts.value = allProducts
  } catch (e) {
    console.error('Failed to load DB products', e)
  } finally {
    dbLoading.value = false
  }
}

// Computed
const filteredLogs = computed(() => {
  return logs.value.filter(log => {
    if (filterLevel.value !== 'ALL' && log.level !== filterLevel.value) return false
    if (filterStore.value !== 'ALL' && log.store !== filterStore.value) return false
    return true
  })
})

const uniqueStores = computed(() => {
  const stores = new Set(logs.value.map(l => l.store).filter(s => s && s !== 'SYSTEM'))
  return ['ALL', ...Array.from(stores)]
})

const logLevels = ['ALL', 'INFO', 'SUCCESS', 'WARN', 'ERROR', 'PRODUCT']

const logCounts = computed(() => {
  return {
    total: logs.value.length,
    info: logs.value.filter(l => l.level === 'INFO').length,
    success: logs.value.filter(l => l.level === 'SUCCESS').length,
    warn: logs.value.filter(l => l.level === 'WARN').length,
    error: logs.value.filter(l => l.level === 'ERROR').length,
    product: logs.value.filter(l => l.level === 'PRODUCT').length,
  }
})

// Methods
function getLevelColor(level: string): string {
  switch (level) {
    case 'SUCCESS': return 'text-green-600 bg-green-50'
    case 'WARN': return 'text-yellow-600 bg-yellow-50'
    case 'ERROR': return 'text-red-600 bg-red-50'
    case 'PRODUCT': return 'text-blue-600 bg-blue-50'
    default: return 'text-gray-600 bg-gray-50'
  }
}

function getLevelBadge(level: string): string {
  switch (level) {
    case 'SUCCESS': return 'bg-green-100 text-green-800'
    case 'WARN': return 'bg-yellow-100 text-yellow-800'
    case 'ERROR': return 'bg-red-100 text-red-800'
    case 'PRODUCT': return 'bg-blue-100 text-blue-800'
    default: return 'bg-gray-100 text-gray-800'
  }
}

function formatTime(timestamp: string): string {
  const d = new Date(timestamp)
  return d.toLocaleTimeString()
}

async function startScrape() {
  if (isScraping.value) return
  
  isScraping.value = true
  logs.value = []
  productsFound.value = []
  
  // Get selected stores and categories
  const storeIds = store.stores
    .filter(s => store.selectedStoreIds.length === 0 || store.selectedStoreIds.includes(s.id))
    .map(s => s.id)
  const categoryIds = store.categories
    .filter(c => c.isEnabled)
    .map(c => c.id)

  // Start the scrape
  await store.startScrape(storeIds, categoryIds)
  
  // Connect to SSE for real-time logs
  connectSSE()
  
  // Also poll for logs as fallback
  pollLogs()
}

function connectSSE() {
  if (eventSource.value) {
    eventSource.value.close()
  }
  
  const es = new EventSource('/api/scraper/logs/stream')
  eventSource.value = es
  
  es.onmessage = (event) => {
    try {
      const newLogs: ScrapeLogEntry[] = JSON.parse(event.data)
      if (Array.isArray(newLogs) && newLogs.length > 0) {
        logs.value = [...logs.value, ...newLogs]
        
        // Extract products
        for (const log of newLogs) {
          if (log.level === 'PRODUCT') {
            const match = log.message.match(/^(.+?)\s*-\s*\$?([\d.]+)/)
            if (match) {
              productsFound.value.push({
                store: log.store,
                name: match[1].trim(),
                price: parseFloat(match[2])
              })
            }
          }
        }
        
        scrollToBottom()
      }
    } catch {}
  }
  
  es.addEventListener('status', (event) => {
    try {
      status.value = JSON.parse(event.data)
      if (status.value && !status.value.isRunning) {
        isScraping.value = false
        if (eventSource.value) {
          eventSource.value.close()
          eventSource.value = null
        }
      }
    } catch {}
  })
  
  es.onerror = () => {
    // SSE connection closed or error - fall back to polling
    if (eventSource.value) {
      eventSource.value.close()
      eventSource.value = null
    }
  }
}

let pollInterval: ReturnType<typeof setInterval> | null = null

function pollLogs() {
  pollInterval = setInterval(async () => {
    try {
      const [newLogs, scrapeStatus] = await Promise.all([
        api.getScrapeLogs(),
        api.getScrapeStatus()
      ])
      
      if (newLogs.length > logs.value.length) {
        const added = newLogs.slice(logs.value.length)
        logs.value = newLogs
        
        for (const log of added) {
          if (log.level === 'PRODUCT') {
            const match = log.message.match(/^(.+?)\s*-\s*\$?([\d.]+)/)
            if (match) {
              productsFound.value.push({
                store: log.store,
                name: match[1].trim(),
                price: parseFloat(match[2])
              })
            }
          }
        }
        
        scrollToBottom()
      }
      
      status.value = scrapeStatus
      if (!scrapeStatus.isRunning) {
        isScraping.value = false
        if (pollInterval) clearInterval(pollInterval)
      }
    } catch {}
  }, 2000)
}

function scrollToBottom() {
  if (autoScroll.value && logContainer.value) {
    setTimeout(() => {
      if (logContainer.value) {
        logContainer.value.scrollTop = logContainer.value.scrollHeight
      }
    }, 50)
  }
}

function toggleInventory() {
  showInventory.value = !showInventory.value
  if (showInventory.value) {
    loadDbProducts()
  }
}

function clearLogs() {
  logs.value = []
  productsFound.value = []
}

function stopScrape() {
  // The backend will stop on its own, but we can disconnect
  if (eventSource.value) {
    eventSource.value.close()
    eventSource.value = null
  }
  if (pollInterval) {
    clearInterval(pollInterval)
    pollInterval = null
  }
  isScraping.value = false
}

onMounted(() => {
  store.fetchStores()
  store.fetchCategories()
})

onUnmounted(() => {
  if (eventSource.value) {
    eventSource.value.close()
  }
  if (pollInterval) {
    clearInterval(pollInterval)
  }
})
</script>

<template>
  <div class="space-y-6">
    <!-- Header -->
    <div class="flex items-center justify-between">
      <div>
        <h2 class="text-lg font-semibold text-gray-900">Scraping Dashboard</h2>
        <p class="text-sm text-gray-500">Monitor and control data scraping from store websites</p>
      </div>
      <div class="flex items-center gap-3">
        <button
          v-if="logs.length > 0"
          @click="clearLogs"
          class="px-3 py-1.5 text-sm text-gray-600 bg-gray-100 rounded-lg hover:bg-gray-200 transition-colors"
        >
          Clear Logs
        </button>
        <button
          @click="startScrape"
          :disabled="isScraping"
          class="px-4 py-2 text-sm font-medium text-white rounded-lg transition-colors"
          :class="isScraping ? 'bg-gray-400 cursor-not-allowed' : 'bg-indigo-600 hover:bg-indigo-700'"
        >
          <span v-if="isScraping" class="flex items-center gap-2">
            <svg class="animate-spin h-4 w-4" viewBox="0 0 24 24">
              <circle class="opacity-25" cx="12" cy="12" r="10" stroke="currentColor" stroke-width="4" fill="none"/>
              <path class="opacity-75" fill="currentColor" d="M4 12a8 8 0 018-8V0C5.373 0 0 5.373 0 12h4z"/>
            </svg>
            Scraping...
          </span>
          <span v-else class="flex items-center gap-2">
            <svg class="w-4 h-4" fill="none" stroke="currentColor" viewBox="0 0 24 24">
              <path stroke-linecap="round" stroke-linejoin="round" stroke-width="2" d="M4 4v5h.582m15.356 2A8.001 8.001 0 004.582 9m0 0H9m11 11v-5h-.581m0 0a8.003 8.003 0 01-15.357-2m15.357 2H15"/>
            </svg>
            Start Scrape
          </span>
        </button>
      </div>
    </div>

    <!-- Stats Cards -->
    <div class="grid grid-cols-2 md:grid-cols-6 gap-4">
      <div class="bg-white rounded-lg border border-gray-200 p-4">
        <div class="text-2xl font-bold text-gray-900">{{ logCounts.total }}</div>
        <div class="text-xs text-gray-500 mt-1">Total Events</div>
      </div>
      <div class="bg-white rounded-lg border border-gray-200 p-4">
        <div class="text-2xl font-bold text-green-600">{{ logCounts.success }}</div>
        <div class="text-xs text-gray-500 mt-1">Success</div>
      </div>
      <div class="bg-white rounded-lg border border-gray-200 p-4">
        <div class="text-2xl font-bold text-yellow-600">{{ logCounts.warn }}</div>
        <div class="text-xs text-gray-500 mt-1">Warnings</div>
      </div>
      <div class="bg-white rounded-lg border border-gray-200 p-4">
        <div class="text-2xl font-bold text-red-600">{{ logCounts.error }}</div>
        <div class="text-xs text-gray-500 mt-1">Errors</div>
      </div>
      <div class="bg-white rounded-lg border border-gray-200 p-4">
        <div class="text-2xl font-bold text-blue-600">{{ logCounts.product }}</div>
        <div class="text-xs text-gray-500 mt-1">Products Found</div>
      </div>
      <div class="bg-white rounded-lg border border-gray-200 p-4">
        <div class="text-2xl font-bold" :class="isScraping ? 'text-green-500' : 'text-gray-400'">
          {{ isScraping ? 'Running' : 'Idle' }}
        </div>
        <div class="text-xs text-gray-500 mt-1">Status</div>
      </div>
    </div>

    <!-- Filters -->
    <div class="flex flex-wrap items-center gap-3">
      <div class="flex items-center gap-2">
        <label class="text-xs text-gray-500 font-medium">Level:</label>
        <select v-model="filterLevel"
          class="text-xs border border-gray-200 rounded-lg px-2 py-1.5 bg-white focus:ring-1 focus:ring-indigo-500 focus:border-indigo-500">
          <option v-for="level in logLevels" :key="level" :value="level">{{ level }}</option>
        </select>
      </div>
      <div class="flex items-center gap-2">
        <label class="text-xs text-gray-500 font-medium">Store:</label>
        <select v-model="filterStore"
          class="text-xs border border-gray-200 rounded-lg px-2 py-1.5 bg-white focus:ring-1 focus:ring-indigo-500 focus:border-indigo-500">
          <option v-for="s in uniqueStores" :key="s" :value="s">{{ s }}</option>
        </select>
      </div>
      <label class="flex items-center gap-2 text-xs text-gray-500 cursor-pointer">
        <input type="checkbox" v-model="autoScroll" class="rounded border-gray-300 text-indigo-600 focus:ring-indigo-500">
        Auto-scroll
      </label>
    </div>

    <!-- Main Content Grid -->
    <div class="grid grid-cols-1 lg:grid-cols-3 gap-6">
      <!-- Log Viewer -->
      <div class="lg:col-span-2 bg-white rounded-xl border border-gray-200 shadow-sm">
        <div class="px-4 py-3 border-b border-gray-100 flex items-center justify-between">
          <h3 class="text-sm font-semibold text-gray-900">Event Log</h3>
          <span class="text-xs text-gray-400">{{ filteredLogs.length }} entries</span>
        </div>
        <div ref="logContainer" class="h-[500px] overflow-y-auto p-4 space-y-1 font-mono text-xs">
          <div v-if="filteredLogs.length === 0" class="text-gray-400 text-center py-8">
            No log entries yet. Click "Start Scrape" to begin.
          </div>
          <div v-for="(log, i) in filteredLogs" :key="i"
            class="flex items-start gap-2 p-1.5 rounded hover:bg-gray-50 transition-colors">
            <span class="text-gray-400 w-16 flex-shrink-0">{{ formatTime(log.timestamp) }}</span>
            <span class="px-1.5 py-0.5 rounded text-[10px] font-semibold uppercase flex-shrink-0"
              :class="getLevelBadge(log.level)">
              {{ log.level }}
            </span>
            <span v-if="log.store && log.store !== 'SYSTEM'" class="text-indigo-600 font-semibold flex-shrink-0">
              [{{ log.store }}]
            </span>
            <span v-if="log.category" class="text-gray-400 flex-shrink-0">
              ({{ log.category }})
            </span>
            <span :class="getLevelColor(log.level)" class="flex-1">
              {{ log.message }}
            </span>
          </div>
        </div>
      </div>

      <!-- Sidebar: Products Found & Store Status -->
      <div class="space-y-6">
        <!-- Store Status -->
        <div class="bg-white rounded-xl border border-gray-200 shadow-sm">
          <div class="px-4 py-3 border-b border-gray-100">
            <h3 class="text-sm font-semibold text-gray-900">Store Status</h3>
          </div>
          <div class="p-4 space-y-3">
            <div v-if="!status" class="text-xs text-gray-400 text-center py-4">
              No scrape status yet
            </div>
            <div v-for="s in status?.storeStatuses || []" :key="s.storeId"
              class="flex items-center justify-between py-2 border-b border-gray-50 last:border-0">
              <div class="flex items-center gap-2">
                <div :class="[
                  'w-2 h-2 rounded-full',
                  s.error ? 'bg-red-500' : s.productsFound > 0 ? 'bg-green-500' : 'bg-gray-300'
                ]"></div>
                <span class="text-sm font-medium text-gray-700">{{ s.storeName }}</span>
              </div>
              <div class="text-right">
                <div class="text-sm font-semibold" :class="s.error ? 'text-red-600' : 'text-green-600'">
                  {{ s.error ? 'Error' : `${s.productsFound} products` }}
                </div>
                <div v-if="s.error" class="text-[10px] text-red-500 max-w-[150px] truncate">{{ s.error }}</div>
              </div>
            </div>
          </div>
        </div>

        <!-- Products Found -->
        <div class="bg-white rounded-xl border border-gray-200 shadow-sm">
          <div class="px-4 py-3 border-b border-gray-100 flex items-center justify-between">
            <h3 class="text-sm font-semibold text-gray-900">Products Found</h3>
            <span class="text-xs text-gray-400">{{ productsFound.length }} total</span>
          </div>
          <div class="max-h-[300px] overflow-y-auto p-4 space-y-2">
            <div v-if="productsFound.length === 0" class="text-xs text-gray-400 text-center py-4">
              No products found yet
            </div>
            <div v-for="(p, i) in productsFound" :key="i"
              class="flex items-center justify-between py-1.5 border-b border-gray-50 last:border-0">
              <div class="flex-1 min-w-0">
                <div class="text-sm text-gray-900 truncate">{{ p.name }}</div>
                <div class="text-[10px] text-indigo-500">{{ p.store }}</div>
              </div>
              <div class="text-sm font-semibold text-green-600 ml-2">${{ p.price.toFixed(2) }}</div>
            </div>
          </div>
        </div>

        <!-- Database Inventory -->
        <div class="bg-white rounded-xl border border-gray-200 shadow-sm">
          <div class="px-4 py-3 border-b border-gray-100 flex items-center justify-between">
            <h3 class="text-sm font-semibold text-gray-900">Database Inventory</h3>
            <button
              @click="toggleInventory"
              class="text-xs text-indigo-600 hover:text-indigo-800 font-medium"
            >
              {{ showInventory ? 'Hide' : 'Show' }}
            </button>
          </div>
          <div v-if="showInventory" class="p-4">
            <div v-if="dbLoading" class="text-xs text-gray-400 text-center py-4">
              Loading...
            </div>
            <div v-else-if="dbProducts.length === 0" class="text-xs text-gray-400 text-center py-4">
              No products in database yet. Run a scrape first.
            </div>
            <div v-else>
              <!-- Total Count -->
              <div class="text-center mb-4 pb-4 border-b border-gray-100">
                <div class="text-3xl font-bold text-indigo-600">{{ dbProducts.length }}</div>
                <div class="text-xs text-gray-500 mt-1">Total Products in DB</div>
              </div>

              <!-- Per-Category Breakdown -->
              <div class="space-y-2 max-h-[300px] overflow-y-auto">
                <div v-for="item in productsByCategory" :key="item.category"
                  class="flex items-center justify-between py-1.5 px-2 rounded hover:bg-gray-50">
                  <div class="flex items-center gap-2 min-w-0">
                    <div class="w-2 h-2 rounded-full flex-shrink-0"
                      :style="{ backgroundColor: categoryColors[item.category] || '#6366f1' }"></div>
                    <span class="text-xs text-gray-700 truncate">{{ item.category }}</span>
                  </div>
                  <div class="flex items-center gap-2 flex-shrink-0">
                    <span class="text-xs font-semibold text-gray-900">{{ item.products.length }}</span>
                    <div class="w-16 h-1.5 bg-gray-100 rounded-full overflow-hidden">
                      <div class="h-full rounded-full transition-all duration-300"
                        :style="{ width: (item.products.length / dbProducts.length * 100) + '%', backgroundColor: categoryColors[item.category] || '#6366f1' }">
                      </div>
                    </div>
                  </div>
                </div>
              </div>
            </div>
          </div>
        </div>
      </div>
    </div>
  </div>
</template>
