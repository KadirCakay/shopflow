import { Link } from 'react-router'
import { CartIcon } from '../../components/Icons'
import { DiscountBadge, Price } from '../../components/Price'
import { ProductImage } from '../../components/ProductImage'
import { StarRating } from '../../components/StarRating'
import type { ProductListItem } from '../../types/api'
import { useAddToCart } from '../cart/useAddToCart'
import { FavoriteButton } from '../favorites/FavoriteButton'

const LOW_STOCK = 5

export function ProductCard({ product }: { product: ProductListItem }) {
  const { addToCart, pendingProductId } = useAddToCart()
  const soldOut = product.stockQuantity === 0
  const adding = pendingProductId === product.id

  return (
    <article className="group card relative flex h-full flex-col overflow-hidden transition hover:-translate-y-0.5 hover:shadow-md">
      <Link to={`/products/${product.slug}`} className="flex flex-1 flex-col focus:outline-none focus-visible:ring-2 focus-visible:ring-brand-500">
        <div className="relative overflow-hidden bg-white">
          <ProductImage src={product.imageUrl} alt={product.name} className={`aspect-square w-full transition duration-300 group-hover:scale-105 ${soldOut ? 'opacity-60' : ''}`} />
          <div className="absolute top-2 left-2 flex flex-col items-start gap-1">
            <DiscountBadge price={product.price} listPrice={product.listPrice} />
            {soldOut && <span className="rounded-md bg-slate-800/90 px-2 py-0.5 text-xs font-semibold text-white">Sold out</span>}
          </div>
        </div>
        <div className="flex flex-1 flex-col gap-1 p-3">
          {product.brand && <span className="text-xs font-semibold tracking-wide text-slate-500 uppercase">{product.brand}</span>}
          <h3 className="line-clamp-2 min-h-10 text-sm font-medium text-slate-800 group-hover:text-brand-700">{product.name}</h3>
          {product.reviewCount > 0 ? (
            <StarRating value={product.ratingAverage} count={product.reviewCount} size={14} />
          ) : (
            <span className="text-xs text-slate-400">No reviews yet</span>
          )}
          <div className="mt-auto pt-1">
            <Price price={product.price} listPrice={product.listPrice} />
            {!soldOut && product.stockQuantity <= LOW_STOCK && (
              <p className="text-xs font-medium text-red-600">Only {product.stockQuantity} left</p>
            )}
          </div>
        </div>
      </Link>
      <div className="absolute top-2 right-2">
        <FavoriteButton productId={product.id} productName={product.name} />
      </div>
      <div className="px-3 pb-3">
        <button
          type="button"
          className="btn-secondary w-full border-brand-200 text-brand-700 hover:border-brand-600 hover:bg-brand-600 hover:text-white"
          disabled={soldOut || adding}
          onClick={() => addToCart(product)}
        >
          <CartIcon size={16} />
          {soldOut ? 'Out of stock' : adding ? 'Adding…' : 'Add to cart'}
        </button>
      </div>
    </article>
  )
}
