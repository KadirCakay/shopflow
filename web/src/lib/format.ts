const currency = new Intl.NumberFormat('tr-TR', { style: 'currency', currency: 'TRY' })
const dateTime = new Intl.DateTimeFormat('en-GB', { dateStyle: 'medium', timeStyle: 'short' })
const date = new Intl.DateTimeFormat('en-GB', { dateStyle: 'medium' })

export const formatPrice = (value: number) => currency.format(value)
export const formatDateTime = (iso: string) => dateTime.format(new Date(iso))
export const formatDate = (iso: string) => date.format(new Date(iso))

/** Whole-number discount of a price against its list price: (100, 125) → 20. */
export function discountPercent(price: number, listPrice: number | null): number {
  if (listPrice === null || listPrice <= price) return 0
  return Math.round(((listPrice - price) / listPrice) * 100)
}

const compactCurrency = new Intl.NumberFormat('en-US', {
  style: 'currency',
  currency: 'TRY',
  currencyDisplay: 'narrowSymbol',
  notation: 'compact',
  maximumFractionDigits: 1,
})
const dayMonth = new Intl.DateTimeFormat('en-GB', { day: 'numeric', month: 'short', timeZone: 'UTC' })

/** Short money for chart axes: ₺12.9K. */
export const formatPriceCompact = (value: number) => compactCurrency.format(value)

/** "2026-12-05" (a UTC calendar day from the API) → "5 Dec". */
export const formatDay = (isoDay: string) => dayMonth.format(new Date(`${isoDay}T00:00:00Z`))

/** Today's UTC calendar day minus n days, as yyyy-MM-dd. */
export function utcDayString(daysAgo = 0): string {
  const day = new Date()
  day.setUTCDate(day.getUTCDate() - daysAgo)
  return day.toISOString().slice(0, 10)
}

const weekdayDate = new Intl.DateTimeFormat('en-GB', { weekday: 'long', day: 'numeric', month: 'long' })

/** Estimated delivery day: `businessDays` working days after `from`, skipping weekends. */
export function estimateDelivery(from: Date, businessDays = 2): Date {
  const day = new Date(from)
  let remaining = businessDays
  while (remaining > 0) {
    day.setDate(day.getDate() + 1)
    if (day.getDay() !== 0 && day.getDay() !== 6) remaining--
  }
  return day
}

export const formatWeekdayDate = (value: Date) => weekdayDate.format(value)
