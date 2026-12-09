import { NavLink, Outlet } from 'react-router'

const tabClass = ({ isActive }: { isActive: boolean }) =>
  `whitespace-nowrap border-b-2 px-3 py-2 text-sm font-medium ${isActive ? 'border-brand-600 text-brand-700' : 'border-transparent text-slate-500 hover:text-slate-800'}`

export function AdminLayout() {
  return (
    <div>
      <h1 className="mb-2 text-2xl font-bold">Admin</h1>
      <nav className="mb-6 flex gap-2 overflow-x-auto border-b border-slate-200">
        <NavLink to="/admin" end className={tabClass}>
          Dashboard
        </NavLink>
        <NavLink to="/admin/products" className={tabClass}>
          Products
        </NavLink>
        <NavLink to="/admin/orders" className={tabClass}>
          Orders
        </NavLink>
      </nav>
      <Outlet />
    </div>
  )
}
