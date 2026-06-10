<script setup lang="ts">
import { ref, onMounted } from 'vue'
import { useShoppingStore } from './stores/shoppingStore'
import StoreSelector from './components/StoreSelector.vue'
import ItemInput from './components/ItemInput.vue'
import ResultsView from './components/ResultsView.vue'
import ScrapingPage from './components/ScrapingPage.vue'

const store = useShoppingStore()
const currentTab = ref<'shopping' | 'scraping'>('shopping')

onMounted(() => {
  store.fetchStores()
  store.fetchCategories()
})
</script>

<template>
  <div class="min-h-screen bg-gradient-to-br from-blue-50 to-indigo-100">
    <!-- Header -->
    <header class="bg-white shadow-sm border-b border-gray-200">
      <div class="max-w-6xl mx-auto px-4 py-4 sm:px-6 lg:px-8">
        <div class="flex items-center justify-between">
          <div class="flex items-center gap-3">
            <div class="w-10 h-10 bg-indigo-600 rounded-xl flex items-center justify-center">
              <svg class="w-6 h-6 text-white" fill="none" stroke="currentColor" viewBox="0 0 24 24">
                <path stroke-linecap="round" stroke-linejoin="round" stroke-width="2"
                  d="M3 3h2l.4 2M7 13h10l4-8H5.4M7 13L5.4 5M7 13l-2.293 2.293c-.63.63-.184 1.707.707 1.707H17m0 0a2 2 0 100 4 2 2 0 000-4zm-8 2a2 2 0 100 4 2 2 0 000-4z" />
              </svg>
            </div>
            <div>
              <h1 class="text-xl font-bold text-gray-900">Shopping Helper</h1>
              <p class="text-sm text-gray-500">Find the best prices across stores</p>
            </div>
          </div>
          <!-- Navigation Tabs -->
          <nav class="flex items-center gap-1 bg-gray-100 rounded-lg p-1">
            <button
              @click="currentTab = 'shopping'"
              :class="[
                'px-4 py-2 text-sm font-medium rounded-md transition-colors',
                currentTab === 'shopping'
                  ? 'bg-white text-indigo-600 shadow-sm'
                  : 'text-gray-500 hover:text-gray-700'
              ]"
            >
              <span class="flex items-center gap-2">
                <svg class="w-4 h-4" fill="none" stroke="currentColor" viewBox="0 0 24 24">
                  <path stroke-linecap="round" stroke-linejoin="round" stroke-width="2" d="M16 11V7a4 4 0 00-8 0v4M5 9h14l1 12H4L5 9z"/>
                </svg>
                Shopping
              </span>
            </button>
            <button
              @click="currentTab = 'scraping'"
              :class="[
                'px-4 py-2 text-sm font-medium rounded-md transition-colors',
                currentTab === 'scraping'
                  ? 'bg-white text-indigo-600 shadow-sm'
                  : 'text-gray-500 hover:text-gray-700'
              ]"
            >
              <span class="flex items-center gap-2">
                <svg class="w-4 h-4" fill="none" stroke="currentColor" viewBox="0 0 24 24">
                  <path stroke-linecap="round" stroke-linejoin="round" stroke-width="2" d="M4 4v5h.582m15.356 2A8.001 8.001 0 004.582 9m0 0H9m11 11v-5h-.581m0 0a8.003 8.003 0 01-15.357-2m15.357 2H15"/>
                </svg>
                Scraping
              </span>
            </button>
          </nav>
        </div>
      </div>
    </header>

    <!-- Main Content -->
    <main class="max-w-6xl mx-auto px-4 py-8 sm:px-6 lg:px-8">
      <!-- Error Alert -->
      <div v-if="store.error"
        class="mb-6 bg-red-50 border border-red-200 rounded-lg p-4 flex items-center gap-3">
        <svg class="w-5 h-5 text-red-500 flex-shrink-0" fill="none" stroke="currentColor" viewBox="0 0 24 24">
          <path stroke-linecap="round" stroke-linejoin="round" stroke-width="2"
            d="M12 8v4m0 4h.01M21 12a9 9 0 11-18 0 9 9 0 0118 0z" />
        </svg>
        <p class="text-sm text-red-700">{{ store.error }}</p>
        <button @click="store.reset()" class="ml-auto text-red-500 hover:text-red-700">
          <svg class="w-4 h-4" fill="none" stroke="currentColor" viewBox="0 0 24 24">
            <path stroke-linecap="round" stroke-linejoin="round" stroke-width="2" d="M6 18L18 6M6 6l12 12" />
          </svg>
        </button>
      </div>

      <!-- Shopping Tab -->
      <div v-if="currentTab === 'shopping'" class="grid grid-cols-1 lg:grid-cols-3 gap-8">
        <!-- Left Column: Inputs -->
        <div class="lg:col-span-1 space-y-6">
          <StoreSelector />
          <ItemInput />
        </div>

        <!-- Right Column: Results -->
        <div class="lg:col-span-2">
          <ResultsView />
        </div>
      </div>

      <!-- Scraping Tab -->
      <div v-if="currentTab === 'scraping'">
        <ScrapingPage />
      </div>
    </main>
  </div>
</template>
