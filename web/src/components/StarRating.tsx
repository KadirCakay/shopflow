import { useId } from 'react'
import { StarShape } from './Icons'

interface StarRatingProps {
  value: number
  size?: number
  /** Review count shown after the stars, e.g. "(12)". */
  count?: number
  className?: string
}

/** Read-only 0–5 star rating; fractional values fill a star partially (4.5 → four and a half stars). */
export function StarRating({ value, size = 16, count, className = '' }: StarRatingProps) {
  const id = useId()
  const rounded = Math.round(value * 10) / 10
  return (
    <span className={`inline-flex items-center gap-1 ${className}`}>
      <span className="inline-flex" role="img" aria-label={`Rated ${rounded} out of 5`}>
        {[0, 1, 2, 3, 4].map((i) => {
          const fill = Math.max(0, Math.min(1, value - i))
          return (
            <svg key={i} width={size} height={size} viewBox="0 0 24 24" aria-hidden="true">
              <defs>
                <linearGradient id={`${id}-${i}`}>
                  <stop offset={fill} stopColor="#f59e0b" />
                  <stop offset={fill} stopColor="#e2e8f0" />
                </linearGradient>
              </defs>
              <StarShape fill={`url(#${id}-${i})`} />
            </svg>
          )
        })}
      </span>
      {count !== undefined && <span className="text-xs text-slate-500">({count})</span>}
    </span>
  )
}

interface StarInputProps {
  value: number
  onChange: (value: number) => void
  size?: number
}

const ratingLabels = ['', 'Terrible', 'Poor', 'Average', 'Good', 'Excellent']

/** Clickable 1–5 star picker, built on radio buttons so it works with the keyboard and screen readers. */
export function StarInput({ value, onChange, size = 28 }: StarInputProps) {
  const name = useId()
  return (
    <fieldset className="flex items-center gap-3">
      <legend className="sr-only">Your rating</legend>
      <div className="flex">
        {[1, 2, 3, 4, 5].map((star) => (
          <label key={star} className="cursor-pointer p-0.5">
            <input
              type="radio"
              name={name}
              value={star}
              checked={value === star}
              onChange={() => onChange(star)}
              className="peer sr-only"
              aria-label={`${star} star${star > 1 ? 's' : ''}`}
            />
            <svg
              width={size}
              height={size}
              viewBox="0 0 24 24"
              aria-hidden="true"
              className="rounded transition peer-focus-visible:ring-2 peer-focus-visible:ring-brand-500"
            >
              <StarShape fill={star <= value ? '#f59e0b' : '#e2e8f0'} />
            </svg>
          </label>
        ))}
      </div>
      <span className="text-sm text-slate-600">{ratingLabels[value] ?? ''}</span>
    </fieldset>
  )
}
