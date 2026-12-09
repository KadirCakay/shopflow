import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { Link, useParams } from 'react-router'
import { adminApi } from '../../api/endpoints'
import { ErrorMessage, Spinner } from '../../components/States'
import { queryKeys } from '../../lib/queryKeys'
import { OrderDetailView } from '../orders/OrderDetailView'

export function AdminOrderDetailPage() {
  const { id = '' } = useParams()
  const queryClient = useQueryClient()
  const order = useQuery({ queryKey: queryKeys.adminOrder(id), queryFn: () => adminApi.order(id) })
  const onSuccess = (updated: Awaited<ReturnType<typeof adminApi.ship>>) => {
    queryClient.setQueryData(queryKeys.adminOrder(id), updated)
    queryClient.invalidateQueries({ queryKey: ['admin', 'orders'] })
  }
  const ship = useMutation({ mutationFn: () => adminApi.ship(id), onSuccess })
  const deliver = useMutation({ mutationFn: () => adminApi.deliver(id), onSuccess })

  if (order.isPending) return <Spinner />
  if (order.isError) return <ErrorMessage error={order.error} onRetry={() => order.refetch()} />

  return (
    <div className="space-y-6">
      <Link to="/admin/orders" className="text-sm text-slate-500 hover:underline">
        ← All orders
      </Link>
      <OrderDetailView order={order.data} />
      {(ship.error ?? deliver.error) && <ErrorMessage error={ship.error ?? deliver.error} />}
      <div className="flex gap-2">
        {order.data.status === 'Paid' && (
          <button type="button" className="btn-primary" onClick={() => ship.mutate()} disabled={ship.isPending}>
            Mark as shipped
          </button>
        )}
        {order.data.status === 'Shipped' && (
          <button type="button" className="btn-primary" onClick={() => deliver.mutate()} disabled={deliver.isPending}>
            Mark as delivered
          </button>
        )}
      </div>
    </div>
  )
}
