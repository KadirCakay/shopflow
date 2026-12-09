import { Link } from 'react-router'
import { ProductImage } from '../../components/ProductImage'
import { formatPrice } from '../../lib/format'
import type { ProductListItem } from '../../types/api'

export function ProductCard({ product }: { product: ProductListItem }) {
  return (
    <Link to={`/products/${product.slug}`} className="card group flex flex-col overflow-hidden transition hover:-translate-y-0.5 hover:shadow-md">
      <ProductImage src={product.imageUrl} alt={product.name} className="aspect-square w-full" />
      <div className="flex flex-1 flex-col gap-1 p-4">
        <span className="text-xs text-slate-500">{product.categoryName}</span>
        <h3 className="line-clamp-2 font-medium text-slate-900 group-hover:text-brand-700">{product.name}</h3>
        <div className="mt-auto flex items-center justify-between pt-2">
          <span className="font-semibold">{formatPrice(product.price)}</span>
          {product.stockQuantity === 0 ? (
            <span className="text-xs font-medium text-red-600">Out of stock</span>
          ) : product.stockQuantity <= 5 ? (
            <span className="text-xs font-medium text-amber-600">Only {product.stockQuantity} left</span>
          ) : null}
        </div>
      </div>
    </Link>
  )
}
