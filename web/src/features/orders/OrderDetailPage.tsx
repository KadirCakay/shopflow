import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { Link, useLocation, useParams } from 'react-router'
import { orderApi } from '../../api/endpoints'
import { CheckIcon } from '../../components/Icons'
import { ErrorMessage, Spinner } from '../../components/States'
import { usePageTitle } from '../../hooks/usePageTitle'
import { queryKeys } from '../../lib/queryKeys'
import { CheckoutSteps } from '../checkout/CheckoutSteps'
import { OrderDetailView } from './OrderDetailView'

export function OrderDetailPage() {
  const { id = '' } = useParams()
  const location = useLocation()
  const queryClient = useQueryClient()
  const order = useQuery({ queryKey: queryKeys.order(id), queryFn: () => orderApi.get(id) })
  usePageTitle(order.data ? `Order ${order.data.orderNumber}` : 'Order')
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
      {justPlaced ? (
        <>
          <CheckoutSteps current={3} />
          <div role="status" className="flex items-start gap-4 rounded-xl border border-emerald-200 bg-emerald-50 p-5 text-emerald-900">
            <span className="flex h-10 w-10 shrink-0 items-center justify-center rounded-full bg-emerald-600 text-white">
              <CheckIcon />
            </span>
            <div>
              <p className="text-lg font-semibold">Thank you! Your order has been placed.</p>
              <p className="text-sm">Payment was successful. We will let you know when it ships.</p>
              <Link to="/products" className="mt-2 inline-block text-sm font-semibold text-emerald-800 underline">
                Continue shopping
              </Link>
            </div>
          </div>
        </>
      ) : (
        <Link to="/orders" className="text-sm text-slate-500 hover:underline">
          ← All orders
        </Link>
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
