import { Link } from 'react-router'
import { ProductImage } from '../../components/ProductImage'
import { EmptyState, ErrorMessage, Spinner } from '../../components/States'
import { errorMessage } from '../../lib/errors'
import { formatPrice } from '../../lib/format'
import { useAuth } from '../auth/AuthContext'
import { useCart, useCartMutations } from './useCart'

export function CartPage() {
  const { user } = useAuth()
  const cart = useCart()
  const { update, remove, clear } = useCartMutations()
  const mutationError = update.error ?? remove.error ?? clear.error

  if (!user) {
    return (
      <EmptyState title="Sign in to see your cart">
        <Link to="/login" state={{ from: '/cart' }} className="btn-primary mt-2">
          Sign in
        </Link>
      </EmptyState>
    )
  }
  if (cart.isPending) return <Spinner />
  if (cart.isError) return <ErrorMessage error={cart.error} onRetry={() => cart.refetch()} />
  if (cart.data.items.length === 0) {
    return (
      <EmptyState title="Your cart is empty">
        <Link to="/products" className="btn-primary mt-2">
          Start shopping
        </Link>
      </EmptyState>
    )
  }

  const { items, subtotal, hasUnavailableItems } = cart.data
  return (
    <div className="grid gap-8 lg:grid-cols-[1fr_20rem]">
      <section>
        <div className="mb-4 flex items-center justify-between">
          <h1 className="text-2xl font-bold">Your cart</h1>
          <button type="button" className="text-sm text-slate-500 hover:text-red-600" onClick={() => clear.mutate()} disabled={clear.isPending}>
            Empty cart
          </button>
        </div>
        {mutationError && <p role="alert" className="mb-3 text-sm text-red-600">{errorMessage(mutationError)}</p>}
        <ul className="card divide-y divide-slate-100">
          {items.map((item) => (
            <li key={item.productId} className="flex gap-4 p-4">
              <ProductImage src={item.imageUrl} alt={item.name} className="h-20 w-20 shrink-0 rounded-lg" />
              <div className="flex flex-1 flex-col gap-1">
                <Link to={`/products/${item.slug}`} className="font-medium hover:text-brand-700">
                  {item.name}
                </Link>
                <span className="text-sm text-slate-500">{formatPrice(item.unitPrice)} each</span>
                {!item.isAvailable && (
                  <span className="text-xs font-medium text-red-600">
                    {item.stockQuantity === 0 ? 'No longer available' : `Only ${item.stockQuantity} in stock`} — update or remove it.
                  </span>
                )}
                <div className="mt-auto flex items-center gap-3">
                  <label className="sr-only" htmlFor={`qty-${item.productId}`}>
                    Quantity
                  </label>
                  <select
                    id={`qty-${item.productId}`}
                    className="input w-20 py-1"
                    value={item.quantity}
                    onChange={(e) => update.mutate({ productId: item.productId, quantity: Number(e.target.value) })}
                  >
                    {Array.from({ length: Math.max(item.quantity, Math.min(10, item.stockQuantity)) }, (_, i) => i + 1).map((n) => (
                      <option key={n} value={n}>
                        {n}
                      </option>
                    ))}
                  </select>
                  <button type="button" className="text-sm text-slate-500 hover:text-red-600" onClick={() => remove.mutate(item.productId)}>
                    Remove
                  </button>
                </div>
              </div>
              <span className="font-semibold">{formatPrice(item.lineTotal)}</span>
            </li>
          ))}
        </ul>
      </section>
      <aside className="card h-fit space-y-4 p-5">
        <h2 className="font-semibold">Summary</h2>
        <div className="flex justify-between text-sm">
          <span>Subtotal</span>
          <span className="font-semibold">{formatPrice(subtotal)}</span>
        </div>
        <div className="flex justify-between text-sm text-slate-500">
          <span>Shipping</span>
          <span>Free</span>
        </div>
        {hasUnavailableItems ? (
          <p className="text-sm text-red-600">Fix the highlighted items before checking out.</p>
        ) : (
          <Link to="/checkout" className="btn-primary w-full">
            Proceed to checkout
          </Link>
        )}
      </aside>
    </div>
  )
}
