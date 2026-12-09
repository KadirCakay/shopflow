import { useEffect, useState } from 'react'
import { keepPreviousData, useQuery } from '@tanstack/react-query'
import { useSearchParams } from 'react-router'
import { catalogApi } from '../../api/endpoints'
import { Pagination } from '../../components/Pagination'
import { EmptyState, ErrorMessage, Spinner } from '../../components/States'
import { useDebouncedValue } from '../../hooks/useDebouncedValue'
import { queryKeys } from '../../lib/queryKeys'
import type { ProductQuery, ProductSort } from '../../types/api'
import { ProductCard } from './ProductCard'
import { flattenCategories, useCategories } from './useCategories'

const sortOptions: { value: ProductSort; label: string }[] = [
  { value: 'newest', label: 'Newest' },
  { value: 'price_asc', label: 'Price: low to high' },
  { value: 'price_desc', label: 'Price: high to low' },
  { value: 'name_asc', label: 'Name: A–Z' },
  { value: 'name_desc', label: 'Name: Z–A' },
]

const toNumber = (value: string | null) => (value && !Number.isNaN(Number(value)) ? Number(value) : undefined)

/** Product list. All filters live in the URL, so a filtered page can be bookmarked or shared. */
export function ProductListPage() {
  const [params, setParams] = useSearchParams()
  const categories = useCategories()

  const query: ProductQuery = {
    search: params.get('search') ?? undefined,
    categoryId: params.get('categoryId') ?? undefined,
    minPrice: toNumber(params.get('minPrice')),
    maxPrice: toNumber(params.get('maxPrice')),
    sort: (params.get('sort') as ProductSort | null) ?? 'newest',
    page: toNumber(params.get('page')) ?? 1,
    pageSize: 12,
  }

  const products = useQuery({
    queryKey: queryKeys.products(query),
    queryFn: () => catalogApi.products(query),
    placeholderData: keepPreviousData,
  })

  const update = (changes: Record<string, string | undefined>) => {
    const next = new URLSearchParams(params)
    for (const [key, value] of Object.entries(changes)) {
      if (value) next.set(key, value)
      else next.delete(key)
    }
    if (!('page' in changes)) next.delete('page') // any filter change goes back to page 1
    setParams(next)
  }

  // The search box updates the URL only after typing pauses.
  const [searchText, setSearchText] = useState(query.search ?? '')
  const debouncedSearch = useDebouncedValue(searchText)
  useEffect(() => {
    if ((params.get('search') ?? '') !== debouncedSearch) update({ search: debouncedSearch || undefined })
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [debouncedSearch])

  return (
    <div className="grid gap-8 lg:grid-cols-[16rem_1fr]">
      <aside className="card h-fit space-y-4 p-4">
        <div>
          <label htmlFor="search" className="label">
            Search
          </label>
          <input id="search" type="search" className="input" placeholder="e.g. laptop" value={searchText} onChange={(e) => setSearchText(e.target.value)} />
        </div>
        <div>
          <label htmlFor="category" className="label">
            Category
          </label>
          <select id="category" className="input" value={query.categoryId ?? ''} onChange={(e) => update({ categoryId: e.target.value || undefined })}>
            <option value="">All categories</option>
            {flattenCategories(categories.data ?? []).map((c) => (
              <option key={c.id} value={c.id}>
                {c.label}
              </option>
            ))}
          </select>
        </div>
        <div className="grid grid-cols-2 gap-2">
          <div>
            <label htmlFor="minPrice" className="label">
              Min ₺
            </label>
            <input
              id="minPrice"
              type="number"
              min={0}
              className="input"
              defaultValue={query.minPrice}
              onBlur={(e) => update({ minPrice: e.target.value || undefined })}
            />
          </div>
          <div>
            <label htmlFor="maxPrice" className="label">
              Max ₺
            </label>
            <input
              id="maxPrice"
              type="number"
              min={0}
              className="input"
              defaultValue={query.maxPrice}
              onBlur={(e) => update({ maxPrice: e.target.value || undefined })}
            />
          </div>
        </div>
        <button
          type="button"
          className="btn-secondary w-full"
          onClick={() => {
            setSearchText('')
            setParams(new URLSearchParams())
          }}
        >
          Clear filters
        </button>
      </aside>

      <section>
        <div className="mb-4 flex flex-wrap items-center justify-between gap-3">
          <h1 className="text-2xl font-bold">Products</h1>
          <div className="flex items-center gap-2">
            <label htmlFor="sort" className="text-sm text-slate-600">
              Sort
            </label>
            <select id="sort" className="input w-auto" value={query.sort} onChange={(e) => update({ sort: e.target.value })}>
              {sortOptions.map((o) => (
                <option key={o.value} value={o.value}>
                  {o.label}
                </option>
              ))}
            </select>
          </div>
        </div>

        {products.isPending ? (
          <Spinner />
        ) : products.isError ? (
          <ErrorMessage error={products.error} onRetry={() => products.refetch()} />
        ) : products.data.items.length === 0 ? (
          <EmptyState title="No products match your filters">Try a different search or clear the filters.</EmptyState>
        ) : (
          <>
            <p className="mb-3 text-sm text-slate-500">{products.data.totalCount} products</p>
            <div className={`grid grid-cols-2 gap-4 md:grid-cols-3 ${products.isPlaceholderData ? 'opacity-60' : ''}`}>
              {products.data.items.map((product) => (
                <ProductCard key={product.id} product={product} />
              ))}
            </div>
            <Pagination page={products.data.page} totalPages={products.data.totalPages} onChange={(page) => update({ page: String(page) })} />
          </>
        )}
      </section>
    </div>
  )
}
