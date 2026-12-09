import type { OrderStatus } from '../types/api'

const styles: Record<OrderStatus, string> = {
  Pending: 'bg-amber-100 text-amber-800',
  Paid: 'bg-blue-100 text-blue-800',
  Shipped: 'bg-indigo-100 text-indigo-800',
  Delivered: 'bg-emerald-100 text-emerald-800',
  Cancelled: 'bg-slate-200 text-slate-700',
  Refunded: 'bg-rose-100 text-rose-800',
}

export function StatusBadge({ status }: { status: OrderStatus }) {
  return <span className={`inline-block rounded-full px-2.5 py-0.5 text-xs font-semibold ${styles[status]}`}>{status}</span>
}
