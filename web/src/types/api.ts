// Types mirror the API's DTOs (src/ShopFlow.Application/**/*Dtos.cs). Dates arrive as ISO strings.

export interface PagedResult<T> {
  items: T[]
  page: number
  pageSize: number
  totalCount: number
  totalPages: number
  hasNextPage: boolean
  hasPreviousPage: boolean
}

/** RFC 7807 problem details returned for every error. */
export interface ProblemDetails {
  type?: string
  title?: string
  status?: number
  detail?: string
  traceId?: string
  errors?: Record<string, string[]>
}

// ---- Catalog ----
export interface Category {
  id: string
  name: string
  slug: string
  parentId: string | null
  children: Category[]
}

export interface ProductListItem {
  id: string
  name: string
  slug: string
  brand: string | null
  price: number
  /** Original price before the discount; null when the product is not discounted. */
  listPrice: number | null
  stockQuantity: number
  imageUrl: string | null
  categoryId: string
  categoryName: string
  /** Average star rating (0 when there are no reviews). */
  ratingAverage: number
  reviewCount: number
}

export interface ProductDetail extends ProductListItem {
  description: string
  categorySlug: string
  isActive: boolean
  createdAt: string
  updatedAt: string
}

export type ProductSort = 'newest' | 'price_asc' | 'price_desc' | 'name_asc' | 'name_desc' | 'rating' | 'discount'

export interface ProductQuery {
  search?: string
  categoryId?: string
  minPrice?: number
  maxPrice?: number
  brand?: string[]
  minRating?: number
  inStock?: boolean
  onSale?: boolean
  sort?: ProductSort
  page?: number
  pageSize?: number
}

export interface BrandFacet {
  name: string
  productCount: number
}

// ---- Reviews ----
export interface Review {
  id: string
  authorName: string
  rating: number
  title: string | null
  comment: string
  createdAt: string
}

export interface ReviewSummary {
  average: number
  count: number
  /** Number of 1-star … 5-star reviews (index 0 = 1 star). */
  distribution: number[]
}

export interface ProductReviews {
  summary: ReviewSummary
  reviews: PagedResult<Review>
}

export type ReviewSort = 'newest' | 'highest' | 'lowest'

export interface CreateReviewRequest {
  rating: number
  title: string | null
  comment: string
}

export interface ReviewEligibility {
  canReview: boolean
  reason: 'not_purchased' | 'already_reviewed' | null
}

// ---- Auth ----
export type Role = 'Customer' | 'Admin'

export interface User {
  id: string
  email: string
  fullName: string
  roles: Role[]
}

export interface AuthResponse {
  accessToken: string
  accessTokenExpiresAt: string
  refreshToken: string
  refreshTokenExpiresAt: string
  user: User
}

export interface LoginRequest {
  email: string
  password: string
}

export interface RegisterRequest extends LoginRequest {
  fullName: string
}

// ---- Cart ----
export interface CartItem {
  productId: string
  name: string
  slug: string
  imageUrl: string | null
  unitPrice: number
  listPrice: number | null
  quantity: number
  lineTotal: number
  stockQuantity: number
  isAvailable: boolean
}

export interface Cart {
  items: CartItem[]
  totalQuantity: number
  subtotal: number
  /** How much less than the list prices the customer pays. */
  savings: number
  hasUnavailableItems: boolean
}

// ---- Addresses ----
export interface Address {
  id: string
  title: string
  fullName: string
  phone: string
  city: string
  district: string
  line: string
  postalCode: string
}

export type SaveAddressRequest = Omit<Address, 'id'>

// ---- Orders ----
export type OrderStatus = 'Pending' | 'Paid' | 'Shipped' | 'Delivered' | 'Cancelled' | 'Refunded'
export type PaymentStatus = 'Pending' | 'Succeeded' | 'Failed' | 'Refunded'

export interface OrderItem {
  productId: string
  productName: string
  unitPrice: number
  quantity: number
  lineTotal: number
}

export interface Payment {
  status: PaymentStatus
  amount: number
  provider: string
  cardLast4: string
  failureReason: string | null
  createdAt: string
}

export interface Order {
  id: string
  orderNumber: string
  status: OrderStatus
  totalAmount: number
  shippingAddress: Omit<Address, 'id' | 'title'>
  items: OrderItem[]
  payments: Payment[]
  createdAt: string
  paidAt: string | null
  shippedAt: string | null
  deliveredAt: string | null
  cancelledAt: string | null
}

export interface OrderSummary {
  id: string
  orderNumber: string
  status: OrderStatus
  totalAmount: number
  itemCount: number
  customerName: string
  createdAt: string
}

export interface PaymentCard {
  cardNumber: string
  cardHolderName: string
  expiryMonth: number
  expiryYear: number
  cvv: string
}

export interface CreateOrderRequest {
  addressId: string
  card: PaymentCard
}

// ---- Admin ----
export interface AdminProductListItem {
  id: string
  name: string
  slug: string
  brand: string | null
  price: number
  listPrice: number | null
  stockQuantity: number
  isActive: boolean
  categoryName: string
  updatedAt: string
}

export interface CreateProductRequest {
  name: string
  slug: string | null
  description: string
  price: number
  stockQuantity: number
  categoryId: string
  imageUrl: string | null
  brand: string | null
  listPrice: number | null
}

export interface UpdateProductRequest extends Omit<CreateProductRequest, 'stockQuantity'> {
  isActive: boolean
}

// ---- Admin reports ----
export interface DailySales {
  date: string // yyyy-MM-dd (UTC day)
  orderCount: number
  revenue: number
}

export interface SalesReport {
  from: string
  to: string
  totalOrders: number
  totalRevenue: number
  days: DailySales[]
}

export interface TopProduct {
  productId: string
  name: string
  slug: string
  unitsSold: number
  revenue: number
}

export interface LowStockProduct {
  productId: string
  name: string
  slug: string
  stockQuantity: number
}
