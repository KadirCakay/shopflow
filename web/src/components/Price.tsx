import { discountPercent, formatPrice } from '../lib/format'

interface PriceProps {
  price: number
  listPrice: number | null
  size?: 'sm' | 'lg'
}

/** Current price, with the struck-through list price and the discount when the product is on sale. */
export function Price({ price, listPrice, size = 'sm' }: PriceProps) {
  const discount = discountPercent(price, listPrice)
  const large = size === 'lg'
  return (
    <div className={`flex flex-wrap items-baseline ${large ? 'gap-x-3 gap-y-1' : 'gap-x-2'}`}>
      <span className={`font-bold ${large ? 'text-3xl' : 'text-lg'} ${discount > 0 ? 'text-accent-700' : 'text-slate-900'}`}>
        {formatPrice(price)}
      </span>
      {discount > 0 && listPrice !== null && (
        <>
          <span className={`text-slate-400 line-through ${large ? 'text-lg' : 'text-xs'}`}>
            <span className="sr-only">Was </span>
            {formatPrice(listPrice)}
          </span>
          {large && <span className="rounded-md bg-accent-100 px-2 py-0.5 text-sm font-semibold text-accent-700">{discount}% off</span>}
        </>
      )}
    </div>
  )
}

export function DiscountBadge({ price, listPrice }: { price: number; listPrice: number | null }) {
  const discount = discountPercent(price, listPrice)
  if (discount === 0) return null
  return <span className="rounded-md bg-accent-500 px-2 py-0.5 text-xs font-bold text-white shadow-sm">-{discount}%</span>
}
