import { describe, expect, it } from 'vitest'
import { discountPercent, estimateDelivery } from './format'

describe('discountPercent', () => {
  it('rounds the saving to a whole percentage', () => {
    expect(discountPercent(80, 100)).toBe(20)
    expect(discountPercent(449.9, 599.9)).toBe(25)
  })

  it('is zero without a higher list price', () => {
    expect(discountPercent(100, null)).toBe(0)
    expect(discountPercent(100, 100)).toBe(0)
  })
})

describe('estimateDelivery', () => {
  it('counts only working days', () => {
    const friday = new Date(2026, 11, 4) // Fri 4 Dec 2026
    expect(estimateDelivery(friday, 2).getDate()).toBe(8) // Tue 8 Dec
  })

  it('adds plain days within a week', () => {
    const monday = new Date(2026, 11, 7)
    expect(estimateDelivery(monday, 2).getDate()).toBe(9)
  })
})
