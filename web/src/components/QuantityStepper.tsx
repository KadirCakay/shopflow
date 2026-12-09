import { MinusIcon, PlusIcon } from './Icons'

interface QuantityStepperProps {
  value: number
  max: number
  onChange: (value: number) => void
  disabled?: boolean
  size?: 'sm' | 'md'
  label?: string
}

/** − [n] + control. The value is always kept between 1 and max. */
export function QuantityStepper({ value, max, onChange, disabled, size = 'md', label = 'Quantity' }: QuantityStepperProps) {
  const clamp = (n: number) => Math.max(1, Math.min(Math.max(1, max), n))
  const button = `flex items-center justify-center text-slate-600 transition hover:bg-slate-100 disabled:cursor-not-allowed disabled:opacity-40 ${size === 'sm' ? 'h-8 w-8' : 'h-10 w-10'}`
  return (
    <div className="inline-flex items-center rounded-lg border border-slate-300 bg-white" role="group" aria-label={label}>
      <button type="button" className={`${button} rounded-l-lg`} onClick={() => onChange(clamp(value - 1))} disabled={disabled || value <= 1} aria-label="Decrease quantity">
        <MinusIcon size={16} />
      </button>
      <input
        type="number"
        inputMode="numeric"
        aria-label={label}
        className={`border-x border-slate-200 text-center text-sm font-semibold focus:outline-none [appearance:textfield] [&::-webkit-inner-spin-button]:appearance-none ${size === 'sm' ? 'h-8 w-10' : 'h-10 w-12'}`}
        value={value}
        min={1}
        max={max}
        disabled={disabled}
        onChange={(e) => onChange(clamp(Number(e.target.value) || 1))}
      />
      <button type="button" className={`${button} rounded-r-lg`} onClick={() => onChange(clamp(value + 1))} disabled={disabled || value >= max} aria-label="Increase quantity">
        <PlusIcon size={16} />
      </button>
    </div>
  )
}
