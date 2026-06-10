import axios from 'axios'
import type {
  Store,
  Category,
  Product,
  ProductSearchResult,
  OptimizeRequest,
  OptimizedResult,
  ScrapeRequest,
  ScrapeStatus,
  ScrapeLogEntry
} from '../types'

const http = axios.create({
  baseURL: '/api',
  headers: {
    'Content-Type': 'application/json'
  }
})

export const api = {
  // Shopping endpoints
  async getStores(): Promise<Store[]> {
    const { data } = await http.get<Store[]>('/shopping/stores')
    return data
  },

  async getCategories(): Promise<Category[]> {
    const { data } = await http.get<Category[]>('/shopping/categories')
    return data
  },

  async getProducts(categoryId?: number): Promise<Product[]> {
    const params = categoryId ? { categoryId } : {}
    const { data } = await http.get<Product[]>('/shopping/products', { params })
    return data
  },

  async searchProducts(query: string): Promise<ProductSearchResult[]> {
    const { data } = await http.get<ProductSearchResult[]>('/shopping/products/search', { params: { q: query } })
    return data
  },

  async optimize(request: OptimizeRequest): Promise<OptimizedResult> {
    const { data } = await http.post<OptimizedResult>('/shopping/optimize', request)
    return data
  },

  // Scraper endpoints
  async startScrape(request: ScrapeRequest): Promise<ScrapeStatus> {
    const { data } = await http.post<ScrapeStatus>('/scraper/start', request)
    return data
  },

  async getScrapeStatus(): Promise<ScrapeStatus> {
    const { data } = await http.get<ScrapeStatus>('/scraper/status')
    return data
  },

  async getScrapeLogs(count: number = 200): Promise<ScrapeLogEntry[]> {
    const { data } = await http.get<ScrapeLogEntry[]>('/scraper/logs', { params: { count } })
    return data
  }
}
