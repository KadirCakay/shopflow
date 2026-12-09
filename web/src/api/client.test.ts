import { beforeEach, describe, expect, it, vi } from 'vitest'
import type { AuthResponse } from '../types/api'
import { ApiError, api, apiNoContent, toQueryString } from './client'
import { tokenStore } from './tokenStore'

function session(accessToken: string, refreshToken: string): AuthResponse {
  return {
    accessToken,
    accessTokenExpiresAt: '2030-01-01T00:00:00Z',
    refreshToken,
    refreshTokenExpiresAt: '2030-01-08T00:00:00Z',
    user: { id: 'u1', email: 'ada@test.local', fullName: 'Ada Lovelace', roles: ['Customer'] },
  }
}

const json = (body: unknown, status = 200) =>
  new Response(JSON.stringify(body), { status, headers: { 'Content-Type': 'application/json' } })

const authHeader = (init?: RequestInit) => (init?.headers as Record<string, string> | undefined)?.Authorization

/**
 * A fake API: protected calls succeed only with the "fresh" token; /auth/refresh swaps the
 * refresh token for the fresh access token after a short delay (so concurrent calls overlap).
 */
function fakeServer({ refreshSucceeds = true } = {}) {
  return vi.fn(async (url: string, init?: RequestInit) => {
    if (url === '/api/auth/refresh') {
      await new Promise((resolve) => setTimeout(resolve, 10))
      return refreshSucceeds ? json(session('fresh', 'refresh-2')) : json({ title: 'Invalid refresh token' }, 401)
    }
    return authHeader(init) === 'Bearer fresh' ? json({ ok: true, url }) : json({ title: 'Unauthorized' }, 401)
  })
}

const refreshCalls = (fetchMock: ReturnType<typeof fakeServer>) =>
  fetchMock.mock.calls.filter(([url]) => url === '/api/auth/refresh').length

describe('api client', () => {
  beforeEach(() => {
    tokenStore.clear()
  })

  it('sends the access token as a Bearer header', async () => {
    const fetchMock = fakeServer()
    vi.stubGlobal('fetch', fetchMock)
    tokenStore.setSession(session('fresh', 'refresh-1'))

    await api('/cart')

    expect(authHeader(fetchMock.mock.calls[0]?.[1])).toBe('Bearer fresh')
  })

  it('refreshes an expired access token once and repeats the request', async () => {
    const fetchMock = fakeServer()
    vi.stubGlobal('fetch', fetchMock)
    tokenStore.setSession(session('expired', 'refresh-1'))

    const result = await api<{ ok: boolean }>('/cart')

    expect(result.ok).toBe(true)
    expect(refreshCalls(fetchMock)).toBe(1)
    expect(tokenStore.getRefreshToken()).toBe('refresh-2') // rotated
  })

  it('makes a single refresh call when several requests get 401 at the same time', async () => {
    const fetchMock = fakeServer()
    vi.stubGlobal('fetch', fetchMock)
    tokenStore.setSession(session('expired', 'refresh-1'))

    // Without single-flight each request would send the same refresh token; the server would see
    // the rotated token reused and revoke the whole session.
    const results = await Promise.all([api('/cart'), api('/orders'), api('/addresses')])

    expect(results).toHaveLength(3)
    expect(refreshCalls(fetchMock)).toBe(1)
  })

  it('clears the session and throws a 401 ApiError when the refresh token is rejected', async () => {
    vi.stubGlobal('fetch', fakeServer({ refreshSucceeds: false }))
    tokenStore.setSession(session('expired', 'refresh-1'))

    const error = await api('/cart').catch((e: unknown) => e)

    expect(error).toBeInstanceOf(ApiError)
    expect((error as ApiError).status).toBe(401)
    expect(tokenStore.getRefreshToken()).toBeNull()
    expect(tokenStore.getUser()).toBeNull()
  })

  it('exposes the field errors of a 400 ProblemDetails response', async () => {
    vi.stubGlobal(
      'fetch',
      vi.fn(async () => json({ title: 'One or more validation errors occurred.', status: 400, errors: { quantity: ['Too many.'] } }, 400)),
    )

    const error = (await api('/cart/items', { method: 'POST', body: {} }).catch((e: unknown) => e)) as ApiError

    expect(error.status).toBe(400)
    expect(error.fieldErrors).toEqual({ quantity: ['Too many.'] })
  })

  it('resolves apiNoContent on 204 without reading a body', async () => {
    vi.stubGlobal('fetch', vi.fn(async () => new Response(null, { status: 204 })))

    await expect(apiNoContent('/cart', { method: 'DELETE' })).resolves.toBeUndefined()
  })
})

describe('toQueryString', () => {
  it('skips empty, null and undefined values', () => {
    expect(toQueryString({ search: '', page: 2, categoryId: undefined, sort: null, maxPrice: 0 })).toBe('?page=2&maxPrice=0')
  })

  it('repeats the key for every array value', () => {
    expect(toQueryString({ brand: ['Voltix', 'Sonora', ''], onSale: true })).toBe('?brand=Voltix&brand=Sonora&onSale=true')
  })

  it('returns an empty string when nothing is set', () => {
    expect(toQueryString({ search: '' })).toBe('')
  })
})
