import { useCallback, useRef, useState } from 'react'
import { Link } from 'react-router'
import { useCategories } from '../../features/catalog/useCategories'
import { useClickOutside } from '../../hooks/useClickOutside'
import { ChevronDownIcon, MenuIcon, TagIcon } from '../Icons'
import { categoryImage } from './categoryImages'

/** Second header row: "All categories" mega menu, the top-level categories and quick links. */
export function CategoryNav() {
  const categories = useCategories()
  const [open, setOpen] = useState(false)
  const container = useRef<HTMLDivElement>(null)
  const close = useCallback(() => setOpen(false), [])
  useClickOutside(container, close, open)

  const topLevel = categories.data ?? []

  return (
    <div ref={container} className="relative hidden bg-brand-900 text-sm text-white md:block">
      <div className="container-page flex h-10 items-center gap-1 overflow-x-auto scrollbar-none">
        <button
          type="button"
          onClick={() => setOpen((o) => !o)}
          aria-expanded={open}
          className="flex shrink-0 items-center gap-2 rounded-md px-3 py-1.5 font-semibold hover:bg-white/10"
        >
          <MenuIcon size={18} /> All categories <ChevronDownIcon size={14} />
        </button>
        <Link to="/products?onSale=true&sort=discount" className="flex shrink-0 items-center gap-1.5 rounded-md px-3 py-1.5 font-semibold text-accent-100 hover:bg-white/10">
          <TagIcon size={16} /> Deals
        </Link>
        <Link to="/products?sort=rating" className="shrink-0 rounded-md px-3 py-1.5 hover:bg-white/10">
          Top rated
        </Link>
        {topLevel.map((category) => (
          <Link key={category.id} to={`/products?categoryId=${category.id}`} className="shrink-0 rounded-md px-3 py-1.5 whitespace-nowrap hover:bg-white/10">
            {category.name}
          </Link>
        ))}
      </div>

      {open && (
        <div className="absolute inset-x-0 top-full z-30 animate-fade-in border-b border-slate-200 bg-white text-slate-800 shadow-xl">
          <div className="container-page grid gap-6 py-6 sm:grid-cols-3 lg:grid-cols-6">
            {topLevel.map((category) => (
              <div key={category.id} className="space-y-2">
                <Link to={`/products?categoryId=${category.id}`} onClick={close} className="group flex flex-col gap-2">
                  <img src={categoryImage(category.slug)} alt="" className="aspect-[4/3] w-full rounded-lg object-cover transition group-hover:opacity-90" />
                  <span className="font-semibold group-hover:text-brand-700">{category.name}</span>
                </Link>
                <ul className="space-y-1">
                  {category.children.map((child) => (
                    <li key={child.id}>
                      <Link to={`/products?categoryId=${child.id}`} onClick={close} className="text-slate-600 hover:text-brand-700 hover:underline">
                        {child.name}
                      </Link>
                    </li>
                  ))}
                </ul>
              </div>
            ))}
          </div>
        </div>
      )}
    </div>
  )
}
