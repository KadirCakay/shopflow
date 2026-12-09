import { useSyncExternalStore } from 'react'
import type { ProductListItem } from '../../types/api'

// Recently viewed products are remembered in localStorage (per browser, also for guests).
// A snapshot of the card data is stored so the row renders without extra requests; prices may be
// slightly out of date until the product is opened again, which is acceptable for this row.

const STORAGE_KEY = 'shopflow.recentlyViewed'
const MAX_ITEMS = 12
const listeners = new Set<() => void>()
let cache: { raw: string | null; items: ProductListItem[] } = { raw: null, items: [] }

function read(): ProductListItem[] {
  const raw = localStorage.getItem(STORAGE_KEY)
  if (raw !== cache.raw) {
    try {
      cache = { raw, items: raw ? (JSON.parse(raw) as ProductListItem[]) : [] }
    } catch {
      cache = { raw, items: [] }
    }
  }
  return cache.items
}

export function rememberViewed(product: ProductListItem) {
  const items = [product, ...read().filter((p) => p.id !== product.id)].slice(0, MAX_ITEMS)
  localStorage.setItem(STORAGE_KEY, JSON.stringify(items))
  listeners.forEach((listener) => listener())
}

function subscribe(listener: () => void) {
  listeners.add(listener)
  return () => listeners.delete(listener)
}

export function useRecentlyViewed(excludeId?: string): ProductListItem[] {
  const items = useSyncExternalStore(subscribe, read, () => [])
  return excludeId ? items.filter((p) => p.id !== excludeId) : items
}
