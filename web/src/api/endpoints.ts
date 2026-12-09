import type {
  Address,
  AdminProductListItem,
  AuthResponse,
  BrandFacet,
  Cart,
  Category,
  CreateOrderRequest,
  CreateReviewRequest,
  CreateProductRequest,
  LoginRequest,
  LowStockProduct,
  Order,
  OrderStatus,
  OrderSummary,
  PagedResult,
  ProductDetail,
  ProductListItem,
  ProductQuery,
  ProductReviews,
  RegisterRequest,
  Review,
  ReviewEligibility,
  ReviewSort,
  SalesReport,
  SaveAddressRequest,
  TopProduct,
  UpdateProductRequest,
  User,
} from '../types/api'
import { api, apiNoContent, toQueryString } from './client'

export const authApi = {
  login: (body: LoginRequest) => api<AuthResponse>('/auth/login', { method: 'POST', body }),
  register: (body: RegisterRequest) => api<AuthResponse>('/auth/register', { method: 'POST', body }),
  me: () => api<User>('/auth/me'),
}

export const catalogApi = {
  categories: () => api<Category[]>('/categories'),
  products: (query: ProductQuery) => api<PagedResult<ProductListItem>>(`/products${toQueryString(query)}`),
  product: (slug: string) => api<ProductDetail>(`/products/${encodeURIComponent(slug)}`),
  brands: (categoryId?: string, search?: string) => api<BrandFacet[]>(`/brands${toQueryString({ categoryId, search })}`),
}

const reviewsPath = (slug: string) => `/products/${encodeURIComponent(slug)}/reviews`

export const reviewApi = {
  list: (slug: string, sort: ReviewSort, page: number) =>
    api<ProductReviews>(`${reviewsPath(slug)}${toQueryString({ sort, page, pageSize: 5 })}`),
  eligibility: (slug: string) => api<ReviewEligibility>(`${reviewsPath(slug)}/eligibility`),
  create: (slug: string, body: CreateReviewRequest) => api<Review>(reviewsPath(slug), { method: 'POST', body }),
}

export const favoriteApi = {
  list: () => api<ProductListItem[]>('/favorites'),
  ids: () => api<string[]>('/favorites/ids'),
  add: (productId: string) => apiNoContent(`/favorites/${productId}`, { method: 'PUT' }),
  remove: (productId: string) => apiNoContent(`/favorites/${productId}`, { method: 'DELETE' }),
}

export const cartApi = {
  get: () => api<Cart>('/cart'),
  add: (productId: string, quantity: number) => api<Cart>('/cart/items', { method: 'POST', body: { productId, quantity } }),
  update: (productId: string, quantity: number) => api<Cart>(`/cart/items/${productId}`, { method: 'PUT', body: { quantity } }),
  remove: (productId: string) => apiNoContent(`/cart/items/${productId}`, { method: 'DELETE' }),
  clear: () => apiNoContent('/cart', { method: 'DELETE' }),
}

export const addressApi = {
  list: () => api<Address[]>('/addresses'),
  create: (body: SaveAddressRequest) => api<Address>('/addresses', { method: 'POST', body }),
  update: (id: string, body: SaveAddressRequest) => api<Address>(`/addresses/${id}`, { method: 'PUT', body }),
  remove: (id: string) => apiNoContent(`/addresses/${id}`, { method: 'DELETE' }),
}

export const orderApi = {
  /** The idempotency key makes retries (double click, network retry) safe: the server returns the same order. */
  create: (body: CreateOrderRequest, idempotencyKey: string) =>
    api<Order>('/orders', { method: 'POST', body, headers: { 'Idempotency-Key': idempotencyKey } }),
  list: (page: number) => api<PagedResult<OrderSummary>>(`/orders${toQueryString({ page, pageSize: 10 })}`),
  get: (id: string) => api<Order>(`/orders/${id}`),
  cancel: (id: string) => api<Order>(`/orders/${id}/cancel`, { method: 'POST' }),
}

export const adminApi = {
  products: (search: string, page: number) =>
    api<PagedResult<AdminProductListItem>>(`/admin/products${toQueryString({ search, page, pageSize: 20 })}`),
  product: (id: string) => api<ProductDetail>(`/admin/products/${id}`),
  createProduct: (body: CreateProductRequest) => api<ProductDetail>('/admin/products', { method: 'POST', body }),
  updateProduct: (id: string, body: UpdateProductRequest) => api<ProductDetail>(`/admin/products/${id}`, { method: 'PUT', body }),
  setStock: (id: string, stockQuantity: number) =>
    api<ProductDetail>(`/admin/products/${id}/stock`, { method: 'PATCH', body: { stockQuantity } }),
  deactivateProduct: (id: string) => apiNoContent(`/admin/products/${id}`, { method: 'DELETE' }),
  orders: (status: OrderStatus | '', page: number) =>
    api<PagedResult<OrderSummary>>(`/admin/orders${toQueryString({ status, page, pageSize: 20 })}`),
  order: (id: string) => api<Order>(`/admin/orders/${id}`),
  ship: (id: string) => api<Order>(`/admin/orders/${id}/ship`, { method: 'POST' }),
  deliver: (id: string) => api<Order>(`/admin/orders/${id}/deliver`, { method: 'POST' }),
  salesReport: (from: string, to: string) => api<SalesReport>(`/admin/reports/sales${toQueryString({ from, to })}`),
  topProducts: (limit: number) => api<TopProduct[]>(`/admin/reports/top-products${toQueryString({ limit })}`),
  lowStock: (threshold: number) => api<LowStockProduct[]>(`/admin/reports/low-stock${toQueryString({ threshold })}`),
}
