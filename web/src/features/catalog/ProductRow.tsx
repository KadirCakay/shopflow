import { useRef, type ReactNode } from 'react'
import { Link } from 'react-router'
import { ChevronLeftIcon, ChevronRightIcon } from '../../components/Icons'
import { ProductCardSkeleton } from '../../components/Skeleton'
import type { ProductListItem } from '../../types/api'
import { ProductCard } from './ProductCard'

interface ProductRowProps {
  title: string
  subtitle?: string
  icon?: ReactNode
  products: ProductListItem[] | undefined
  isLoading?: boolean
  seeAllTo?: string
}

/** A titled, horizontally scrolling row of product cards with arrow buttons on wide screens. */
export function ProductRow({ title, subtitle, icon, products, isLoading, seeAllTo }: ProductRowProps) {
  const scroller = useRef<HTMLDivElement>(null)
  const scroll = (direction: 1 | -1) => scroller.current?.scrollBy({ left: direction * scroller.current.clientWidth * 0.8, behavior: 'smooth' })

  if (!isLoading && (!products || products.length === 0)) return null

  return (
    <section className="space-y-3" aria-label={title}>
      <div className="flex items-end justify-between gap-4">
        <div>
          <h2 className="flex items-center gap-2 text-xl font-bold text-slate-900">
            {icon}
            {title}
          </h2>
          {subtitle && <p className="text-sm text-slate-500">{subtitle}</p>}
        </div>
        <div className="flex items-center gap-2">
          {seeAllTo && (
            <Link to={seeAllTo} className="text-sm font-semibold whitespace-nowrap text-brand-600 hover:underline">
              See all
            </Link>
          )}
          <button type="button" onClick={() => scroll(-1)} className="hidden h-8 w-8 items-center justify-center rounded-full border border-slate-300 bg-white hover:bg-slate-50 md:flex" aria-label={`Scroll ${title} left`}>
            <ChevronLeftIcon size={16} />
          </button>
          <button type="button" onClick={() => scroll(1)} className="hidden h-8 w-8 items-center justify-center rounded-full border border-slate-300 bg-white hover:bg-slate-50 md:flex" aria-label={`Scroll ${title} right`}>
            <ChevronRightIcon size={16} />
          </button>
        </div>
      </div>
      <div ref={scroller} className="-mx-4 flex snap-x gap-4 overflow-x-auto scroll-smooth px-4 pb-2 scrollbar-none">
        {isLoading
          ? Array.from({ length: 5 }, (_, i) => (
              <div key={i} className="w-44 shrink-0 sm:w-52">
                <ProductCardSkeleton />
              </div>
            ))
          : (products ?? []).map((product) => (
              <div key={product.id} className="w-44 shrink-0 snap-start sm:w-52">
                <ProductCard product={product} />
              </div>
            ))}
      </div>
    </section>
  )
}
