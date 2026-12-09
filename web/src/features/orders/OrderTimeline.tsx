import { formatDateTime } from '../../lib/format'
import type { Order } from '../../types/api'

/** Visual version of the order state machine: which steps happened and when. */
export function OrderTimeline({ order }: { order: Order }) {
  const steps: { label: string; at: string | null }[] =
    order.status === 'Cancelled' || order.status === 'Refunded'
      ? [
          { label: 'Placed', at: order.createdAt },
          ...(order.paidAt ? [{ label: 'Paid', at: order.paidAt }] : []),
          { label: order.status, at: order.cancelledAt },
        ]
      : [
          { label: 'Placed', at: order.createdAt },
          { label: 'Paid', at: order.paidAt },
          { label: 'Shipped', at: order.shippedAt },
          { label: 'Delivered', at: order.deliveredAt },
        ]

  return (
    <ol className="flex flex-col gap-4 sm:flex-row sm:gap-0">
      {steps.map((step, index) => {
        const done = step.at !== null
        const cancelled = step.label === 'Cancelled' || step.label === 'Refunded'
        return (
          <li key={step.label} className="flex flex-1 items-start gap-3 sm:flex-col sm:items-center sm:text-center">
            <span
              className={`flex h-8 w-8 shrink-0 items-center justify-center rounded-full text-sm font-bold ${
                cancelled ? 'bg-rose-100 text-rose-700' : done ? 'bg-brand-600 text-white' : 'bg-slate-200 text-slate-500'
              }`}
            >
              {cancelled ? '✕' : done ? '✓' : index + 1}
            </span>
            <div>
              <p className={`text-sm font-medium ${done ? 'text-slate-900' : 'text-slate-400'}`}>{step.label}</p>
              {step.at && <p className="text-xs text-slate-500">{formatDateTime(step.at)}</p>}
            </div>
          </li>
        )
      })}
    </ol>
  )
}
