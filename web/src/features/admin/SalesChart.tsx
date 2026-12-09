import { Bar, BarChart, CartesianGrid, ResponsiveContainer, Tooltip, XAxis, YAxis } from 'recharts'
import type { TooltipContentProps } from 'recharts'
import { formatDay, formatPrice, formatPriceCompact } from '../../lib/format'
import type { DailySales } from '../../types/api'

// One series, so one color (brand-600, validated ≥ 3:1 against the white card) and no legend.
const BAR_COLOR = '#4f46e5'
const GRID_COLOR = '#e2e8f0' // slate-200: recessive hairline
const AXIS_TEXT = '#64748b' // slate-500: text token, never the series color

function SalesTooltip({ active, payload }: TooltipContentProps) {
  const day = payload[0]?.payload as DailySales | undefined
  if (!active || !day) return null
  return (
    <div className="rounded-lg border border-slate-200 bg-white px-3 py-2 text-sm shadow-md">
      <p className="font-medium text-slate-900">{formatDay(day.date)}</p>
      <p className="text-slate-700">{formatPrice(day.revenue)}</p>
      <p className="text-slate-500">
        {day.orderCount} {day.orderCount === 1 ? 'order' : 'orders'}
      </p>
    </div>
  )
}

/** Daily revenue as columns: ≤ 24px wide, rounded data end, square at the baseline. */
export function SalesChart({ days }: { days: DailySales[] }) {
  return (
    <div className="h-64 w-full" role="img" aria-label="Daily revenue chart. The same numbers are in the table below.">
      <ResponsiveContainer width="100%" height="100%">
        <BarChart data={days} margin={{ top: 8, right: 8, bottom: 0, left: 0 }} barCategoryGap={2}>
          <CartesianGrid vertical={false} stroke={GRID_COLOR} />
          <XAxis
            dataKey="date"
            tickFormatter={formatDay}
            tick={{ fill: AXIS_TEXT, fontSize: 12 }}
            tickLine={false}
            axisLine={{ stroke: GRID_COLOR }}
            minTickGap={24}
          />
          <YAxis
            tickFormatter={formatPriceCompact}
            tick={{ fill: AXIS_TEXT, fontSize: 12 }}
            tickLine={false}
            axisLine={false}
            width={64}
            allowDecimals={false}
          />
          <Tooltip content={SalesTooltip} cursor={{ fill: '#eef2ff' }} />
          <Bar dataKey="revenue" fill={BAR_COLOR} maxBarSize={24} radius={[4, 4, 0, 0]} isAnimationActive={false} />
        </BarChart>
      </ResponsiveContainer>
    </div>
  )
}
