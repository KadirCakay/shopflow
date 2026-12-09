import { useCallback, useRef, useState } from 'react'
import { Link, useNavigate } from 'react-router'
import { useAuth } from '../../features/auth/AuthContext'
import { useClickOutside } from '../../hooks/useClickOutside'
import { ChevronDownIcon, GridIcon, LogoutIcon, UserIcon } from '../Icons'
import { accountLinks } from './accountLinks'

export function AccountMenu() {
  const { user, isAdmin, logout } = useAuth()
  const navigate = useNavigate()
  const [open, setOpen] = useState(false)
  const container = useRef<HTMLDivElement>(null)
  const close = useCallback(() => setOpen(false), [])
  useClickOutside(container, close, open)

  const firstName = user?.fullName.split(' ')[0]

  return (
    <div ref={container} className="relative">
      <button
        type="button"
        onClick={() => setOpen((o) => !o)}
        aria-expanded={open}
        aria-haspopup="menu"
        className="flex items-center gap-2 rounded-lg px-2 py-1.5 text-left hover:bg-white/10"
      >
        <UserIcon size={22} />
        <span className="hidden leading-tight lg:block">
          <span className="block text-[11px] text-brand-200">{user ? `Hello, ${firstName}` : 'Hello, sign in'}</span>
          <span className="flex items-center gap-0.5 text-sm font-semibold">
            Account <ChevronDownIcon size={14} />
          </span>
        </span>
      </button>

      {open && (
        <div role="menu" className="absolute right-0 z-40 mt-2 w-64 animate-fade-in rounded-xl border border-slate-200 bg-white p-2 text-slate-800 shadow-xl">
          {user ? (
            <>
              <div className="border-b border-slate-100 px-3 pt-1 pb-3">
                <p className="font-semibold">{user.fullName}</p>
                <p className="truncate text-xs text-slate-500">{user.email}</p>
              </div>
              <div className="py-1">
                {accountLinks.map(({ to, label, icon: Icon }) => (
                  <Link key={to} to={to} role="menuitem" onClick={close} className="flex items-center gap-3 rounded-lg px-3 py-2 text-sm hover:bg-slate-50">
                    <Icon size={18} className="text-slate-500" /> {label}
                  </Link>
                ))}
                {isAdmin && (
                  <Link to="/admin" role="menuitem" onClick={close} className="flex items-center gap-3 rounded-lg px-3 py-2 text-sm hover:bg-slate-50">
                    <GridIcon size={18} className="text-slate-500" /> Admin panel
                  </Link>
                )}
              </div>
              <button
                type="button"
                role="menuitem"
                onClick={() => {
                  close()
                  logout()
                  navigate('/')
                }}
                className="flex w-full items-center gap-3 rounded-lg border-t border-slate-100 px-3 py-2 text-sm text-slate-600 hover:bg-slate-50"
              >
                <LogoutIcon size={18} /> Sign out
              </button>
            </>
          ) : (
            <div className="space-y-2 p-2 text-center">
              <Link to="/login" onClick={close} className="btn-accent w-full">
                Sign in
              </Link>
              <p className="text-xs text-slate-500">
                New customer?{' '}
                <Link to="/register" onClick={close} className="font-semibold text-brand-600 hover:underline">
                  Create an account
                </Link>
              </p>
            </div>
          )}
        </div>
      )}
    </div>
  )
}
