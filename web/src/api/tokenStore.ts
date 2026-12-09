import type { AuthResponse, User } from '../types/api'

/**
 * Where the tokens live:
 * - access token: only in memory (a module variable). It is short-lived (15 min) and is
 *   gone after a page reload, which limits the damage of an XSS bug.
 * - refresh token: localStorage, so the session survives a reload. On start-up the app
 *   exchanges it for a fresh access token.
 */
const REFRESH_TOKEN_KEY = 'shopflow.refreshToken'

let accessToken: string | null = null
let currentUser: User | null = null
const listeners = new Set<(user: User | null) => void>()

function notify() {
  listeners.forEach((listener) => listener(currentUser))
}

export const tokenStore = {
  getAccessToken: () => accessToken,
  getRefreshToken: () => localStorage.getItem(REFRESH_TOKEN_KEY),
  getUser: () => currentUser,

  setSession(auth: AuthResponse) {
    accessToken = auth.accessToken
    currentUser = auth.user
    localStorage.setItem(REFRESH_TOKEN_KEY, auth.refreshToken)
    notify()
  },

  clear() {
    accessToken = null
    currentUser = null
    localStorage.removeItem(REFRESH_TOKEN_KEY)
    notify()
  },

  subscribe(listener: (user: User | null) => void) {
    listeners.add(listener)
    return () => {
      listeners.delete(listener)
    }
  },
}
