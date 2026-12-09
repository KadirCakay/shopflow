import { useId, useRef, useState } from 'react'
import { useQuery } from '@tanstack/react-query'
import { useLocation, useNavigate, useSearchParams } from 'react-router'
import { catalogApi } from '../../api/endpoints'
import { useClickOutside } from '../../hooks/useClickOutside'
import { useDebouncedValue } from '../../hooks/useDebouncedValue'
import { formatPrice } from '../../lib/format'
import { queryKeys } from '../../lib/queryKeys'
import { SearchIcon } from '../Icons'
import { ProductImage } from '../ProductImage'

const MIN_TERM_LENGTH = 2
const SUGGESTION_COUNT = 6

/**
 * Header search with live suggestions (a combobox): typing shows matching products, arrow keys move through
 * them, Enter opens the highlighted product or the full results page.
 */
export function SearchBox() {
  const navigate = useNavigate()
  const location = useLocation()
  const [params] = useSearchParams()
  const urlSearch = location.pathname === '/products' ? (params.get('search') ?? '') : ''
  const [term, setTerm] = useState(urlSearch)
  const [open, setOpen] = useState(false)
  const [active, setActive] = useState(-1)
  const container = useRef<HTMLFormElement>(null)
  const listId = useId()

  // Keep the box in sync when the URL changes (back button, "clear filters").
  const [lastUrlSearch, setLastUrlSearch] = useState(urlSearch)
  if (urlSearch !== lastUrlSearch) {
    setLastUrlSearch(urlSearch)
    setTerm(urlSearch)
  }

  const debounced = useDebouncedValue(term.trim(), 250)
  const query = { search: debounced, pageSize: SUGGESTION_COUNT }
  const suggestions = useQuery({
    queryKey: queryKeys.products(query),
    queryFn: () => catalogApi.products(query),
    enabled: open && debounced.length >= MIN_TERM_LENGTH,
    staleTime: 60_000,
  })
  const items = debounced.length >= MIN_TERM_LENGTH ? (suggestions.data?.items ?? []) : []

  // New suggestions: nothing is highlighted until the user presses an arrow key.
  const [lastDebounced, setLastDebounced] = useState(debounced)
  if (debounced !== lastDebounced) {
    setLastDebounced(debounced)
    setActive(-1)
  }
  useClickOutside(container, () => setOpen(false), open)

  const goToResults = () => {
    setOpen(false)
    const search = term.trim()
    navigate(search ? `/products?search=${encodeURIComponent(search)}` : '/products')
  }

  const onKeyDown = (event: React.KeyboardEvent<HTMLInputElement>) => {
    if (!open || items.length === 0) return
    if (event.key === 'ArrowDown') {
      event.preventDefault()
      setActive((i) => (i + 1) % items.length)
    } else if (event.key === 'ArrowUp') {
      event.preventDefault()
      setActive((i) => (i <= 0 ? items.length - 1 : i - 1))
    } else if (event.key === 'Enter' && items[active]) {
      event.preventDefault()
      setOpen(false)
      navigate(`/products/${items[active].slug}`)
    }
  }

  const showPanel = open && debounced.length >= MIN_TERM_LENGTH

  return (
    <form
      ref={container}
      role="search"
      className="relative w-full"
      onSubmit={(e) => {
        e.preventDefault()
        goToResults()
      }}
    >
      <div className="flex overflow-hidden rounded-lg bg-white ring-2 ring-transparent focus-within:ring-accent-500">
        <input
          type="search"
          role="combobox"
          aria-expanded={showPanel}
          aria-controls={listId}
          aria-autocomplete="list"
          aria-activedescendant={active >= 0 ? `${listId}-${active}` : undefined}
          aria-label="Search products"
          placeholder="Search products, brands and categories"
          className="min-w-0 flex-1 px-4 py-2.5 text-sm text-slate-900 placeholder:text-slate-400 focus:outline-none"
          value={term}
          onChange={(e) => {
            setTerm(e.target.value)
            setOpen(true)
          }}
          onFocus={() => setOpen(true)}
          onKeyDown={onKeyDown}
        />
        <button type="submit" className="flex items-center gap-2 bg-accent-500 px-4 text-sm font-semibold text-white hover:bg-accent-600" aria-label="Search">
          <SearchIcon size={18} />
        </button>
      </div>

      {showPanel && (
        <div className="absolute inset-x-0 top-full z-40 mt-1 animate-fade-in overflow-hidden rounded-lg border border-slate-200 bg-white text-slate-900 shadow-xl">
          <ul id={listId} role="listbox" aria-label="Suggestions">
            {items.map((product, index) => (
              <li
                key={product.id}
                id={`${listId}-${index}`}
                role="option"
                aria-selected={index === active}
                className={`flex cursor-pointer items-center gap-3 px-3 py-2 ${index === active ? 'bg-brand-50' : 'hover:bg-slate-50'}`}
                onMouseEnter={() => setActive(index)}
                onMouseDown={(e) => e.preventDefault()} // keep focus in the input
                onClick={() => {
                  setOpen(false)
                  navigate(`/products/${product.slug}`)
                }}
              >
                <ProductImage src={product.imageUrl} alt="" className="h-10 w-10 shrink-0 rounded-md" />
                <span className="min-w-0 flex-1">
                  <span className="block truncate text-sm">{product.name}</span>
                  <span className="block text-xs text-slate-500">
                    {product.brand ? `${product.brand} · ` : ''}
                    {product.categoryName}
                  </span>
                </span>
                <span className="text-sm font-semibold">{formatPrice(product.price)}</span>
              </li>
            ))}
          </ul>
          {suggestions.isFetching && items.length === 0 && <p className="px-3 py-3 text-sm text-slate-500">Searching…</p>}
          {!suggestions.isFetching && suggestions.isSuccess && items.length === 0 && (
            <p className="px-3 py-3 text-sm text-slate-500">No products match “{debounced}”.</p>
          )}
          <button
            type="submit"
            className="flex w-full items-center gap-2 border-t border-slate-100 px-3 py-2.5 text-left text-sm font-medium text-brand-700 hover:bg-brand-50"
            onMouseDown={(e) => e.preventDefault()}
          >
            <SearchIcon size={16} /> See all results for “{term.trim()}”
          </button>
        </div>
      )}
    </form>
  )
}
