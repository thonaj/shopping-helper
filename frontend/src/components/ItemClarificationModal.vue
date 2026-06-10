<script setup lang="ts">
import { computed } from 'vue'
import type { ProductSearchResult } from '../types'

const props = defineProps<{
  searchTerm: string
  results: ProductSearchResult[]
  loading: boolean
}>()

const emit = defineEmits<{
  select: [productName: string]
  cancel: []
}>()

// Group results by category
const groupedByCategory = computed(() => {
  const groups = new Map<string, ProductSearchResult[]>()
  for (const r of props.results) {
    if (!groups.has(r.categoryName)) {
      groups.set(r.categoryName, [])
    }
    groups.get(r.categoryName)!.push(r)
  }
  // Sort categories by highest score first
  const sorted = Array.from(groups.entries())
    .map(([category, products]) => ({
      category,
      products: products.sort((a, b) => b.score - a.score || (a.lowestPrice ?? 0) - (b.lowestPrice ?? 0))
    }))
    .sort((a, b) => b.products[0].score - a.products[0].score)
  return sorted
})

function formatPrice(price: number | null): string {
  if (price === null) return '—'
  return `$${price.toFixed(2)}`
}
</script>

<template>
  <div class="fixed inset-0 z-50 flex items-center justify-center bg-black/50" @click.self="emit('cancel')">
    <div class="bg-white rounded-xl shadow-2xl w-full max-w-lg max-h-[80vh] flex flex-col mx-4">
      <!-- Header -->
      <div class="px-5 py-4 border-b border-gray-200 flex items-center justify-between">
        <div>
          <h3 class="text-lg font-semibold text-gray-900">Clarify Item</h3>
          <p class="text-sm text-gray-500 mt-0.5">
            Multiple products match "{{ searchTerm }}". Which one did you mean?
          </p>
        </div>
        <button @click="emit('cancel')" class="text-gray-400 hover:text-gray-600 p-1">
          <svg class="w-5 h-5" fill="none" stroke="currentColor" viewBox="0 0 24 24">
            <path stroke-linecap="round" stroke-linejoin="round" stroke-width="2" d="M6 18L18 6M6 6l12 12" />
          </svg>
        </button>
      </div>

      <!-- Loading -->
      <div v-if="loading" class="flex items-center justify-center py-12">
        <svg class="w-8 h-8 animate-spin text-indigo-500" fill="none" viewBox="0 0 24 24">
          <circle class="opacity-25" cx="12" cy="12" r="10" stroke="currentColor" stroke-width="4" />
          <path class="opacity-75" fill="currentColor" d="M4 12a8 8 0 018-8V0C5.373 0 0 5.373 0 12h4z" />
        </svg>
      </div>

      <!-- Results -->
      <div v-else class="flex-1 overflow-y-auto px-5 py-3 space-y-4">
        <div v-for="group in groupedByCategory" :key="group.category">
          <h4 class="text-xs font-semibold text-gray-500 uppercase tracking-wider mb-2">{{ group.category }}</h4>
          <div class="space-y-1">
            <button
              v-for="product in group.products"
              :key="product.id"
              @click="emit('select', product.name)"
              class="w-full text-left px-3 py-2.5 rounded-lg hover:bg-indigo-50 border border-transparent hover:border-indigo-200 transition-all group"
            >
              <div class="flex items-center justify-between gap-3">
                <span class="text-sm text-gray-800 flex-1 min-w-0 truncate">{{ product.name }}</span>
                <div class="flex items-center gap-2 flex-shrink-0">
                  <span class="text-xs font-medium text-green-600">{{ formatPrice(product.lowestPrice) }}</span>
                  <svg class="w-4 h-4 text-indigo-400 opacity-0 group-hover:opacity-100 transition-opacity" fill="none" stroke="currentColor" viewBox="0 0 24 24">
                    <path stroke-linecap="round" stroke-linejoin="round" stroke-width="2" d="M9 5l7 7-7 7" />
                  </svg>
                </div>
              </div>
              <p v-if="product.storeName" class="text-xs text-gray-400 mt-0.5">
                From {{ product.storeName }}
              </p>
            </button>
          </div>
        </div>
      </div>

      <!-- Footer -->
      <div class="px-5 py-3 border-t border-gray-200 flex justify-between items-center">
        <button
          @click="emit('select', searchTerm)"
          class="text-sm text-gray-500 hover:text-gray-700 underline"
        >
          Use "{{ searchTerm }}" as-is
        </button>
        <button
          @click="emit('cancel')"
          class="px-4 py-2 text-sm text-gray-600 hover:text-gray-800 border border-gray-300 rounded-lg hover:bg-gray-50 transition-colors"
        >
          Cancel
        </button>
      </div>
    </div>
  </div>
</template>
