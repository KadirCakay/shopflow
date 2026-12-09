import { useQuery } from '@tanstack/react-query'
import { Link } from 'react-router'
import { catalogApi } from '../../api/endpoints'
import { ClockIcon, StarShape, TagIcon } from '../../components/Icons'
import { categoryImage } from '../../components/layout/categoryImages'
import { Skeleton } from '../../components/Skeleton'
import { ErrorMessage } from '../../components/States'
import { usePageTitle } from '../../hooks/usePageTitle'
import { queryKeys } from '../../lib/queryKeys'
import type { Category, ProductQuery } from '../../types/api'
import { HeroCarousel, type HeroSlide } from './HeroCarousel'
import { ProductRow } from './ProductRow'
import { useRecentlyViewed } from './recentlyViewed'
import { useCategories } from './useCategories'

const dealsQuery: ProductQuery = { onSale: true, sort: 'discount', pageSize: 12 }
const topRatedQuery: ProductQuery = { sort: 'rating', minRating: 4, pageSize: 12 }
const newestQuery: ProductQuery = { sort: 'newest', pageSize: 12 }

function useProducts(query: ProductQuery) {
  return useQuery({ queryKey: queryKeys.products(query), queryFn: () => catalogApi.products(query) })
}

/** Link to a category by slug; the API filters by id, so it is looked up in the loaded tree. */
function categoryLink(categories: Category[], slug: string) {
  const all = categories.flatMap((c) => [c, ...c.children])
  const category = all.find((c) => c.slug === slug)
  return category ? `/products?categoryId=${category.id}` : '/products'
}

function StarIcon() {
  return (
    <svg width={20} height={20} viewBox="0 0 24 24" aria-hidden="true">
      <StarShape fill="#f59e0b" />
    </svg>
  )
}

export function HomePage() {
  usePageTitle(undefined)
  const categories = useCategories()
  const deals = useProducts(dealsQuery)
  const topRated = useProducts(topRatedQuery)
  const newest = useProducts(newestQuery)
  const brands = useQuery({ queryKey: queryKeys.brands(), queryFn: () => catalogApi.brands(), staleTime: 10 * 60_000 })
  const recentlyViewed = useRecentlyViewed()

  const tree = categories.data ?? []
  const slides: HeroSlide[] = [
    {
      eyebrow: 'Tech week',
      title: 'Laptops, phones and audio on sale',
      text: 'Save up to 25% on selected laptops, headphones and accessories. Free shipping on every order.',
      cta: 'Shop electronics',
      to: categoryLink(tree, 'electronics'),
      image: '/images/products/noise-cancelling-headphones.jpg',
      background: 'bg-gradient-to-br from-brand-700 via-brand-800 to-brand-950',
    },
    {
      eyebrow: 'Home & kitchen',
      title: 'Brew café-quality coffee at home',
      text: 'Espresso machines, cast-iron cookware and dinnerware for everyday cooking.',
      cta: 'Discover the kitchen',
      to: categoryLink(tree, 'kitchen'),
      image: '/images/products/espresso-machine-barista.jpg',
      background: 'bg-gradient-to-br from-amber-700 via-orange-700 to-rose-800',
    },
    {
      eyebrow: 'Weekend ready',
      title: 'Gear up for the great outdoors',
      text: 'Tents, stoves and thermoses that are light enough to carry and tough enough to last.',
      cta: 'Shop outdoor',
      to: categoryLink(tree, 'sports-outdoor'),
      image: '/images/products/2-person-dome-tent.jpg',
      background: 'bg-gradient-to-br from-emerald-700 via-teal-800 to-slate-900',
    },
  ]

  const popularBrands = [...(brands.data ?? [])].sort((a, b) => b.productCount - a.productCount).slice(0, 10)

  return (
    <div className="space-y-10">
      <HeroCarousel slides={slides} />

      <section aria-label="Shop by category">
        <h2 className="mb-4 text-xl font-bold">Shop by category</h2>
        {categories.isError ? (
          <ErrorMessage error={categories.error} onRetry={() => categories.refetch()} />
        ) : (
          <div className="grid grid-cols-3 gap-3 sm:grid-cols-6 sm:gap-4">
            {categories.isPending
              ? Array.from({ length: 6 }, (_, i) => <Skeleton key={i} className="aspect-square rounded-2xl" />)
              : tree.map((category) => (
                  <Link key={category.id} to={`/products?categoryId=${category.id}`} className="group text-center">
                    <div className="overflow-hidden rounded-2xl bg-white shadow-sm ring-1 ring-slate-200 transition group-hover:shadow-md group-hover:ring-brand-300">
                      <img src={categoryImage(category.slug)} alt="" className="aspect-square w-full object-cover transition duration-300 group-hover:scale-105" />
                    </div>
                    <span className="mt-2 block text-sm font-medium text-slate-700 group-hover:text-brand-700">{category.name}</span>
                  </Link>
                ))}
          </div>
        )}
      </section>

      <div className="rounded-2xl bg-white p-4 shadow-sm ring-1 ring-slate-200 sm:p-6">
        <ProductRow
          title="Today's deals"
          subtitle="Limited-time discounts on popular products"
          icon={<ClockIcon className="text-accent-600" />}
          products={deals.data?.items}
          isLoading={deals.isPending}
          seeAllTo="/products?onSale=true&sort=discount"
        />
      </div>

      <section className="grid gap-4 md:grid-cols-2" aria-label="Promotions">
        <Link to={categoryLink(tree, 'books')} className="group relative flex min-h-44 items-center overflow-hidden rounded-2xl bg-slate-900 p-6 text-white">
          <img src="/images/products/designing-data-intensive-applications.jpg" alt="" className="absolute inset-0 h-full w-full object-cover opacity-40 transition duration-500 group-hover:scale-105" />
          <div className="relative">
            <p className="text-sm font-semibold text-accent-100 uppercase">Developer bookshelf</p>
            <p className="mt-1 text-2xl font-bold">Books every developer should read</p>
            <span className="mt-3 inline-block text-sm font-semibold underline">Browse books →</span>
          </div>
        </Link>
        <Link to={categoryLink(tree, 'fitness')} className="group relative flex min-h-44 items-center overflow-hidden rounded-2xl bg-slate-900 p-6 text-white">
          <img src="/images/products/yoga-mat-pro-6-mm.jpg" alt="" className="absolute inset-0 h-full w-full object-cover opacity-40 transition duration-500 group-hover:scale-105" />
          <div className="relative">
            <p className="text-sm font-semibold text-accent-100 uppercase">New year, new you</p>
            <p className="mt-1 text-2xl font-bold">Home gym essentials</p>
            <span className="mt-3 inline-block text-sm font-semibold underline">Shop fitness →</span>
          </div>
        </Link>
      </section>

      <ProductRow
        title="Top rated"
        subtitle="Loved by our customers: 4 stars and up"
        icon={<StarIcon />}
        products={topRated.data?.items}
        isLoading={topRated.isPending}
        seeAllTo="/products?sort=rating&minRating=4"
      />

      {popularBrands.length > 0 && (
        <section aria-label="Popular brands">
          <h2 className="mb-3 flex items-center gap-2 text-xl font-bold">
            <TagIcon className="text-brand-600" /> Popular brands
          </h2>
          <div className="flex flex-wrap gap-2">
            {popularBrands.map((brand) => (
              <Link
                key={brand.name}
                to={`/products?brand=${encodeURIComponent(brand.name)}`}
                className="rounded-full border border-slate-200 bg-white px-4 py-2 text-sm font-semibold text-slate-700 shadow-sm transition hover:border-brand-400 hover:text-brand-700"
              >
                {brand.name} <span className="font-normal text-slate-400">({brand.productCount})</span>
              </Link>
            ))}
          </div>
        </section>
      )}

      <ProductRow title="New arrivals" subtitle="Just added to the store" products={newest.data?.items} isLoading={newest.isPending} seeAllTo="/products?sort=newest" />

      {recentlyViewed.length > 0 && <ProductRow title="Recently viewed" products={recentlyViewed} />}
    </div>
  )
}
