import { useState } from 'react'
import { useQuery } from '@tanstack/react-query'
import { Link } from 'react-router'
import { adminApi } from '../../api/endpoints'
import { EmptyState, ErrorMessage, Spinner } from '../../components/States'
import { formatDay, formatPrice, utcDayString } from '../../lib/format'
import { queryKeys } from '../../lib/queryKeys'
import type { LowStockProduct, SalesReport, TopProduct } from '../../types/api'
import { SalesChart } from './SalesChart'

const RANGES = [7, 30, 90] as const
type Range = (typeof RANGES)[number]

const TOP_PRODUCT_LIMIT = 5
const LOW_STOCK_THRESHOLD = 5

export function AdminDashboardPage() {
  const [range, setRange] = useState<Range>(30)
  const from = utcDayString(range - 1)
  const to = utcDayString()

  const sales = useQuery({ queryKey: queryKeys.salesReport(from, to), queryFn: () => adminApi.salesReport(from, to) })
  const top = useQuery({ queryKey: queryKeys.topProducts(TOP_PRODUCT_LIMIT), queryFn: () => adminApi.topProducts(TOP_PRODUCT_LIMIT) })
  const lowStock = useQuery({
    queryKey: queryKeys.lowStock(LOW_STOCK_THRESHOLD),
    queryFn: () => adminApi.lowStock(LOW_STOCK_THRESHOLD),
  })

  return (
    <div className="space-y-6">
      {/* Filters sit in one row above everything they affect. */}
      <div className="flex flex-wrap items-center justify-between gap-3">
        <h2 className="text-lg font-semibold">Sales overview</h2>
        <div role="group" aria-label="Date range" className="inline-flex rounded-lg border border-slate-300 bg-white p-0.5">
          {RANGES.map((days) => (
            <button
              key={days}
              type="button"
              onClick={() => setRange(days)}
              aria-pressed={range === days}
              className={`rounded-md px-3 py-1 text-sm font-medium ${range === days ? 'bg-brand-600 text-white' : 'text-slate-600 hover:bg-slate-100'}`}
            >
              {days} days
            </button>
          ))}
        </div>
      </div>

      {sales.isPending ? (
        <Spinner />
      ) : sales.isError ? (
        <ErrorMessage error={sales.error} onRetry={() => sales.refetch()} />
      ) : (
        <SalesSection report={sales.data} />
      )}

      <div className="grid gap-6 lg:grid-cols-2">
        <section className="card p-5">
          <h3 className="font-semibold">Best sellers</h3>
          <p className="mb-4 text-sm text-slate-500">Units sold, all time (paid, shipped and delivered orders)</p>
          {top.isPending ? (
            <Spinner />
          ) : top.isError ? (
            <ErrorMessage error={top.error} onRetry={() => top.refetch()} />
          ) : (
            <TopProducts products={top.data} />
          )}
        </section>

        <section className="card p-5">
          <h3 className="font-semibold">Low stock</h3>
          <p className="mb-4 text-sm text-slate-500">Active products with {LOW_STOCK_THRESHOLD} or fewer in stock</p>
          {lowStock.isPending ? (
            <Spinner />
          ) : lowStock.isError ? (
            <ErrorMessage error={lowStock.error} onRetry={() => lowStock.refetch()} />
          ) : (
            <LowStock products={lowStock.data} />
          )}
        </section>
      </div>
    </div>
  )
}

function SalesSection({ report }: { report: SalesReport }) {
  const averageOrder = report.totalOrders === 0 ? 0 : report.totalRevenue / report.totalOrders
  return (
    <>
      <div className="grid gap-4 sm:grid-cols-3">
        <StatTile label="Revenue" value={formatPrice(report.totalRevenue)} />
        <StatTile label="Orders" value={report.totalOrders.toLocaleString('en-US')} />
        <StatTile label="Average order" value={formatPrice(averageOrder)} />
      </div>

      <section className="card p-5">
        <h3 className="font-semibold">Daily revenue</h3>
        <p className="mb-4 text-sm text-slate-500">
          {formatDay(report.from)} – {formatDay(report.to)} (UTC days)
        </p>
        {report.totalOrders === 0 ? (
          <EmptyState title="No sales in this period">Paid orders will show up here.</EmptyState>
        ) : (
          <SalesChart days={report.days} />
        )}
        <details className="mt-4 text-sm">
          <summary className="cursor-pointer text-slate-600">Show as table</summary>
          <div className="mt-2 max-h-64 overflow-y-auto">
            <table className="w-full text-left">
              <thead className="text-slate-500">
                <tr>
                  <th className="py-1 font-medium">Day</th>
                  <th className="py-1 text-right font-medium">Orders</th>
                  <th className="py-1 text-right font-medium">Revenue</th>
                </tr>
              </thead>
              <tbody>
                {report.days.map((day) => (
                  <tr key={day.date} className="border-t border-slate-100">
                    <td className="py-1">{formatDay(day.date)}</td>
                    <td className="py-1 text-right tabular-nums">{day.orderCount}</td>
                    <td className="py-1 text-right tabular-nums">{formatPrice(day.revenue)}</td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        </details>
      </section>
    </>
  )
}

function StatTile({ label, value }: { label: string; value: string }) {
  return (
    <div className="card p-5">
      <p className="text-sm text-slate-500">{label}</p>
      <p className="mt-1 text-2xl font-semibold text-slate-900 tabular-nums">{value}</p>
    </div>
  )
}

/** Ranked bars in plain HTML: names stay readable on mobile, the value sits at the bar tip. */
function TopProducts({ products }: { products: TopProduct[] }) {
  if (products.length === 0) return <p className="text-sm text-slate-500">No sales yet.</p>
  const max = Math.max(...products.map((p) => p.unitsSold))
  return (
    <ol className="space-y-3">
      {products.map((product) => (
        <li key={product.productId} title={`${product.unitsSold} units · ${formatPrice(product.revenue)}`}>
          <Link to={`/products/${product.slug}`} className="text-sm text-slate-800 hover:text-brand-700 hover:underline">
            {product.name}
          </Link>
          {/* The bar leaves 4rem for its value, which sits right at the bar's tip. */}
          <div className="mt-1 flex items-center gap-2">
            <div
              className="h-3 rounded-r-[4px] bg-brand-600"
              style={{ width: `calc((100% - 4rem) * ${product.unitsSold / max})` }}
            />
            <span className="text-sm text-slate-700 tabular-nums">{product.unitsSold}</span>
          </div>
        </li>
      ))}
    </ol>
  )
}

function LowStock({ products }: { products: LowStockProduct[] }) {
  if (products.length === 0) return <p className="text-sm text-slate-500">Every active product is well stocked.</p>
  return (
    <ul className="divide-y divide-slate-100">
      {products.map((product) => (
        <li key={product.productId} className="flex items-center justify-between gap-3 py-2 text-sm">
          <Link to="/admin/products" className="truncate text-slate-800 hover:underline">
            {product.name}
          </Link>
          {/* Status uses an icon and a word, never color alone. */}
          {product.stockQuantity === 0 ? (
            <span className="shrink-0 rounded-full bg-red-100 px-2.5 py-0.5 text-xs font-semibold text-red-800">✕ Out of stock</span>
          ) : (
            <span className="shrink-0 rounded-full bg-amber-100 px-2.5 py-0.5 text-xs font-semibold text-amber-800">
              ⚠ {product.stockQuantity} left
            </span>
          )}
        </li>
      ))}
    </ul>
  )
}
