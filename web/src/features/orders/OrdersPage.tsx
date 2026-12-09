import { useState } from 'react'
import { keepPreviousData, useQuery } from '@tanstack/react-query'
import { Link } from 'react-router'
import { orderApi } from '../../api/endpoints'
import { Pagination } from '../../components/Pagination'
import { EmptyState, ErrorMessage, Spinner } from '../../components/States'
import { StatusBadge } from '../../components/StatusBadge'
import { formatDate, formatPrice } from '../../lib/format'
import { queryKeys } from '../../lib/queryKeys'

export function OrdersPage() {
  const [page, setPage] = useState(1)
  const orders = useQuery({ queryKey: queryKeys.orders(page), queryFn: () => orderApi.list(page), placeholderData: keepPreviousData })

  if (orders.isPending) return <Spinner />
  if (orders.isError) return <ErrorMessage error={orders.error} onRetry={() => orders.refetch()} />
  if (orders.data.items.length === 0) {
    return (
      <EmptyState title="No orders yet">
        <Link to="/products" className="btn-primary mt-2">
          Start shopping
        </Link>
      </EmptyState>
    )
  }

  return (
    <div>
      <h1 className="mb-4 text-2xl font-bold">My orders</h1>
      <ul className="card divide-y divide-slate-100">
        {orders.data.items.map((order) => (
          <li key={order.id}>
            <Link to={`/orders/${order.id}`} className="flex flex-wrap items-center gap-x-6 gap-y-1 p-4 hover:bg-slate-50">
              <span className="font-medium">{order.orderNumber}</span>
              <span className="text-sm text-slate-500">{formatDate(order.createdAt)}</span>
              <span className="text-sm text-slate-500">{order.itemCount} item(s)</span>
              <StatusBadge status={order.status} />
              <span className="ml-auto font-semibold">{formatPrice(order.totalAmount)}</span>
            </Link>
          </li>
        ))}
      </ul>
      <Pagination page={page} totalPages={orders.data.totalPages} onChange={setPage} />
    </div>
  )
}
