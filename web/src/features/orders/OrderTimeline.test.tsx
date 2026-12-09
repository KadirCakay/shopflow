import { render, screen } from '@testing-library/react'
import { describe, expect, it } from 'vitest'
import type { Order } from '../../types/api'
import { OrderTimeline } from './OrderTimeline'

const base = {
  createdAt: '2026-12-05T10:00:00Z',
  paidAt: null,
  shippedAt: null,
  deliveredAt: null,
  cancelledAt: null,
} as const

const order = (fields: Partial<Order>) => ({ ...base, ...fields }) as Order

describe('OrderTimeline', () => {
  it('shows the four steps of a normal order, with dates only for steps that happened', () => {
    render(<OrderTimeline order={order({ status: 'Paid', paidAt: '2026-12-05T10:01:00Z' })} />)

    const steps = screen.getAllByRole('listitem').map((li) => li.textContent)
    expect(steps).toHaveLength(4)
    expect(steps[0]).toMatch(/^✓Placed/) // done: check mark + date
    expect(steps[1]).toMatch(/Paid.*2026/)
    expect(steps[2]).toBe('3Shipped') // not done yet: step number, no date
  })

  it('ends with Refunded for a paid order that was cancelled', () => {
    render(
      <OrderTimeline
        order={order({ status: 'Refunded', paidAt: '2026-12-05T10:01:00Z', cancelledAt: '2026-12-06T09:00:00Z' })}
      />,
    )

    const steps = screen.getAllByRole('listitem').map((li) => li.textContent ?? '')
    expect(steps.map((s) => s.replace(/[✓✕]/, '').split(/\d/)[0])).toEqual(['Placed', 'Paid', 'Refunded'])
  })

  it('skips Paid for an order whose payment failed', () => {
    render(<OrderTimeline order={order({ status: 'Cancelled', cancelledAt: '2026-12-05T10:01:00Z' })} />)

    expect(screen.queryByText('Paid')).not.toBeInTheDocument()
    expect(screen.getByText('Cancelled')).toBeInTheDocument()
  })
})
