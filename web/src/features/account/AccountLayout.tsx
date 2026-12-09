import { NavLink, Outlet } from 'react-router'
import { accountLinks } from '../../components/layout/accountLinks'
import { useAuth } from '../auth/AuthContext'

/** "Your account" area: a side menu (a tab bar on phones) next to the orders, favorites and addresses pages. */
export function AccountLayout() {
  const { user } = useAuth()
  return (
    <div className="grid gap-6 md:grid-cols-[14rem_1fr]">
      <aside className="space-y-3">
        <div className="hidden rounded-xl bg-brand-950 p-4 text-white md:block">
          <p className="text-xs text-brand-200">Your account</p>
          <p className="truncate font-semibold">{user?.fullName}</p>
        </div>
        <nav className="flex gap-1 overflow-x-auto scrollbar-none md:card md:flex-col md:p-2" aria-label="Account">
          {accountLinks.map(({ to, label, icon: Icon }) => (
            <NavLink
              key={to}
              to={to}
              className={({ isActive }) =>
                `flex shrink-0 items-center gap-2 rounded-lg px-3 py-2 text-sm font-medium whitespace-nowrap transition ${isActive ? 'bg-brand-50 text-brand-700' : 'text-slate-600 hover:bg-slate-100'}`
              }
            >
              <Icon size={18} /> {label}
            </NavLink>
          ))}
        </nav>
      </aside>
      <div className="min-w-0">
        <Outlet />
      </div>
    </div>
  )
}
