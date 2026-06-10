export interface Store {
  id: number
  name: string
  logoUrl: string | null
  websiteUrl: string | null
}

export interface Category {
  id: number
  name: string
  isEnabled: boolean
}

export interface Product {
  id: number
  name: string
  categoryId: number
  categoryName: string
}

export interface OptimizeRequest {
  storeIds: number[]
  items: string[]
}

export interface ProductSearchResult {
  id: number
  name: string
  categoryId: number
  categoryName: string
  lowestPrice: number | null
  storeName: string | null
  score: number
}

export interface ItemResult {
  itemName: string
  matchedProductName?: string
  price: number
}

export interface StoreResult {
  storeId: number
  storeName: string
  items: ItemResult[]
  total: number
}

export interface OptimizedResult {
  storeResults: StoreResult[]
  grandTotal: number
}

export interface ScrapeRequest {
  storeIds: number[]
  categoryIds: number[]
  mode: 'full' | 'incremental'
}

export interface StoreScrapeStatus {
  storeId: number
  storeName: string
  lastScrapeTime: string | null
  productsFound: number
  error: string | null
}

export interface ScrapeStatus {
  isRunning: boolean
  lastScrapeTime: string | null
  totalProductsFound: number
  storeStatuses: StoreScrapeStatus[]
}

export interface ScrapeLogEntry {
  timestamp: string
  level: string
  store: string
  category: string
  message: string
}
