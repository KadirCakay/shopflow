import { pageWindow } from '../lib/pagination'
import { ChevronLeftIcon, ChevronRightIcon } from './Icons'

interface PaginationProps {
  page: number
  totalPages: number
  onChange: (page: number) => void
}

export function Pagination({ page, totalPages, onChange }: PaginationProps) {
  if (totalPages <= 1) return null
  const pageButton = 'flex h-10 min-w-10 items-center justify-center rounded-lg px-3 text-sm font-medium transition'
  return (
    <nav aria-label="Pagination" className="mt-8 flex items-center justify-center gap-1">
      <button type="button" className={`${pageButton} gap-1 text-slate-700 hover:bg-white disabled:opacity-40`} disabled={page <= 1} onClick={() => onChange(page - 1)}>
        <ChevronLeftIcon size={16} /> <span className="sr-only sm:not-sr-only">Previous</span>
      </button>
      {pageWindow(page, totalPages).map((p, i) =>
        p === 'gap' ? (
          <span key={`gap-${i}`} className="px-1 text-slate-400">
            …
          </span>
        ) : (
          <button
            key={p}
            type="button"
            onClick={() => onChange(p)}
            aria-current={p === page ? 'page' : undefined}
            aria-label={`Page ${p}`}
            className={`${pageButton} ${p === page ? 'bg-brand-600 text-white shadow-sm' : 'text-slate-700 hover:bg-white'}`}
          >
            {p}
          </button>
        ),
      )}
      <button type="button" className={`${pageButton} gap-1 text-slate-700 hover:bg-white disabled:opacity-40`} disabled={page >= totalPages} onClick={() => onChange(page + 1)}>
        <span className="sr-only sm:not-sr-only">Next</span> <ChevronRightIcon size={16} />
      </button>
    </nav>
  )
}
