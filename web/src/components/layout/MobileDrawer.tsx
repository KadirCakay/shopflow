import { useEffect } from 'react'
import { Link, useNavigate } from 'react-router'
import { useAuth } from '../../features/auth/AuthContext'
import { useCategories } from '../../features/catalog/useCategories'
import { CloseIcon, GridIcon, LogoutIcon, TagIcon, UserIcon } from '../Icons'
import { accountLinks } from './accountLinks'

/** Slide-in menu for small screens: account links and the full category tree. */
export function MobileDrawer({ open, onClose }: { open: boolean; onClose: () => void }) {
  const { user, isAdmin, logout } = useAuth()
  const categories = useCategories()
  const navigate = useNavigate()

  useEffect(() => {
    if (!open) return
    const onKey = (e: KeyboardEvent) => e.key === 'Escape' && onClose()
    document.addEventListener('keydown', onKey)
    document.body.style.overflow = 'hidden'
    return () => {
      document.removeEventListener('keydown', onKey)
      document.body.style.overflow = ''
    }
  }, [open, onClose])

  if (!open) return null

  const linkClass = 'flex items-center gap-3 rounded-lg px-3 py-2.5 text-sm hover:bg-slate-100'

  return (
    <div className="fixed inset-0 z-50 md:hidden" role="dialog" aria-modal="true" aria-label="Menu">
      <div className="absolute inset-0 animate-fade-in bg-slate-900/50" onClick={onClose} />
      <nav className="absolute inset-y-0 left-0 flex w-80 max-w-[85vw] animate-slide-in flex-col overflow-y-auto bg-white shadow-xl">
        <div className="flex items-center justify-between bg-brand-950 px-4 py-4 text-white">
          <span className="flex items-center gap-2 font-semibold">
            <UserIcon /> {user ? `Hello, ${user.fullName.split(' ')[0]}` : 'Hello, sign in'}
          </span>
          <button type="button" onClick={onClose} aria-label="Close menu" className="rounded p-1 hover:bg-white/10">
            <CloseIcon />
          </button>
        </div>

        <div className="space-y-1 p-3">
          {user ? (
            <>
              {accountLinks.map(({ to, label, icon: Icon }) => (
                <Link key={to} to={to} onClick={onClose} className={linkClass}>
                  <Icon size={18} className="text-slate-500" /> {label}
                </Link>
              ))}
              {isAdmin && (
                <Link to="/admin" onClick={onClose} className={linkClass}>
                  <GridIcon size={18} className="text-slate-500" /> Admin panel
                </Link>
              )}
            </>
          ) : (
            <div className="grid grid-cols-2 gap-2 p-1">
              <Link to="/login" onClick={onClose} className="btn-accent">
                Sign in
              </Link>
              <Link to="/register" onClick={onClose} className="btn-secondary">
                Register
              </Link>
            </div>
          )}
        </div>

        <div className="border-t border-slate-100 p-3">
          <p className="px-3 pb-2 text-xs font-semibold tracking-wide text-slate-400 uppercase">Shop by category</p>
          <Link to="/products?onSale=true&sort=discount" onClick={onClose} className={`${linkClass} font-semibold text-accent-700`}>
            <TagIcon size={18} /> Deals
          </Link>
          <Link to="/products" onClick={onClose} className={linkClass}>
            All products
          </Link>
          {(categories.data ?? []).map((category) => (
            <div key={category.id}>
              <Link to={`/products?categoryId=${category.id}`} onClick={onClose} className={`${linkClass} font-medium`}>
                {category.name}
              </Link>
              {category.children.map((child) => (
                <Link key={child.id} to={`/products?categoryId=${child.id}`} onClick={onClose} className={`${linkClass} pl-8 text-slate-600`}>
                  {child.name}
                </Link>
              ))}
            </div>
          ))}
        </div>

        {user && (
          <button
            type="button"
            onClick={() => {
              onClose()
              logout()
              navigate('/')
            }}
            className={`${linkClass} m-3 mt-auto border-t border-slate-100 text-slate-600`}
          >
            <LogoutIcon size={18} /> Sign out
          </button>
        )}
      </nav>
    </div>
  )
}
