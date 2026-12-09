import { useEffect, useState } from 'react'
import { useQuery } from '@tanstack/react-query'
import { Link, useNavigate, useParams } from 'react-router'
import { ApiError } from '../../api/client'
import { catalogApi } from '../../api/endpoints'
import { Breadcrumbs, type Crumb } from '../../components/Breadcrumbs'
import { CartIcon, CheckIcon, ReturnIcon, ShieldIcon, TruckIcon } from '../../components/Icons'
import { Price } from '../../components/Price'
import { QuantityStepper } from '../../components/QuantityStepper'
import { Skeleton } from '../../components/Skeleton'
import { StarRating } from '../../components/StarRating'
import { EmptyState, ErrorMessage } from '../../components/States'
import { usePageTitle } from '../../hooks/usePageTitle'
import { discountPercent, estimateDelivery, formatPrice, formatWeekdayDate } from '../../lib/format'
import { queryKeys } from '../../lib/queryKeys'
import type { ProductQuery } from '../../types/api'
import { useAddToCart } from '../cart/useAddToCart'
import { FavoriteButton } from '../favorites/FavoriteButton'
import { ReviewsSection } from '../reviews/ReviewsSection'
import { ProductGallery } from './ProductGallery'
import { ProductRow } from './ProductRow'
import { rememberViewed, useRecentlyViewed } from './recentlyViewed'
import { findCategory } from './productFilters'
import { useCategories } from './useCategories'

const LOW_STOCK = 5
const MAX_PER_ORDER = 10

function DetailSkeleton() {
  return (
    <div className="grid gap-8 md:grid-cols-2" role="status" aria-label="Loading product">
      <Skeleton className="aspect-square rounded-xl" />
      <div className="space-y-4">
        <Skeleton className="h-4 w-24" />
        <Skeleton className="h-8 w-3/4" />
        <Skeleton className="h-5 w-40" />
        <Skeleton className="h-10 w-48" />
        <Skeleton className="h-32 w-full" />
      </div>
    </div>
  )
}

export function ProductDetailPage() {
  const { slug = '' } = useParams()
  const navigate = useNavigate()
  const categories = useCategories()
  const { addToCart, pendingProductId } = useAddToCart()
  const [quantity, setQuantity] = useState(1)
  const product = useQuery({ queryKey: queryKeys.product(slug), queryFn: () => catalogApi.product(slug) })
  const p = product.data
  usePageTitle(p?.name)

  const similarQuery: ProductQuery = { categoryId: p?.categoryId, sort: 'rating', pageSize: 12 }
  const similar = useQuery({
    queryKey: queryKeys.products(similarQuery),
    queryFn: () => catalogApi.products(similarQuery),
    enabled: p !== undefined,
  })
  const recentlyViewed = useRecentlyViewed(p?.id)

  useEffect(() => {
    if (p) rememberViewed(p)
  }, [p])

  // A new product page starts again at quantity 1.
  const [lastSlug, setLastSlug] = useState(slug)
  if (slug !== lastSlug) {
    setLastSlug(slug)
    setQuantity(1)
  }

  if (product.isPending) return <DetailSkeleton />
  if (product.isError) {
    if (product.error instanceof ApiError && product.error.status === 404) {
      return (
        <EmptyState title="Product not found">
          <p>It may have been removed or the link is wrong.</p>
          <Link to="/products" className="btn-primary mt-4">
            Browse products
          </Link>
        </EmptyState>
      )
    }
    return <ErrorMessage error={product.error} onRetry={() => product.refetch()} />
  }

  const item = product.data
  const soldOut = item.stockQuantity === 0
  const maxQuantity = Math.min(MAX_PER_ORDER, item.stockQuantity)
  const adding = pendingProductId === item.id
  const saving = item.listPrice !== null ? item.listPrice - item.price : 0

  const category = findCategory(categories.data ?? [], item.categoryId)
  const crumbs: Crumb[] = [{ label: 'Home', to: '/' }]
  if (category?.parent) crumbs.push({ label: category.parent.name, to: `/products?categoryId=${category.parent.id}` })
  crumbs.push({ label: item.categoryName, to: `/products?categoryId=${item.categoryId}` })
  crumbs.push({ label: item.name })

  return (
    <div className="space-y-10">
      <div>
        <Breadcrumbs items={crumbs} />
        <div className="grid gap-8 lg:grid-cols-[1fr_1fr_20rem]">
          <ProductGallery src={item.imageUrl} alt={item.name} />

          <div className="space-y-4">
            {item.brand && (
              <Link to={`/products?brand=${encodeURIComponent(item.brand)}`} className="text-sm font-semibold text-brand-600 hover:underline">
                Visit the {item.brand} store
              </Link>
            )}
            <h1 className="text-2xl leading-tight font-bold text-slate-900 sm:text-3xl">{item.name}</h1>
            <a href="#reviews" className="inline-flex items-center gap-2 text-sm hover:underline">
              {item.reviewCount > 0 ? (
                <>
                  <span className="font-semibold">{item.ratingAverage.toFixed(1)}</span>
                  <StarRating value={item.ratingAverage} size={16} />
                  <span className="text-brand-600">
                    {item.reviewCount} {item.reviewCount === 1 ? 'review' : 'reviews'}
                  </span>
                </>
              ) : (
                <span className="text-brand-600">No reviews yet — be the first</span>
              )}
            </a>
            <div className="border-y border-slate-200 py-4">
              <Price price={item.price} listPrice={item.listPrice} size="lg" />
              {saving > 0 && (
                <p className="mt-1 text-sm font-medium text-emerald-700">
                  You save {formatPrice(saving)} ({discountPercent(item.price, item.listPrice)}%)
                </p>
              )}
              <p className="mt-1 text-xs text-slate-500">Prices include VAT. Free shipping.</p>
            </div>
            <div>
              <h2 className="mb-2 font-semibold text-slate-900">About this item</h2>
              <p className="leading-relaxed text-slate-700">{item.description}</p>
            </div>
            <dl className="grid grid-cols-[8rem_1fr] gap-y-1.5 rounded-xl bg-slate-50 p-4 text-sm">
              {item.brand && (
                <>
                  <dt className="text-slate-500">Brand</dt>
                  <dd className="font-medium">{item.brand}</dd>
                </>
              )}
              <dt className="text-slate-500">Category</dt>
              <dd className="font-medium">{item.categoryName}</dd>
              <dt className="text-slate-500">Item code</dt>
              <dd className="font-mono text-xs leading-5">{item.slug}</dd>
            </dl>
          </div>

          <aside className="card h-fit space-y-4 p-5 lg:sticky lg:top-36" aria-label="Buy box">
            <Price price={item.price} listPrice={item.listPrice} />
            <div className="flex items-start gap-2 text-sm text-slate-700">
              <TruckIcon size={20} className="mt-0.5 shrink-0 text-brand-600" />
              <p>
                <span className="font-semibold">Free delivery</span>{' '}
                {soldOut ? 'when back in stock' : <>by {formatWeekdayDate(estimateDelivery(new Date()))}</>}
              </p>
            </div>
            <p className={`text-lg font-semibold ${soldOut ? 'text-red-600' : item.stockQuantity <= LOW_STOCK ? 'text-amber-700' : 'text-emerald-700'}`}>
              {soldOut ? 'Currently unavailable' : item.stockQuantity <= LOW_STOCK ? `Only ${item.stockQuantity} left in stock` : 'In stock'}
            </p>
            {!soldOut && (
              <div className="flex items-center gap-3">
                <span className="text-sm text-slate-600">Quantity</span>
                <QuantityStepper value={quantity} max={maxQuantity} onChange={setQuantity} />
              </div>
            )}
            <div className="space-y-2">
              <button type="button" className="btn-accent h-12 w-full text-base" disabled={soldOut || adding} onClick={() => addToCart(item, quantity)}>
                <CartIcon size={20} /> {adding ? 'Adding…' : 'Add to cart'}
              </button>
              <button
                type="button"
                className="btn-primary h-12 w-full text-base"
                disabled={soldOut || adding}
                onClick={() => addToCart(item, quantity, () => navigate('/checkout'))}
              >
                Buy now
              </button>
              <div className="flex justify-center">
                <FavoriteButton productId={item.id} productName={item.name} variant="button" />
              </div>
            </div>
            <ul className="space-y-2 border-t border-slate-100 pt-4 text-sm text-slate-600">
              <li className="flex items-center gap-2">
                <ReturnIcon size={18} className="text-slate-400" /> 14-day free returns
              </li>
              <li className="flex items-center gap-2">
                <ShieldIcon size={18} className="text-slate-400" /> Secure payment
              </li>
              <li className="flex items-center gap-2">
                <CheckIcon size={18} className="text-slate-400" /> Sold and shipped by ShopFlow
              </li>
            </ul>
          </aside>
        </div>
      </div>

      <ProductRow
        title="Similar products"
        subtitle={`More from ${item.categoryName}`}
        products={similar.data?.items.filter((other) => other.id !== item.id)}
        isLoading={similar.isPending}
        seeAllTo={`/products?categoryId=${item.categoryId}`}
      />

      <ReviewsSection slug={item.slug} />

      {recentlyViewed.length > 0 && <ProductRow title="Your browsing history" products={recentlyViewed} />}
    </div>
  )
}
