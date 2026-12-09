import { createContext, useCallback, useContext, useMemo, useRef, useState, type ReactNode } from 'react'
import { Link } from 'react-router'
import { CheckIcon, CloseIcon } from './Icons'

export interface ToastOptions {
  title: string
  description?: string
  image?: string | null
  action?: { label: string; to: string }
  tone?: 'success' | 'error'
}

interface ToastItem extends ToastOptions {
  id: number
}

const ToastContext = createContext<((toast: ToastOptions) => void) | null>(null)
const DISPLAY_MS = 4000

/**
 * Short-lived notifications ("Added to cart"). This is UI state, not server state, so it lives in a small
 * context of its own; it holds nothing the server knows about.
 */
export function ToastProvider({ children }: { children: ReactNode }) {
  const [toasts, setToasts] = useState<ToastItem[]>([])
  const nextId = useRef(0)

  const dismiss = useCallback((id: number) => setToasts((all) => all.filter((t) => t.id !== id)), [])

  const show = useCallback(
    (toast: ToastOptions) => {
      const id = ++nextId.current
      setToasts((all) => [...all.slice(-2), { ...toast, id }])
      setTimeout(() => dismiss(id), DISPLAY_MS)
    },
    [dismiss],
  )

  const value = useMemo(() => show, [show])

  return (
    <ToastContext.Provider value={value}>
      {children}
      <div aria-live="polite" className="pointer-events-none fixed inset-x-0 bottom-4 z-50 flex flex-col items-center gap-2 px-4 sm:right-4 sm:left-auto sm:items-end">
        {toasts.map((toast) => (
          <div
            key={toast.id}
            role={toast.tone === 'error' ? 'alert' : 'status'}
            className="pointer-events-auto flex w-full max-w-sm animate-toast-in items-center gap-3 rounded-xl border border-slate-200 bg-white p-3 shadow-lg"
          >
            {toast.image ? (
              <img src={toast.image} alt="" className="h-12 w-12 shrink-0 rounded-lg object-cover" />
            ) : (
              <span
                className={`flex h-8 w-8 shrink-0 items-center justify-center rounded-full ${toast.tone === 'error' ? 'bg-red-100 text-red-600' : 'bg-emerald-100 text-emerald-700'}`}
              >
                {toast.tone === 'error' ? <CloseIcon size={16} /> : <CheckIcon size={16} />}
              </span>
            )}
            <div className="min-w-0 flex-1">
              <p className={`text-sm font-semibold ${toast.tone === 'error' ? 'text-red-700' : 'text-slate-900'}`}>{toast.title}</p>
              {toast.description && <p className="truncate text-xs text-slate-500">{toast.description}</p>}
            </div>
            {toast.action && (
              <Link to={toast.action.to} onClick={() => dismiss(toast.id)} className="shrink-0 text-sm font-semibold text-brand-600 hover:underline">
                {toast.action.label}
              </Link>
            )}
            <button type="button" onClick={() => dismiss(toast.id)} className="shrink-0 rounded p-1 text-slate-400 hover:text-slate-600" aria-label="Dismiss">
              <CloseIcon size={14} />
            </button>
          </div>
        ))}
      </div>
    </ToastContext.Provider>
  )
}

// eslint-disable-next-line react-refresh/only-export-components
export function useToast() {
  const show = useContext(ToastContext)
  if (!show) throw new Error('useToast must be used inside <ToastProvider>')
  return show
}
