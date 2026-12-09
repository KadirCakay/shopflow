import { screen, waitFor } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { afterEach, describe, expect, it, vi } from 'vitest'
import { tokenStore } from '../../api/tokenStore'
import { renderWithProviders } from '../../test/renderWithProviders'
import type { ProductListItem } from '../../types/api'
import { ProductCard } from './ProductCard'

const product: ProductListItem = {
  id: 'p1',
  name: 'Wireless Mouse M2',
  slug: 'wireless-mouse-m2',
  brand: 'Voltix',
  price: 80,
  listPrice: 100,
  stockQuantity: 3,
  imageUrl: '/images/products/wireless-mouse-m2.jpg',
  categoryId: 'c1',
  categoryName: 'Accessories',
  ratingAverage: 4.5,
  reviewCount: 12,
}

const jsonResponse = (body: unknown) => new Response(JSON.stringify(body), { status: 200, headers: { 'Content-Type': 'application/json' } })

describe('ProductCard', () => {
  afterEach(() => tokenStore.clear())

  it('shows brand, discount, rating, the original price and low stock', () => {
    renderWithProviders(<ProductCard product={product} />)

    expect(screen.getByText('Voltix')).toBeInTheDocument()
    expect(screen.getByText('-20%')).toBeInTheDocument()
    expect(screen.getByRole('img', { name: 'Rated 4.5 out of 5' })).toBeInTheDocument()
    expect(screen.getByText('(12)')).toBeInTheDocument()
    expect(screen.getByText(/Was/).parentElement).toHaveClass('line-through')
    expect(screen.getByText('Only 3 left')).toBeInTheDocument()
  })

  it('disables adding a sold-out product', () => {
    renderWithProviders(<ProductCard product={{ ...product, stockQuantity: 0 }} />)

    expect(screen.getByRole('button', { name: /out of stock/i })).toBeDisabled()
    expect(screen.getByText('Sold out')).toBeInTheDocument()
  })

  it('sends guests to sign in instead of adding to the cart', async () => {
    const fetchMock = vi.fn()
    vi.stubGlobal('fetch', fetchMock)
    renderWithProviders(<ProductCard product={product} />)

    await userEvent.click(screen.getByRole('button', { name: /add to cart/i }))

    expect(await screen.findByText('Sign-in page')).toBeInTheDocument()
    expect(fetchMock).not.toHaveBeenCalled()
  })

  it('adds to the cart for a signed-in customer and confirms with a toast', async () => {
    const fetchMock = vi.fn<(url: string, init?: RequestInit) => Promise<Response>>((url) =>
      Promise.resolve(jsonResponse(url.endsWith('/favorites/ids') ? [] : { items: [], totalQuantity: 1, subtotal: 80, savings: 20, hasUnavailableItems: false })),
    )
    vi.stubGlobal('fetch', fetchMock)
    tokenStore.setSession({
      accessToken: 'token',
      accessTokenExpiresAt: '2030-01-01T00:00:00Z',
      refreshToken: 'refresh',
      refreshTokenExpiresAt: '2030-01-08T00:00:00Z',
      user: { id: 'u1', email: 'ada@test.local', fullName: 'Ada Lovelace', roles: ['Customer'] },
    })
    renderWithProviders(<ProductCard product={product} />)

    await userEvent.click(screen.getByRole('button', { name: /add to cart/i }))

    expect(await screen.findByText('Added to cart')).toBeInTheDocument()
    await waitFor(() => expect(fetchMock).toHaveBeenCalledWith('/api/cart/items', expect.objectContaining({ method: 'POST' })))
    const body = JSON.parse(String(fetchMock.mock.calls.find(([url]) => url === '/api/cart/items')?.[1]?.body))
    expect(body).toEqual({ productId: 'p1', quantity: 1 })
  })
})
