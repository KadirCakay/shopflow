import { ApiError } from '../api/client'

/** Turns any thrown value into a message a user can read; field errors of a 400 are joined. */
export function errorMessage(error: unknown): string {
  if (error instanceof ApiError) {
    const fieldMessages = Object.values(error.fieldErrors).flat()
    return fieldMessages.length > 0 ? fieldMessages.join(' ') : error.message
  }
  return error instanceof Error ? error.message : 'Something went wrong.'
}
