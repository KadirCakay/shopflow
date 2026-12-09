import { Link } from 'react-router'

/** Placeholder until the reporting endpoints arrive (phase 6). */
export function AdminDashboardPage() {
  return (
    <div className="grid gap-4 sm:grid-cols-2">
      <Link to="/admin/products" className="card p-6 hover:shadow-md">
        <h2 className="font-semibold">Products</h2>
        <p className="text-sm text-slate-500">Create, edit, adjust stock, deactivate.</p>
      </Link>
      <Link to="/admin/orders" className="card p-6 hover:shadow-md">
        <h2 className="font-semibold">Orders</h2>
        <p className="text-sm text-slate-500">Filter by status, ship and deliver.</p>
      </Link>
    </div>
  )
}
