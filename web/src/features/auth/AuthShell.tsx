import type { ReactNode } from 'react'
import { CheckIcon } from '../../components/Icons'
import { usePageTitle } from '../../hooks/usePageTitle'

const benefits = ['Track your orders from checkout to delivery', 'Save favorites and find them on any device', 'Review products you have bought', 'Faster checkout with saved addresses']

/** Two-column frame of the sign-in and registration pages: benefits on the left, the form on the right. */
export function AuthShell({ title, subtitle, children }: { title: string; subtitle: string; children: ReactNode }) {
  usePageTitle(title)
  return (
    <div className="mx-auto grid max-w-5xl overflow-hidden rounded-2xl bg-white shadow-sm ring-1 ring-slate-200 md:grid-cols-2">
      <div className="relative hidden bg-brand-950 p-10 text-white md:block">
        <img src="/images/products/merino-wool-sweater.jpg" alt="" className="absolute inset-0 h-full w-full object-cover opacity-20" />
        <div className="relative space-y-6">
          <p className="text-2xl font-extrabold">
            Shop<span className="text-accent-500">Flow</span>
          </p>
          <p className="text-3xl leading-tight font-bold">Everything you love, delivered to your door.</p>
          <ul className="space-y-3">
            {benefits.map((benefit) => (
              <li key={benefit} className="flex items-start gap-3 text-brand-100">
                <span className="mt-0.5 flex h-5 w-5 shrink-0 items-center justify-center rounded-full bg-accent-500 text-white">
                  <CheckIcon size={12} />
                </span>
                {benefit}
              </li>
            ))}
          </ul>
        </div>
      </div>
      <div className="p-6 sm:p-10">
        <h1 className="text-2xl font-bold text-slate-900">{title}</h1>
        <p className="mt-1 mb-6 text-sm text-slate-500">{subtitle}</p>
        {children}
      </div>
    </div>
  )
}
