import { StatusBadge } from '../../components/StatusBadge'
import { formatDateTime, formatPrice } from '../../lib/format'
import type { Order } from '../../types/api'
import { OrderTimeline } from './OrderTimeline'

/** Order details shared by the customer page and the admin page. */
export function OrderDetailView({ order }: { order: Order }) {
  const payment = order.payments.at(-1)
  return (
    <div className="space-y-6">
      <div className="flex flex-wrap items-center gap-3">
        <h1 className="text-2xl font-bold">Order {order.orderNumber}</h1>
        <StatusBadge status={order.status} />
      </div>
      <p className="text-sm text-slate-500">Placed {formatDateTime(order.createdAt)}</p>
      <div className="card p-5">
        <OrderTimeline order={order} />
      </div>
      <div className="grid gap-6 md:grid-cols-[1fr_18rem]">
        <section className="card overflow-x-auto">
          <table className="w-full text-sm">
            <thead className="bg-slate-50 text-left text-slate-500">
              <tr>
                <th className="px-4 py-2 font-medium">Product</th>
                <th className="px-4 py-2 text-right font-medium">Price</th>
                <th className="px-4 py-2 text-right font-medium">Qty</th>
                <th className="px-4 py-2 text-right font-medium">Total</th>
              </tr>
            </thead>
            <tbody className="divide-y divide-slate-100">
              {order.items.map((item) => (
                <tr key={item.productId}>
                  <td className="px-4 py-2">{item.productName}</td>
                  <td className="px-4 py-2 text-right">{formatPrice(item.unitPrice)}</td>
                  <td className="px-4 py-2 text-right">{item.quantity}</td>
                  <td className="px-4 py-2 text-right">{formatPrice(item.lineTotal)}</td>
                </tr>
              ))}
            </tbody>
            <tfoot>
              <tr className="font-semibold">
                <td className="px-4 py-3" colSpan={3}>
                  Total
                </td>
                <td className="px-4 py-3 text-right">{formatPrice(order.totalAmount)}</td>
              </tr>
            </tfoot>
          </table>
        </section>
        <aside className="space-y-4">
          <div className="card p-4 text-sm">
            <h2 className="mb-2 font-semibold">Shipping to</h2>
            <p>{order.shippingAddress.fullName}</p>
            <p className="text-slate-600">{order.shippingAddress.line}</p>
            <p className="text-slate-600">
              {order.shippingAddress.district}/{order.shippingAddress.city} {order.shippingAddress.postalCode}
            </p>
            <p className="text-slate-600">{order.shippingAddress.phone}</p>
          </div>
          {payment && (
            <div className="card p-4 text-sm">
              <h2 className="mb-2 font-semibold">Payment</h2>
              <p>
                Card ending in <strong>{payment.cardLast4}</strong> · {payment.status}
              </p>
              {payment.failureReason && <p className="text-red-600">{payment.failureReason}</p>}
            </div>
          )}
        </aside>
      </div>
    </div>
  )
}
