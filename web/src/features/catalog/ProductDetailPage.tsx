import { useState } from 'react'
import { useQuery } from '@tanstack/react-query'
import { Link, useNavigate, useParams } from 'react-router'
import { catalogApi } from '../../api/endpoints'
import { ProductImage } from '../../components/ProductImage'
import { ErrorMessage, Spinner } from '../../components/States'
import { errorMessage } from '../../lib/errors'
import { formatPrice } from '../../lib/format'
import { queryKeys } from '../../lib/queryKeys'
import { useAuth } from '../auth/AuthContext'
import { useCartMutations } from '../cart/useCart'

export function ProductDetailPage() {
  const { slug = '' } = useParams()
  const { user } = useAuth()
  const navigate = useNavigate()
  const { add } = useCartMutations()
  const [quantity, setQuantity] = useState(1)
  const product = useQuery({ queryKey: queryKeys.product(slug), queryFn: () => catalogApi.product(slug) })

  if (product.isPending) return <Spinner />
  if (product.isError) return <ErrorMessage error={product.error} onRetry={() => product.refetch()} />

  const p = product.data
  const outOfStock = p.stockQuantity === 0

  const addToCart = () => {
    if (!user) {
      navigate('/login', { state: { from: `/products/${slug}` } })
      return
    }
    add.mutate({ productId: p.id, quantity })
  }

  return (
    <div>
      <nav className="mb-4 text-sm text-slate-500">
        <Link to="/products" className="hover:underline">
          Products
        </Link>{' '}
        /{' '}
        <Link to={`/products?categoryId=${p.categoryId}`} className="hover:underline">
          {p.categoryName}
        </Link>
      </nav>
      <div className="grid gap-8 md:grid-cols-2">
        <ProductImage src={p.imageUrl} alt={p.name} className="card aspect-square w-full" />
        <div className="space-y-5">
          <h1 className="text-3xl font-bold">{p.name}</h1>
          <p className="text-2xl font-semibold text-brand-700">{formatPrice(p.price)}</p>
          <p className="leading-relaxed text-slate-600">{p.description}</p>
          <p className={`text-sm font-medium ${outOfStock ? 'text-red-600' : 'text-emerald-700'}`}>
            {outOfStock ? 'Out of stock' : `${p.stockQuantity} in stock`}
          </p>
          <div className="flex items-end gap-3">
            <div>
              <label htmlFor="quantity" className="label">
                Quantity
              </label>
              <input
                id="quantity"
                type="number"
                min={1}
                max={Math.max(1, Math.min(100, p.stockQuantity))}
                value={quantity}
                onChange={(e) => setQuantity(Math.max(1, Number(e.target.value) || 1))}
                className="input w-24"
                disabled={outOfStock}
              />
            </div>
            <button type="button" className="btn-primary" onClick={addToCart} disabled={outOfStock || add.isPending}>
              {add.isPending ? 'Adding…' : 'Add to cart'}
            </button>
          </div>
          {add.isSuccess && (
            <p role="status" className="text-sm text-emerald-700">
              Added to your cart.{' '}
              <Link to="/cart" className="font-medium underline">
                View cart
              </Link>
            </p>
          )}
          {add.isError && <p role="alert" className="text-sm text-red-600">{errorMessage(add.error)}</p>}
        </div>
      </div>
    </div>
  )
}
