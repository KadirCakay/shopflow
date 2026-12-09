import type { AuthResponse, ProblemDetails } from '../types/api'
import { tokenStore } from './tokenStore'

const API_BASE = '/api'

/** Thrown for every non-2xx response; carries the server's ProblemDetails. */
export class ApiError extends Error {
  readonly status: number
  readonly problem: ProblemDetails

  constructor(status: number, problem: ProblemDetails) {
    super(problem.detail ?? problem.title ?? `Request failed with status ${status}`)
    this.name = 'ApiError'
    this.status = status
    this.problem = problem
  }

  /** Field errors of a 400 response, keyed by camelCase property name. */
  get fieldErrors(): Record<string, string[]> {
    return this.problem.errors ?? {}
  }
}

export interface RequestOptions {
  method?: 'GET' | 'POST' | 'PUT' | 'PATCH' | 'DELETE'
  body?: unknown
  headers?: Record<string, string>
  signal?: AbortSignal
}

// Single-flight refresh: if five requests get 401 at the same time, only one refresh call is made
// and all five wait for it. Without this, the rotated refresh token would be "reused" and the
// server would revoke the whole session.
let refreshInFlight: Promise<boolean> | null = null

export function refreshSession(): Promise<boolean> {
  refreshInFlight ??= (async () => {
    const refreshToken = tokenStore.getRefreshToken()
    if (!refreshToken) return false
    try {
      const response = await fetch(`${API_BASE}/auth/refresh`, {
        method: 'POST',
        headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify({ refreshToken }),
      })
      if (!response.ok) {
        tokenStore.clear()
        return false
      }
      tokenStore.setSession((await response.json()) as AuthResponse)
      return true
    } catch {
      return false
    } finally {
      refreshInFlight = null
    }
  })()
  return refreshInFlight
}

async function send(path: string, options: RequestOptions): Promise<Response> {
  const headers: Record<string, string> = { Accept: 'application/json', ...options.headers }
  if (options.body !== undefined) headers['Content-Type'] = 'application/json'
  const token = tokenStore.getAccessToken()
  if (token) headers.Authorization = `Bearer ${token}`

  return fetch(`${API_BASE}${path}`, {
    method: options.method ?? 'GET',
    headers,
    body: options.body === undefined ? undefined : JSON.stringify(options.body),
    signal: options.signal,
  })
}

async function toError(response: Response): Promise<ApiError> {
  let problem: ProblemDetails = { status: response.status, title: response.statusText }
  try {
    problem = (await response.json()) as ProblemDetails
  } catch {
    // Not JSON (e.g. a proxy error page); keep the generic problem.
  }
  return new ApiError(response.status, problem)
}

/**
 * Sends a request to the API. On 401 it refreshes the session once and repeats the request,
 * so components never deal with token expiry themselves.
 */
export async function api<T>(path: string, options: RequestOptions = {}): Promise<T> {
  let response = await send(path, options)

  if (response.status === 401 && tokenStore.getRefreshToken()) {
    if (await refreshSession()) {
      response = await send(path, options)
    }
  }

  if (!response.ok) throw await toError(response)
  return (await response.json()) as T
}

/** Sends a request whose successful response has no body (204 No Content). */
export async function apiNoContent(path: string, options: RequestOptions = {}): Promise<void> {
  let response = await send(path, options)

  if (response.status === 401 && tokenStore.getRefreshToken()) {
    if (await refreshSession()) {
      response = await send(path, options)
    }
  }

  if (!response.ok) throw await toError(response)
}

/** Builds "?a=1&b=2" from an object, skipping empty values. Arrays repeat the key: "?brand=A&brand=B". */
export function toQueryString(params: object): string {
  const search = new URLSearchParams()
  for (const [key, value] of Object.entries(params)) {
    const values: unknown[] = Array.isArray(value) ? value : [value]
    for (const item of values) {
      if (item !== undefined && item !== null && item !== '') search.append(key, String(item))
    }
  }
  const query = search.toString()
  return query ? `?${query}` : ''
}
