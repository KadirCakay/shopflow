// Marketing pictures for the top-level categories (mega menu, home page tiles). Unknown categories, such
// as ones an admin adds later, fall back to a generic picture.
const images: Record<string, string> = {
  electronics: '/images/products/ultrabook-pro-14.jpg',
  'home-living': '/images/products/scandinavian-floor-lamp.jpg',
  'sports-outdoor': '/images/products/2-person-dome-tent.jpg',
  books: '/images/products/the-pragmatic-programmer.jpg',
  fashion: '/images/products/denim-jacket.jpg',
  'toys-games': '/images/products/wooden-chess-set.jpg',
}

export const categoryImage = (slug: string) => images[slug] ?? '/images/products/indoor-plant-pot-set.jpg'
