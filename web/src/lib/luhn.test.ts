import { describe, expect, it } from 'vitest'
import { isValidLuhn } from './luhn'

describe('isValidLuhn', () => {
  it.each(['4111111111111111', '4000000000000002', '5555555555554444', '378282246310005'])('accepts %s', (number) => {
    expect(isValidLuhn(number)).toBe(true)
  })

  it.each([
    ['a wrong check digit', '4111111111111112'],
    ['too few digits', '41111111111'],
    ['too many digits', '41111111111111111111'],
    ['non-digits', '4111-1111-1111-1111'],
    ['an empty string', ''],
  ])('rejects %s', (_, number) => {
    expect(isValidLuhn(number)).toBe(false)
  })
})
