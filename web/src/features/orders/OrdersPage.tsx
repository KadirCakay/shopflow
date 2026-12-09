import { useState } from 'react'
import { keepPreviousData, useQuery } from '@tanstack/react-query'
import { Link } from 'react-router'
import { orderApi } from '../../api/endpoints'
import { PackageIcon } from '../../components/Icons'
import { Pagination } from '../../components/Pagination'
import { Skeleton } from '../../components/Skeleton'
import { ErrorMessage } from '../../components/States'
import { StatusBadge } from '../../components/StatusBadge'
import { usePageTitle } from '../../hooks/usePageTitle'
import { formatDate, formatPrice } from '../../lib/format'
import { queryKeys } from '../../lib/queryKeys'

export function OrdersPage() {
  usePageTitle('My orders')
  const [page, setPage] = useState(1)
  const orders = useQuery({ queryKey: queryKeys.orders(page), queryFn: () => orderApi.list(page), placeholderData: keepPreviousData })

  return (
    <div>
      <h1 className="mb-4 text-2xl font-bold">My orders</h1>
      {orders.isPending ? (
        <div className="space-y-3" role="status" aria-label="Loading orders">
          {[0, 1, 2].map((i) => (
            <Skeleton key={i} className="h-28 rounded-xl" />
          ))}
        </div>
      ) : orders.isError ? (
        <ErrorMessage error={orders.error} onRetry={() => orders.refetch()} />
      ) : orders.data.items.length === 0 ? (
        <div className="card flex flex-col items-center gap-3 px-6 py-14 text-center">
          <PackageIcon size={40} className="text-brand-400" />
          <p className="text-lg font-semibold">No orders yet</p>
          <p className="text-sm text-slate-500">When you place an order, you can track it here.</p>
          <Link to="/products" className="btn-primary mt-2">
            Start shopping
          </Link>
        </div>
      ) : (
        <>
          <ul className={`space-y-3 ${orders.isPlaceholderData ? 'opacity-60' : ''}`}>
            {orders.data.items.map((order) => (
              <li key={order.id} className="card overflow-hidden">
                <div className="grid grid-cols-2 gap-3 bg-slate-50 px-4 py-3 text-xs text-slate-500 sm:grid-cols-4">
                  <div>
                    <p className="font-semibold tracking-wide uppercase">Order placed</p>
                    <p className="text-sm text-slate-800">{formatDate(order.createdAt)}</p>
                  </div>
                  <div>
                    <p className="font-semibold tracking-wide uppercase">Total</p>
                    <p className="text-sm font-semibold text-slate-800">{formatPrice(order.totalAmount)}</p>
                  </div>
                  <div className="col-span-2 sm:text-right">
                    <p className="font-semibold tracking-wide uppercase">Order #</p>
                    <p className="font-mono text-sm text-slate-800">{order.orderNumber}</p>
                  </div>
                </div>
                <div className="flex flex-wrap items-center gap-3 px-4 py-4">
                  <span className="flex h-10 w-10 items-center justify-center rounded-full bg-brand-50 text-brand-600">
                    <PackageIcon size={20} />
                  </span>
                  <div className="flex-1">
                    <StatusBadge status={order.status} />
                    <p className="mt-1 text-sm text-slate-600">
                      {order.itemCount} {order.itemCount === 1 ? 'item' : 'items'}
                    </p>
                  </div>
                  <Link to={`/orders/${order.id}`} className="btn-secondary">
                    View order details
                  </Link>
                </div>
              </li>
            ))}
          </ul>
          <Pagination page={page} totalPages={orders.data.totalPages} onChange={setPage} />
        </>
      )}
    </div>
  )
}
