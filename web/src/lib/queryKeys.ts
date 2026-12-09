import type { OrderStatus, ProductQuery, ReviewSort } from '../types/api'

/** One place for TanStack Query cache keys, so invalidation always targets the right entries. */
export const queryKeys = {
  categories: ['categories'] as const,
  products: (query: ProductQuery) => ['products', query] as const,
  product: (slug: string) => ['product', slug] as const,
  brands: (categoryId?: string, search?: string) => ['brands', categoryId ?? '', search ?? ''] as const,
  reviews: (slug: string, sort: ReviewSort, page: number) => ['reviews', slug, sort, page] as const,
  reviewEligibility: (slug: string) => ['reviews', slug, 'eligibility'] as const,
  favorites: ['favorites', 'list'] as const,
  favoriteIds: ['favorites', 'ids'] as const,
  cart: ['cart'] as const,
  addresses: ['addresses'] as const,
  orders: (page: number) => ['orders', page] as const,
  order: (id: string) => ['order', id] as const,
  adminProducts: (search: string, page: number) => ['admin', 'products', search, page] as const,
  adminProduct: (id: string) => ['admin', 'product', id] as const,
  adminOrders: (status: OrderStatus | '', page: number) => ['admin', 'orders', status, page] as const,
  adminOrder: (id: string) => ['admin', 'order', id] as const,
  salesReport: (from: string, to: string) => ['admin', 'reports', 'sales', from, to] as const,
  topProducts: (limit: number) => ['admin', 'reports', 'top-products', limit] as const,
  lowStock: (threshold: number) => ['admin', 'reports', 'low-stock', threshold] as const,
}
