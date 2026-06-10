<script setup lang="ts">
import { useShoppingStore } from '../stores/shoppingStore'

const store = useShoppingStore()
</script>

<template>
  <div class="bg-white rounded-xl shadow-sm border border-gray-200 p-5">
    <h2 class="text-lg font-semibold text-gray-900 mb-4 flex items-center gap-2">
      <svg class="w-5 h-5 text-indigo-500" fill="none" stroke="currentColor" viewBox="0 0 24 24">
        <path stroke-linecap="round" stroke-linejoin="round" stroke-width="2"
          d="M19 21V5a2 2 0 00-2-2H7a2 2 0 00-2 2v16m14 0h2m-2 0h-5m-9 0H3m2 0h5M9 7h1m-1 4h1m4-4h1m-1 4h1m-5 10v-5a1 1 0 011-1h2a1 1 0 011 1v5m-4 0h4" />
      </svg>
      Select Stores
    </h2>

    <div class="space-y-2">
      <button
        v-for="s in store.stores"
        :key="s.id"
        @click="store.toggleStore(s.id)"
        :class="[
          'w-full text-left px-4 py-3 rounded-lg border transition-all duration-150',
          store.selectedStoreIds.includes(s.id)
            ? 'bg-indigo-50 border-indigo-300 text-indigo-700 shadow-sm'
            : 'bg-white border-gray-200 text-gray-700 hover:border-gray-300 hover:bg-gray-50'
        ]"
      >
        <div class="flex items-center justify-between">
          <span class="font-medium">{{ s.name }}</span>
          <div
            :class="[
              'w-5 h-5 rounded border-2 flex items-center justify-center transition-all',
              store.selectedStoreIds.includes(s.id)
                ? 'bg-indigo-600 border-indigo-600'
                : 'border-gray-300'
            ]"
          >
            <svg v-if="store.selectedStoreIds.includes(s.id)" class="w-3 h-3 text-white" fill="none" stroke="currentColor" viewBox="0 0 24 24">
              <path stroke-linecap="round" stroke-linejoin="round" stroke-width="3" d="M5 13l4 4L19 7" />
            </svg>
          </div>
        </div>
      </button>
    </div>

    <p v-if="store.stores.length === 0" class="text-sm text-gray-400 text-center py-4">
      Loading stores...
    </p>
  </div>
</template>
