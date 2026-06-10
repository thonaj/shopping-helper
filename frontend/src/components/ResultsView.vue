<script setup lang="ts">
import { useShoppingStore } from '../stores/shoppingStore'

const store = useShoppingStore()
</script>

<template>
  <div class="space-y-6">
    <!-- Empty State -->
    <div v-if="!store.results && !store.loading" class="bg-white rounded-xl shadow-sm border border-gray-200 p-12 text-center">
      <svg class="w-16 h-16 text-gray-300 mx-auto mb-4" fill="none" stroke="currentColor" viewBox="0 0 24 24">
        <path stroke-linecap="round" stroke-linejoin="round" stroke-width="1.5"
          d="M9 5H7a2 2 0 00-2 2v12a2 2 0 002 2h10a2 2 0 002-2V7a2 2 0 00-2-2h-2M9 5a2 2 0 002 2h2a2 2 0 002-2M9 5a2 2 0 012-2h2a2 2 0 012 2" />
      </svg>
      <h3 class="text-lg font-medium text-gray-500 mb-1">No Results Yet</h3>
      <p class="text-sm text-gray-400">
        Select stores, add items to your list, then click "Find Best Prices"
      </p>
    </div>

    <!-- Loading Skeleton -->
    <div v-if="store.loading" class="space-y-4">
      <div v-for="i in 3" :key="i"
        class="bg-white rounded-xl shadow-sm border border-gray-200 p-5 animate-pulse">
        <div class="h-5 bg-gray-200 rounded w-1/3 mb-4"></div>
        <div class="space-y-2">
          <div v-for="j in 4" :key="j" class="h-4 bg-gray-100 rounded w-full"></div>
        </div>
        <div class="h-4 bg-gray-200 rounded w-1/4 mt-4"></div>
      </div>
    </div>

    <!-- Results -->
    <div v-if="store.results && !store.loading">
      <!-- Grand Total -->
      <div class="bg-indigo-600 rounded-xl shadow-sm p-5 mb-6 text-white">
        <div class="flex items-center justify-between">
          <div>
            <p class="text-indigo-200 text-sm font-medium">Estimated Total</p>
            <p class="text-3xl font-bold">${{ store.results.grandTotal.toFixed(2) }}</p>
          </div>
          <div class="text-right">
            <p class="text-indigo-200 text-sm">{{ store.results.storeResults.length }} store{{ store.results.storeResults.length !== 1 ? 's' : '' }}</p>
            <p class="text-indigo-200 text-sm">{{ store.results.storeResults.reduce((acc, s) => acc + s.items.length, 0) }} items</p>
          </div>
        </div>
      </div>

      <!-- Store Cards -->
      <div class="grid grid-cols-1 md:grid-cols-2 gap-4">
        <div
          v-for="storeResult in store.results.storeResults"
          :key="storeResult.storeId"
          class="bg-white rounded-xl shadow-sm border border-gray-200 overflow-hidden hover:shadow-md transition-shadow"
        >
          <!-- Store Header -->
          <div class="bg-gradient-to-r from-indigo-500 to-purple-600 px-5 py-3">
            <div class="flex items-center justify-between">
              <h3 class="text-white font-semibold text-lg">{{ storeResult.storeName }}</h3>
              <span class="bg-white/20 text-white text-sm font-medium px-3 py-1 rounded-full">
                ${{ storeResult.total.toFixed(2) }}
              </span>
            </div>
          </div>

          <!-- Items List -->
          <div class="p-5">
            <table class="w-full">
              <thead>
                <tr class="text-xs text-gray-500 uppercase tracking-wider">
                  <th class="text-left pb-2 font-medium">Item</th>
                  <th class="text-right pb-2 font-medium">Price</th>
                </tr>
              </thead>
              <tbody class="divide-y divide-gray-100">
                <tr v-for="item in storeResult.items" :key="item.itemName" class="text-sm">
                  <td class="py-2 text-gray-700">{{ item.itemName }}</td>
                  <td class="py-2 text-right font-medium text-gray-900">
                    ${{ item.price.toFixed(2) }}
                  </td>
                </tr>
              </tbody>
              <tfoot>
                <tr class="text-sm font-semibold text-gray-900 border-t-2 border-gray-200">
                  <td class="pt-2">Store Total</td>
                  <td class="pt-2 text-right">${{ storeResult.total.toFixed(2) }}</td>
                </tr>
              </tfoot>
            </table>
          </div>
        </div>
      </div>
    </div>
  </div>
</template>
