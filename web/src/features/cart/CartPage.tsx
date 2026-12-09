import { useQuery } from '@tanstack/react-query'
import { Link } from 'react-router'
import { catalogApi } from '../../api/endpoints'
import { CartIcon, HeartIcon, ShieldIcon, TrashIcon } from '../../components/Icons'
import { ProductImage } from '../../components/ProductImage'
import { QuantityStepper } from '../../components/QuantityStepper'
import { Skeleton } from '../../components/Skeleton'
import { ErrorMessage } from '../../components/States'
import { usePageTitle } from '../../hooks/usePageTitle'
import { errorMessage } from '../../lib/errors'
import { formatPrice } from '../../lib/format'
import { queryKeys } from '../../lib/queryKeys'
import type { ProductQuery } from '../../types/api'
import { useAuth } from '../auth/AuthContext'
import { ProductRow } from '../catalog/ProductRow'
import { useToggleFavorite } from '../favorites/useFavorites'
import { useCart, useCartMutations } from './useCart'

const MAX_PER_LINE = 10
const recommendationsQuery: ProductQuery = { sort: 'rating', minRating: 4, pageSize: 12 }

function Recommendations({ title }: { title: string }) {
  const products = useQuery({ queryKey: queryKeys.products(recommendationsQuery), queryFn: () => catalogApi.products(recommendationsQuery) })
  return <ProductRow title={title} products={products.data?.items} isLoading={products.isPending} />
}

function EmptyCart({ signedIn }: { signedIn: boolean }) {
  return (
    <div className="space-y-10">
      <div className="card flex flex-col items-center gap-4 px-6 py-14 text-center">
        <span className="flex h-20 w-20 items-center justify-center rounded-full bg-brand-50 text-brand-500">
          <CartIcon size={40} />
        </span>
        <div>
          <h1 className="text-2xl font-bold">Your cart is empty</h1>
          <p className="mt-1 text-slate-500">{signedIn ? 'Find something you love and add it here.' : 'Sign in to see the items you added before.'}</p>
        </div>
        <div className="flex flex-wrap justify-center gap-2">
          {!signedIn && (
            <Link to="/login" state={{ from: '/cart' }} className="btn-accent px-6">
              Sign in
            </Link>
          )}
          <Link to="/products?onSale=true&sort=discount" className={signedIn ? 'btn-accent px-6' : 'btn-secondary px-6'}>
            See today's deals
          </Link>
        </div>
      </div>
      <Recommendations title="Customers love these" />
    </div>
  )
}

export function CartPage() {
  usePageTitle('Shopping cart')
  const { user } = useAuth()
  const cart = useCart()
  const { update, remove, clear } = useCartMutations()
  const toggleFavorite = useToggleFavorite()
  const mutationError = update.error ?? remove.error ?? clear.error

  if (!user) return <EmptyCart signedIn={false} />
  if (cart.isPending) {
    return (
      <div className="grid gap-6 lg:grid-cols-[1fr_22rem]" role="status" aria-label="Loading cart">
        <Skeleton className="h-72 rounded-xl" />
        <Skeleton className="h-56 rounded-xl" />
      </div>
    )
  }
  if (cart.isError) return <ErrorMessage error={cart.error} onRetry={() => cart.refetch()} />
  if (cart.data.items.length === 0) return <EmptyCart signedIn />

  const { items, subtotal, savings, totalQuantity, hasUnavailableItems } = cart.data

  return (
    <div className="space-y-10">
      <div className="grid gap-6 lg:grid-cols-[1fr_22rem]">
        <section className="card p-4 sm:p-6">
          <div className="flex items-end justify-between border-b border-slate-200 pb-4">
            <h1 className="text-2xl font-bold">
              Shopping cart <span className="text-base font-normal text-slate-500">({totalQuantity} items)</span>
            </h1>
            <button type="button" className="text-sm text-slate-500 hover:text-red-600 hover:underline" onClick={() => clear.mutate()} disabled={clear.isPending}>
              Empty cart
            </button>
          </div>
          {mutationError && (
            <p role="alert" className="mt-3 text-sm text-red-600">
              {errorMessage(mutationError)}
            </p>
          )}
          <ul className="divide-y divide-slate-100">
            {items.map((item) => (
              <li key={item.productId} className="flex gap-4 py-5">
                <Link to={`/products/${item.slug}`} className="shrink-0">
                  <ProductImage src={item.imageUrl} alt={item.name} className="h-24 w-24 rounded-lg sm:h-32 sm:w-32" />
                </Link>
                <div className="flex min-w-0 flex-1 flex-col gap-1">
                  <div className="flex items-start justify-between gap-3">
                    <Link to={`/products/${item.slug}`} className="font-medium text-slate-900 hover:text-brand-700">
                      {item.name}
                    </Link>
                    <span className="text-lg font-bold whitespace-nowrap">{formatPrice(item.lineTotal)}</span>
                  </div>
                  <div className="flex items-baseline gap-2 text-sm">
                    <span className="text-slate-600">{formatPrice(item.unitPrice)} each</span>
                    {item.listPrice !== null && <span className="text-xs text-slate-400 line-through">{formatPrice(item.listPrice)}</span>}
                  </div>
                  {item.isAvailable ? (
                    <span className="text-xs font-medium text-emerald-700">In stock</span>
                  ) : (
                    <span className="text-xs font-semibold text-red-600">
                      {item.stockQuantity === 0 ? 'No longer available — please remove it.' : `Only ${item.stockQuantity} in stock — lower the quantity.`}
                    </span>
                  )}
                  <div className="mt-auto flex flex-wrap items-center gap-x-4 gap-y-2 pt-2">
                    <QuantityStepper
                      size="sm"
                      label={`Quantity of ${item.name}`}
                      value={item.quantity}
                      max={Math.max(item.quantity, Math.min(MAX_PER_LINE, item.stockQuantity))}
                      onChange={(quantity) => quantity !== item.quantity && update.mutate({ productId: item.productId, quantity })}
                      disabled={update.isPending}
                    />
                    <button type="button" className="flex items-center gap-1 text-sm text-slate-500 hover:text-red-600" onClick={() => remove.mutate(item.productId)}>
                      <TrashIcon size={16} /> Remove
                    </button>
                    <button
                      type="button"
                      className="flex items-center gap-1 text-sm text-slate-500 hover:text-brand-700"
                      onClick={() => {
                        toggleFavorite(item.productId, true)
                        remove.mutate(item.productId)
                      }}
                    >
                      <HeartIcon size={16} /> Save for later
                    </button>
                  </div>
                </div>
              </li>
            ))}
          </ul>
        </section>

        <aside className="card h-fit space-y-4 p-5 lg:sticky lg:top-36" aria-label="Order summary">
          <h2 className="text-lg font-semibold">Order summary</h2>
          <dl className="space-y-2 text-sm">
            <div className="flex justify-between">
              <dt className="text-slate-600">Items ({totalQuantity})</dt>
              <dd>{formatPrice(subtotal + savings)}</dd>
            </div>
            {savings > 0 && (
              <div className="flex justify-between text-emerald-700">
                <dt>Discounts</dt>
                <dd>−{formatPrice(savings)}</dd>
              </div>
            )}
            <div className="flex justify-between">
              <dt className="text-slate-600">Shipping</dt>
              <dd className="font-medium text-emerald-700">Free</dd>
            </div>
            <div className="flex justify-between border-t border-slate-200 pt-3 text-lg font-bold">
              <dt>Total</dt>
              <dd>{formatPrice(subtotal)}</dd>
            </div>
          </dl>
          {savings > 0 && <p className="rounded-lg bg-emerald-50 px-3 py-2 text-sm font-medium text-emerald-800">You save {formatPrice(savings)} on this order!</p>}
          {hasUnavailableItems ? (
            <p role="alert" className="rounded-lg bg-red-50 p-3 text-sm text-red-700">
              Some items are no longer available in the quantity you chose. Update them to continue.
            </p>
          ) : (
            <Link to="/checkout" className="btn-accent h-12 w-full text-base">
              Proceed to checkout
            </Link>
          )}
          <p className="flex items-center justify-center gap-1.5 text-xs text-slate-500">
            <ShieldIcon size={14} /> Secure checkout · Free 14-day returns
          </p>
        </aside>
      </div>

      <Recommendations title="You might also like" />
    </div>
  )
}
