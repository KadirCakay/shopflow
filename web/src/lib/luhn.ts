/**
 * Luhn checksum, same algorithm as the server's CardNumber.IsValidLuhn. Checked in the browser
 * for instant feedback; the server checks again because client-side checks can be bypassed.
 */
export function isValidLuhn(digits: string): boolean {
  if (!/^[0-9]{12,19}$/.test(digits)) return false
  let sum = 0
  let doubleIt = false
  for (let i = digits.length - 1; i >= 0; i--) {
    let digit = Number(digits[i])
    if (doubleIt) {
      digit *= 2
      if (digit > 9) digit -= 9
    }
    sum += digit
    doubleIt = !doubleIt
  }
  return sum % 10 === 0
}
