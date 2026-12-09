import { useState } from 'react'
import { keepPreviousData, useQuery } from '@tanstack/react-query'
import { Link } from 'react-router'
import { adminApi } from '../../api/endpoints'
import { Pagination } from '../../components/Pagination'
import { EmptyState, ErrorMessage, Spinner } from '../../components/States'
import { StatusBadge } from '../../components/StatusBadge'
import { formatDateTime, formatPrice } from '../../lib/format'
import { queryKeys } from '../../lib/queryKeys'
import type { OrderStatus } from '../../types/api'

const statuses: OrderStatus[] = ['Pending', 'Paid', 'Shipped', 'Delivered', 'Cancelled', 'Refunded']

export function AdminOrdersPage() {
  const [status, setStatus] = useState<OrderStatus | ''>('')
  const [page, setPage] = useState(1)
  const orders = useQuery({ queryKey: queryKeys.adminOrders(status, page), queryFn: () => adminApi.orders(status, page), placeholderData: keepPreviousData })

  return (
    <div className="space-y-4">
      <div className="flex items-center gap-2">
        <label htmlFor="status" className="text-sm text-slate-600">
          Status
        </label>
        <select
          id="status"
          className="input w-auto"
          value={status}
          onChange={(e) => {
            setStatus(e.target.value as OrderStatus | '')
            setPage(1)
          }}
        >
          <option value="">All</option>
          {statuses.map((s) => (
            <option key={s} value={s}>
              {s}
            </option>
          ))}
        </select>
      </div>
      {orders.isPending ? (
        <Spinner />
      ) : orders.isError ? (
        <ErrorMessage error={orders.error} onRetry={() => orders.refetch()} />
      ) : orders.data.items.length === 0 ? (
        <EmptyState title="No orders" />
      ) : (
        <>
          <div className="card overflow-x-auto">
            <table className="w-full text-sm">
              <thead className="bg-slate-50 text-left text-slate-500">
                <tr>
                  <th className="px-4 py-2 font-medium">Order</th>
                  <th className="px-4 py-2 font-medium">Customer</th>
                  <th className="px-4 py-2 font-medium">Date</th>
                  <th className="px-4 py-2 font-medium">Status</th>
                  <th className="px-4 py-2 text-right font-medium">Total</th>
                </tr>
              </thead>
              <tbody className="divide-y divide-slate-100">
                {orders.data.items.map((o) => (
                  <tr key={o.id} className="hover:bg-slate-50">
                    <td className="px-4 py-2">
                      <Link to={`/admin/orders/${o.id}`} className="font-medium text-brand-600 hover:underline">
                        {o.orderNumber}
                      </Link>
                    </td>
                    <td className="px-4 py-2">{o.customerName}</td>
                    <td className="px-4 py-2 text-slate-600">{formatDateTime(o.createdAt)}</td>
                    <td className="px-4 py-2">
                      <StatusBadge status={o.status} />
                    </td>
                    <td className="px-4 py-2 text-right">{formatPrice(o.totalAmount)}</td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
          <Pagination page={page} totalPages={orders.data.totalPages} onChange={setPage} />
        </>
      )}
    </div>
  )
}
