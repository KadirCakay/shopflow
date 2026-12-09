import { CheckIcon } from '../../components/Icons'

const steps = ['Cart', 'Delivery & payment', 'Confirmation']

/** Progress indicator: "Cart ✓ — Delivery & payment — Confirmation". `current` is 0-based. */
export function CheckoutSteps({ current }: { current: number }) {
  return (
    <ol className="mb-6 flex items-center gap-2 text-sm" aria-label="Checkout progress">
      {steps.map((step, index) => {
        const done = index < current
        const active = index === current
        return (
          <li key={step} className="flex flex-1 items-center gap-2 last:flex-none" aria-current={active ? 'step' : undefined}>
            <span
              className={`flex h-7 w-7 shrink-0 items-center justify-center rounded-full text-xs font-bold ${done ? 'bg-emerald-600 text-white' : active ? 'bg-brand-600 text-white' : 'bg-slate-200 text-slate-500'}`}
            >
              {done ? <CheckIcon size={14} /> : index + 1}
            </span>
            <span className={`whitespace-nowrap ${active ? 'font-semibold text-slate-900' : 'text-slate-500'} ${active ? '' : 'hidden sm:inline'}`}>{step}</span>
            {index < steps.length - 1 && <span className={`h-0.5 flex-1 rounded ${done ? 'bg-emerald-600' : 'bg-slate-200'}`} />}
          </li>
        )
      })}
    </ol>
  )
}
