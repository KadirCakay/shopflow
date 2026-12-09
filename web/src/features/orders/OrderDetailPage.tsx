import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { Link, useLocation, useParams } from 'react-router'
import { orderApi } from '../../api/endpoints'
import { ErrorMessage, Spinner } from '../../components/States'
import { queryKeys } from '../../lib/queryKeys'
import { OrderDetailView } from './OrderDetailView'

export function OrderDetailPage() {
  const { id = '' } = useParams()
  const location = useLocation()
  const queryClient = useQueryClient()
  const order = useQuery({ queryKey: queryKeys.order(id), queryFn: () => orderApi.get(id) })
  const cancel = useMutation({
    mutationFn: () => orderApi.cancel(id),
    onSuccess: (updated) => {
      queryClient.setQueryData(queryKeys.order(id), updated)
      queryClient.invalidateQueries({ queryKey: ['orders'] })
    },
  })

  if (order.isPending) return <Spinner />
  if (order.isError) return <ErrorMessage error={order.error} onRetry={() => order.refetch()} />

  const canCancel = order.data.status === 'Pending' || order.data.status === 'Paid'
  const justPlaced = (location.state as { justPlaced?: boolean } | null)?.justPlaced

  return (
    <div className="space-y-6">
      <Link to="/orders" className="text-sm text-slate-500 hover:underline">
        ← All orders
      </Link>
      {justPlaced && (
        <p role="status" className="rounded-lg bg-emerald-50 p-4 text-emerald-800">
          Thank you! Your order has been placed and paid.
        </p>
      )}
      <OrderDetailView order={order.data} />
      {cancel.isError && <ErrorMessage error={cancel.error} />}
      {canCancel && (
        <button
          type="button"
          className="btn-danger"
          disabled={cancel.isPending}
          onClick={() => {
            if (window.confirm('Cancel this order? Paid orders are refunded.')) cancel.mutate()
          }}
        >
          {cancel.isPending ? 'Cancelling…' : order.data.status === 'Paid' ? 'Cancel and refund' : 'Cancel order'}
        </button>
      )}
    </div>
  )
}
