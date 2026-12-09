const currency = new Intl.NumberFormat('tr-TR', { style: 'currency', currency: 'TRY' })
const dateTime = new Intl.DateTimeFormat('en-GB', { dateStyle: 'medium', timeStyle: 'short' })
const date = new Intl.DateTimeFormat('en-GB', { dateStyle: 'medium' })

export const formatPrice = (value: number) => currency.format(value)
export const formatDateTime = (iso: string) => dateTime.format(new Date(iso))
export const formatDate = (iso: string) => date.format(new Date(iso))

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
