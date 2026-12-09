import { useState } from 'react'
import { keepPreviousData, useQuery } from '@tanstack/react-query'
import { useSearchParams } from 'react-router'
import { catalogApi } from '../../api/endpoints'
import { Breadcrumbs, type Crumb } from '../../components/Breadcrumbs'
import { CloseIcon, FilterIcon } from '../../components/Icons'
import { Pagination } from '../../components/Pagination'
import { ProductGridSkeleton } from '../../components/Skeleton'
import { EmptyState, ErrorMessage } from '../../components/States'
import { usePageTitle } from '../../hooks/usePageTitle'
import { formatPrice } from '../../lib/format'
import { queryKeys } from '../../lib/queryKeys'
import { FilterPanel } from './FilterPanel'
import { ProductCard } from './ProductCard'
import { activeFilters, applyFilterChange, findCategory, parseProductQuery, sortOptions, type FilterChange } from './productFilters'
import { useCategories } from './useCategories'

const gridClass = 'grid grid-cols-2 gap-3 sm:gap-4 md:grid-cols-3 xl:grid-cols-4'

/** Product list. All filters live in the URL, so a filtered page can be bookmarked or shared. */
export function ProductListPage() {
  const [params, setParams] = useSearchParams()
  const categories = useCategories()
  const [filtersOpen, setFiltersOpen] = useState(false)
  const query = parseProductQuery(params)
  const tree = categories.data ?? []

  const products = useQuery({
    queryKey: queryKeys.products(query),
    queryFn: () => catalogApi.products(query),
    placeholderData: keepPreviousData,
  })

  const update = (change: FilterChange) => setParams(applyFilterChange(params, change))
  const changePage = (page: number) => {
    update({ page: String(page) })
    window.scrollTo({ top: 0, behavior: 'smooth' })
  }

  const category = findCategory(tree, query.categoryId)
  const title = query.search ? `Results for “${query.search}”` : query.onSale && !category ? "Today's deals" : (category?.category.name ?? 'All products')
  usePageTitle(title)

  const crumbs: Crumb[] = [{ label: 'Home', to: '/' }, { label: 'Products', to: '/products' }]
  if (category?.parent) crumbs.push({ label: category.parent.name, to: `/products?categoryId=${category.parent.id}` })
  if (category) crumbs.push({ label: category.category.name })
  if (query.search) crumbs.push({ label: `“${query.search}”` })

  const chips = activeFilters(query, tree, formatPrice)
  const clearAll = () => setParams(new URLSearchParams(query.sort && query.sort !== 'newest' ? { sort: query.sort } : {}))

  const panel = <FilterPanel query={query} categories={tree} onChange={update} />

  return (
    <div>
      <Breadcrumbs items={crumbs} />
      <div className="grid gap-6 lg:grid-cols-[15rem_1fr]">
        <aside className="hidden lg:block" aria-label="Filters">
          <div className="card sticky top-36 max-h-[calc(100vh-10rem)] overflow-y-auto p-4">{panel}</div>
        </aside>

        <section className="min-w-0">
          <div className="mb-4 flex flex-wrap items-center justify-between gap-3">
            <div>
              <h1 className="text-2xl font-bold text-slate-900">{title}</h1>
              {products.data && (
                <p className="text-sm text-slate-500">
                  {products.data.totalCount} {products.data.totalCount === 1 ? 'product' : 'products'}
                </p>
              )}
            </div>
            <div className="flex items-center gap-2">
              <button type="button" className="btn-secondary lg:hidden" onClick={() => setFiltersOpen(true)}>
                <FilterIcon size={16} /> Filters{chips.length > 0 && ` (${chips.length})`}
              </button>
              <label htmlFor="sort" className="hidden text-sm text-slate-600 sm:block">
                Sort by
              </label>
              <select id="sort" className="input w-auto py-2" value={query.sort} onChange={(e) => update({ sort: e.target.value })}>
                {sortOptions.map((o) => (
                  <option key={o.value} value={o.value}>
                    {o.label}
                  </option>
                ))}
              </select>
            </div>
          </div>

          {chips.length > 0 && (
            <div className="mb-4 flex flex-wrap items-center gap-2">
              {chips.map((chip) => (
                <button
                  key={chip.key}
                  type="button"
                  onClick={() => update(chip.change)}
                  className="flex items-center gap-1.5 rounded-full border border-brand-200 bg-brand-50 py-1 pr-2 pl-3 text-sm font-medium text-brand-700 hover:bg-brand-100"
                  aria-label={`Remove filter ${chip.label}`}
                >
                  {chip.label} <CloseIcon size={14} />
                </button>
              ))}
              <button type="button" onClick={clearAll} className="text-sm font-medium text-slate-500 hover:text-slate-800 hover:underline">
                Clear all
              </button>
            </div>
          )}

          {products.isPending ? (
            <ProductGridSkeleton count={8} className={gridClass} />
          ) : products.isError ? (
            <ErrorMessage error={products.error} onRetry={() => products.refetch()} />
          ) : products.data.items.length === 0 ? (
            <EmptyState title="No products match your filters">
              <p>Try removing a filter or searching for something else.</p>
              {chips.length > 0 && (
                <button type="button" className="btn-primary mt-4" onClick={clearAll}>
                  Clear all filters
                </button>
              )}
            </EmptyState>
          ) : (
            <>
              <div className={`${gridClass} transition-opacity ${products.isPlaceholderData ? 'opacity-60' : ''}`}>
                {products.data.items.map((product) => (
                  <ProductCard key={product.id} product={product} />
                ))}
              </div>
              <Pagination page={products.data.page} totalPages={products.data.totalPages} onChange={changePage} />
            </>
          )}
        </section>
      </div>

      {filtersOpen && (
        <div className="fixed inset-0 z-50 lg:hidden" role="dialog" aria-modal="true" aria-label="Filters">
          <div className="absolute inset-0 animate-fade-in bg-slate-900/50" onClick={() => setFiltersOpen(false)} />
          <div className="absolute inset-y-0 left-0 flex w-80 max-w-[85vw] animate-slide-in flex-col bg-white shadow-xl">
            <div className="flex items-center justify-between border-b border-slate-200 px-4 py-3">
              <span className="font-semibold">Filters</span>
              <button type="button" onClick={() => setFiltersOpen(false)} aria-label="Close filters" className="rounded p-1 hover:bg-slate-100">
                <CloseIcon />
              </button>
            </div>
            <div className="flex-1 overflow-y-auto p-4">{panel}</div>
            <div className="grid grid-cols-2 gap-2 border-t border-slate-200 p-3">
              <button type="button" className="btn-secondary" onClick={clearAll}>
                Clear all
              </button>
              <button type="button" className="btn-primary" onClick={() => setFiltersOpen(false)}>
                Show {products.data?.totalCount ?? ''} results
              </button>
            </div>
          </div>
        </div>
      )}
    </div>
  )
}
