<script setup lang="ts">
import { useShoppingStore } from '../stores/shoppingStore'
import ItemClarificationModal from './ItemClarificationModal.vue'

const store = useShoppingStore()

async function handleKeydown(e: KeyboardEvent) {
  if (e.key === 'Enter') {
    e.preventDefault()
    await store.addItem()
  }
}

async function handleAdd() {
  await store.addItem()
}
</script>

<template>
  <div class="bg-white rounded-xl shadow-sm border border-gray-200 p-5">
    <h2 class="text-lg font-semibold text-gray-900 mb-4 flex items-center gap-2">
      <svg class="w-5 h-5 text-indigo-500" fill="none" stroke="currentColor" viewBox="0 0 24 24">
        <path stroke-linecap="round" stroke-linejoin="round" stroke-width="2"
          d="M9 5H7a2 2 0 00-2 2v12a2 2 0 002 2h10a2 2 0 002-2V7a2 2 0 00-2-2h-2M9 5a2 2 0 002 2h2a2 2 0 002-2M9 5a2 2 0 012-2h2a2 2 0 012 2m-6 9l2 2 4-4" />
      </svg>
      Shopping List
    </h2>

    <!-- Input -->
    <div class="flex gap-2 mb-4">
      <input
        v-model="store.newItemInput"
        @keydown="handleKeydown"
        type="text"
        placeholder="Add an item (e.g., Whole Milk (1 gal))"
        class="flex-1 px-3 py-2 border border-gray-300 rounded-lg text-sm focus:outline-none focus:ring-2 focus:ring-indigo-500 focus:border-indigo-500"
        :disabled="store.loading"
      />
      <button
        @click="handleAdd"
        :disabled="!store.newItemInput.trim() || store.loading || store.clarificationLoading"
        class="px-4 py-2 bg-indigo-600 text-white text-sm font-medium rounded-lg hover:bg-indigo-700 disabled:opacity-50 disabled:cursor-not-allowed transition-colors"
      >
        <svg v-if="store.clarificationLoading" class="w-4 h-4 animate-spin" fill="none" viewBox="0 0 24 24">
          <circle class="opacity-25" cx="12" cy="12" r="10" stroke="currentColor" stroke-width="4" />
          <path class="opacity-75" fill="currentColor" d="M4 12a8 8 0 018-8V0C5.373 0 0 5.373 0 12h4z" />
        </svg>
        <span v-else>Add</span>
      </button>
    </div>

    <!-- Items List -->
    <div v-if="store.items.length > 0" class="space-y-1.5 mb-4">
      <div
        v-for="(item, index) in store.items"
        :key="index"
        class="flex items-center justify-between px-3 py-2 bg-gray-50 rounded-lg group"
      >
        <span class="text-sm text-gray-700">{{ item }}</span>
        <button
          @click="store.removeItem(index)"
          class="text-gray-400 hover:text-red-500 opacity-0 group-hover:opacity-100 transition-all"
        >
          <svg class="w-4 h-4" fill="none" stroke="currentColor" viewBox="0 0 24 24">
            <path stroke-linecap="round" stroke-linejoin="round" stroke-width="2" d="M6 18L18 6M6 6l12 12" />
          </svg>
        </button>
      </div>
    </div>

    <p v-else class="text-sm text-gray-400 text-center py-3">
      No items added yet. Type an item name above.
    </p>

    <!-- Optimize Button -->
    <button
      @click="store.optimize()"
      :disabled="!store.canOptimize || store.loading"
      class="w-full py-3 bg-green-600 text-white font-semibold rounded-lg hover:bg-green-700 disabled:opacity-50 disabled:cursor-not-allowed transition-colors flex items-center justify-center gap-2"
    >
      <svg v-if="store.loading" class="w-5 h-5 animate-spin" fill="none" viewBox="0 0 24 24">
        <circle class="opacity-25" cx="12" cy="12" r="10" stroke="currentColor" stroke-width="4" />
        <path class="opacity-75" fill="currentColor" d="M4 12a8 8 0 018-8V0C5.373 0 0 5.373 0 12h4z" />
      </svg>
      <svg v-else class="w-5 h-5" fill="none" stroke="currentColor" viewBox="0 0 24 24">
        <path stroke-linecap="round" stroke-linejoin="round" stroke-width="2"
          d="M13 7h8m0 0v8m0-8l-8 8-4-4-6 6" />
      </svg>
      {{ store.loading ? 'Optimizing...' : 'Find Best Prices' }}
    </button>

    <p v-if="!store.hasSelectedStores" class="text-xs text-amber-600 mt-2 text-center">
      Select at least one store above first.
    </p>
  </div>

  <!-- Clarification Modal -->
  <ItemClarificationModal
    v-if="store.showClarification"
    :search-term="store.clarificationSearchTerm"
    :results="store.clarificationResults"
    :loading="store.clarificationLoading"
    @select="store.selectClarifiedItem"
    @cancel="store.cancelClarification"
  />
</template>
