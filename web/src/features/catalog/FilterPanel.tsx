import { useState, type ReactNode } from 'react'
import { useQuery } from '@tanstack/react-query'
import { catalogApi } from '../../api/endpoints'
import { ChevronDownIcon } from '../../components/Icons'
import { StarRating } from '../../components/StarRating'
import { formatPrice } from '../../lib/format'
import { queryKeys } from '../../lib/queryKeys'
import type { Category, ProductQuery } from '../../types/api'
import type { FilterChange } from './productFilters'

interface FilterPanelProps {
  query: ProductQuery
  categories: Category[]
  onChange: (change: FilterChange) => void
}

const priceRanges: { label: string; min?: number; max?: number }[] = [
  { label: `Under ${formatPrice(500)}`, max: 500 },
  { label: `${formatPrice(500)} – ${formatPrice(2000)}`, min: 500, max: 2000 },
  { label: `${formatPrice(2000)} – ${formatPrice(10000)}`, min: 2000, max: 10000 },
  { label: `Over ${formatPrice(10000)}`, min: 10000 },
]

const BRANDS_COLLAPSED = 6

function Section({ title, children, defaultOpen = true }: { title: string; children: ReactNode; defaultOpen?: boolean }) {
  const [open, setOpen] = useState(defaultOpen)
  return (
    <section className="border-b border-slate-100 py-4 first:pt-0 last:border-0">
      <button type="button" onClick={() => setOpen((o) => !o)} aria-expanded={open} className="flex w-full items-center justify-between text-left text-sm font-semibold text-slate-900">
        {title}
        <ChevronDownIcon size={16} className={`text-slate-400 transition ${open ? 'rotate-180' : ''}`} />
      </button>
      {open && <div className="mt-3">{children}</div>}
    </section>
  )
}

const optionClass = (selected: boolean) =>
  `block w-full rounded-md px-2 py-1 text-left text-sm transition ${selected ? 'bg-brand-50 font-semibold text-brand-700' : 'text-slate-600 hover:bg-slate-50 hover:text-slate-900'}`

/** Filter sidebar of the product list (also shown in the mobile filter drawer). */
export function FilterPanel({ query, categories, onChange }: FilterPanelProps) {
  const brands = useQuery({
    queryKey: queryKeys.brands(query.categoryId, query.search),
    queryFn: () => catalogApi.brands(query.categoryId, query.search),
    staleTime: 5 * 60_000,
  })
  const [showAllBrands, setShowAllBrands] = useState(false)
  const [minPrice, setMinPrice] = useState(query.minPrice?.toString() ?? '')
  const [maxPrice, setMaxPrice] = useState(query.maxPrice?.toString() ?? '')

  // When the URL changes (a chip removed, "clear all"), show the new values in the inputs.
  const [lastPrices, setLastPrices] = useState([query.minPrice, query.maxPrice])
  if (lastPrices[0] !== query.minPrice || lastPrices[1] !== query.maxPrice) {
    setLastPrices([query.minPrice, query.maxPrice])
    setMinPrice(query.minPrice?.toString() ?? '')
    setMaxPrice(query.maxPrice?.toString() ?? '')
  }

  const selectedBrands = query.brand ?? []
  const toggleBrand = (name: string) =>
    onChange({ brand: selectedBrands.includes(name) ? selectedBrands.filter((b) => b !== name) : [...selectedBrands, name] })

  const brandList = brands.data ?? []
  const visibleBrands = showAllBrands ? brandList : brandList.slice(0, BRANDS_COLLAPSED)

  return (
    <div>
      <Section title="Category">
        <ul className="space-y-0.5">
          <li>
            <button type="button" className={optionClass(!query.categoryId)} onClick={() => onChange({ categoryId: undefined })}>
              All categories
            </button>
          </li>
          {categories.map((category) => {
            const expanded = query.categoryId === category.id || category.children.some((c) => c.id === query.categoryId)
            return (
              <li key={category.id}>
                <button type="button" className={optionClass(query.categoryId === category.id)} onClick={() => onChange({ categoryId: category.id })}>
                  {category.name}
                </button>
                {expanded && category.children.length > 0 && (
                  <ul className="mt-0.5 ml-3 space-y-0.5 border-l border-slate-200 pl-2">
                    {category.children.map((child) => (
                      <li key={child.id}>
                        <button type="button" className={optionClass(query.categoryId === child.id)} onClick={() => onChange({ categoryId: child.id })}>
                          {child.name}
                        </button>
                      </li>
                    ))}
                  </ul>
                )}
              </li>
            )
          })}
        </ul>
      </Section>

      {brandList.length > 0 && (
        <Section title="Brand">
          <ul className="space-y-1.5">
            {visibleBrands.map((brand) => (
              <li key={brand.name}>
                <label className="flex cursor-pointer items-center gap-2 text-sm text-slate-700">
                  <input
                    type="checkbox"
                    className="h-4 w-4 rounded border-slate-300 accent-brand-600"
                    checked={selectedBrands.includes(brand.name)}
                    onChange={() => toggleBrand(brand.name)}
                  />
                  <span className="flex-1">{brand.name}</span>
                  <span className="text-xs text-slate-400">{brand.productCount}</span>
                </label>
              </li>
            ))}
          </ul>
          {brandList.length > BRANDS_COLLAPSED && (
            <button type="button" className="mt-2 text-sm font-medium text-brand-600 hover:underline" onClick={() => setShowAllBrands((s) => !s)}>
              {showAllBrands ? 'Show less' : `Show all ${brandList.length} brands`}
            </button>
          )}
        </Section>
      )}

      <Section title="Price">
        <ul className="mb-3 space-y-0.5">
          {priceRanges.map((range) => {
            const selected = query.minPrice === range.min && query.maxPrice === range.max
            return (
              <li key={range.label}>
                <button
                  type="button"
                  className={optionClass(selected)}
                  onClick={() => onChange(selected ? { minPrice: undefined, maxPrice: undefined } : { minPrice: range.min?.toString(), maxPrice: range.max?.toString() })}
                >
                  {range.label}
                </button>
              </li>
            )
          })}
        </ul>
        <form
          className="flex items-center gap-2"
          onSubmit={(e) => {
            e.preventDefault()
            onChange({ minPrice: minPrice || undefined, maxPrice: maxPrice || undefined })
          }}
        >
          <input type="number" min={0} inputMode="numeric" placeholder="Min" aria-label="Minimum price" className="input px-2 py-1.5" value={minPrice} onChange={(e) => setMinPrice(e.target.value)} />
          <span className="text-slate-400">–</span>
          <input type="number" min={0} inputMode="numeric" placeholder="Max" aria-label="Maximum price" className="input px-2 py-1.5" value={maxPrice} onChange={(e) => setMaxPrice(e.target.value)} />
          <button type="submit" className="btn-secondary px-3 py-1.5">
            Go
          </button>
        </form>
      </Section>

      <Section title="Customer rating">
        <ul className="space-y-0.5">
          {[4, 3, 2].map((stars) => (
            <li key={stars}>
              <button
                type="button"
                className={`${optionClass(query.minRating === stars)} flex items-center gap-2`}
                onClick={() => onChange({ minRating: query.minRating === stars ? undefined : String(stars) })}
                aria-pressed={query.minRating === stars}
              >
                <StarRating value={stars} size={14} /> & up
              </button>
            </li>
          ))}
        </ul>
      </Section>

      <Section title="Availability & offers">
        <div className="space-y-2">
          <label className="flex cursor-pointer items-center gap-2 text-sm text-slate-700">
            <input type="checkbox" className="h-4 w-4 accent-brand-600" checked={query.inStock ?? false} onChange={(e) => onChange({ inStock: e.target.checked ? 'true' : undefined })} />
            In stock only
          </label>
          <label className="flex cursor-pointer items-center gap-2 text-sm text-slate-700">
            <input type="checkbox" className="h-4 w-4 accent-brand-600" checked={query.onSale ?? false} onChange={(e) => onChange({ onSale: e.target.checked ? 'true' : undefined })} />
            On sale
          </label>
        </div>
      </Section>
    </div>
  )
}
