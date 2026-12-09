import { describe, expect, it } from 'vitest'
import type { Category } from '../../types/api'
import { activeFilters, applyFilterChange, findCategory, parseProductQuery } from './productFilters'

const tree: Category[] = [
  {
    id: 'el',
    name: 'Electronics',
    slug: 'electronics',
    parentId: null,
    children: [{ id: 'lap', name: 'Laptops', slug: 'laptops', parentId: 'el', children: [] }],
  },
]

describe('parseProductQuery', () => {
  it('reads every filter from the URL', () => {
    const query = parseProductQuery(
      new URLSearchParams('search=mouse&categoryId=el&minPrice=100&maxPrice=500&brand=Voltix&brand=Sonora&minRating=4&inStock=true&onSale=true&sort=rating&page=2'),
    )

    expect(query).toMatchObject({
      search: 'mouse',
      categoryId: 'el',
      minPrice: 100,
      maxPrice: 500,
      brand: ['Voltix', 'Sonora'],
      minRating: 4,
      inStock: true,
      onSale: true,
      sort: 'rating',
      page: 2,
    })
  })

  it('ignores invalid values instead of sending them to the API', () => {
    const query = parseProductQuery(new URLSearchParams('minPrice=abc&minRating=9&sort=random&page=-3&inStock=yes'))

    expect(query.minPrice).toBeUndefined()
    expect(query.minRating).toBeUndefined()
    expect(query.sort).toBe('newest')
    expect(query.page).toBe(1)
    expect(query.inStock).toBeUndefined()
  })
})

describe('applyFilterChange', () => {
  it('resets to the first page when a filter changes', () => {
    const next = applyFilterChange(new URLSearchParams('page=3&sort=rating'), { onSale: 'true' })

    expect(next.toString()).toBe('sort=rating&onSale=true')
  })

  it('keeps the other filters when only the page changes', () => {
    const next = applyFilterChange(new URLSearchParams('onSale=true'), { page: '2' })

    expect(next.get('onSale')).toBe('true')
    expect(next.get('page')).toBe('2')
  })

  it('replaces the brand list', () => {
    const next = applyFilterChange(new URLSearchParams('brand=A&brand=B'), { brand: ['B', 'C'] })

    expect(next.getAll('brand')).toEqual(['B', 'C'])
  })
})

describe('findCategory', () => {
  it('finds a sub-category together with its parent', () => {
    const match = findCategory(tree, 'lap')

    expect(match?.category.name).toBe('Laptops')
    expect(match?.parent?.name).toBe('Electronics')
  })
})

describe('activeFilters', () => {
  it('creates a removable chip per filter', () => {
    const chips = activeFilters({ categoryId: 'lap', brand: ['Voltix', 'Sonora'], maxPrice: 500, onSale: true }, tree, (n) => `₺${n}`)

    expect(chips.map((c) => c.label)).toEqual(['Laptops', 'Voltix', 'Sonora', 'Under ₺500', 'On sale'])
    expect(chips.find((c) => c.label === 'Voltix')?.change).toEqual({ brand: ['Sonora'] })
  })
})
