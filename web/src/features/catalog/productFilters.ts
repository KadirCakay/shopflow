import type { Category, ProductQuery, ProductSort } from '../../types/api'

// The product list keeps every filter in the URL, so a filtered page can be bookmarked, shared and
// navigated with the back button. These helpers convert between the URL and the API query.

export const PAGE_SIZE = 24

export const sortOptions: { value: ProductSort; label: string }[] = [
  { value: 'newest', label: 'Newest arrivals' },
  { value: 'rating', label: 'Customer rating' },
  { value: 'discount', label: 'Biggest discount' },
  { value: 'price_asc', label: 'Price: low to high' },
  { value: 'price_desc', label: 'Price: high to low' },
  { value: 'name_asc', label: 'Name: A–Z' },
]

const sortValues = new Set<string>(['newest', 'price_asc', 'price_desc', 'name_asc', 'name_desc', 'rating', 'discount'])

const toNumber = (value: string | null) => (value !== null && value.trim() !== '' && !Number.isNaN(Number(value)) ? Number(value) : undefined)

export function parseProductQuery(params: URLSearchParams): ProductQuery {
  const sort = params.get('sort')
  const brands = params.getAll('brand').filter(Boolean)
  const minRating = toNumber(params.get('minRating'))
  return {
    search: params.get('search') || undefined,
    categoryId: params.get('categoryId') || undefined,
    minPrice: toNumber(params.get('minPrice')),
    maxPrice: toNumber(params.get('maxPrice')),
    brand: brands.length > 0 ? brands : undefined,
    minRating: minRating !== undefined && minRating >= 1 && minRating <= 5 ? minRating : undefined,
    inStock: params.get('inStock') === 'true' || undefined,
    onSale: params.get('onSale') === 'true' || undefined,
    sort: sort && sortValues.has(sort) ? (sort as ProductSort) : 'newest',
    page: Math.max(1, toNumber(params.get('page')) ?? 1),
    pageSize: PAGE_SIZE,
  }
}

export type FilterChange = Partial<Record<'search' | 'categoryId' | 'minPrice' | 'maxPrice' | 'minRating' | 'inStock' | 'onSale' | 'sort' | 'page', string | undefined>> & {
  brand?: string[]
}

/** Applies changes to the URL parameters. Any change other than the page itself goes back to page 1. */
export function applyFilterChange(params: URLSearchParams, changes: FilterChange): URLSearchParams {
  const next = new URLSearchParams(params)
  for (const [key, value] of Object.entries(changes)) {
    next.delete(key)
    if (Array.isArray(value)) value.forEach((v) => next.append(key, v))
    else if (value) next.set(key, value)
  }
  if (!('page' in changes)) next.delete('page')
  return next
}

export interface CategoryMatch {
  category: Category
  parent: Category | null
}

export function findCategory(tree: Category[], id: string | undefined): CategoryMatch | null {
  if (!id) return null
  for (const category of tree) {
    if (category.id === id) return { category, parent: null }
    const child = category.children.find((c) => c.id === id)
    if (child) return { category: child, parent: category }
  }
  return null
}

export interface ActiveFilter {
  key: string
  label: string
  change: FilterChange
}

/** The filters currently applied, as removable chips ("Brand: Voltix ×"). */
export function activeFilters(query: ProductQuery, tree: Category[], formatPrice: (n: number) => string): ActiveFilter[] {
  const chips: ActiveFilter[] = []
  if (query.search) chips.push({ key: 'search', label: `“${query.search}”`, change: { search: undefined } })
  const category = findCategory(tree, query.categoryId)
  if (category) chips.push({ key: 'category', label: category.category.name, change: { categoryId: undefined } })
  for (const brand of query.brand ?? []) {
    chips.push({ key: `brand-${brand}`, label: brand, change: { brand: (query.brand ?? []).filter((b) => b !== brand) } })
  }
  const { minPrice, maxPrice } = query
  if (minPrice !== undefined || maxPrice !== undefined) {
    const label =
      minPrice !== undefined && maxPrice !== undefined
        ? `${formatPrice(minPrice)} – ${formatPrice(maxPrice)}`
        : minPrice !== undefined
          ? `Over ${formatPrice(minPrice)}`
          : `Under ${formatPrice(maxPrice ?? 0)}`
    chips.push({ key: 'price', label, change: { minPrice: undefined, maxPrice: undefined } })
  }
  if (query.minRating) chips.push({ key: 'rating', label: `${query.minRating}★ & up`, change: { minRating: undefined } })
  if (query.inStock) chips.push({ key: 'inStock', label: 'In stock', change: { inStock: undefined } })
  if (query.onSale) chips.push({ key: 'onSale', label: 'On sale', change: { onSale: undefined } })
  return chips
}
