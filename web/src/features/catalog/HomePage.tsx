import { useQuery } from '@tanstack/react-query'
import { Link } from 'react-router'
import { catalogApi } from '../../api/endpoints'
import { EmptyState, ErrorMessage, Spinner } from '../../components/States'
import { queryKeys } from '../../lib/queryKeys'
import { ProductCard } from './ProductCard'
import { useCategories } from './useCategories'

const featuredQuery = { sort: 'newest', pageSize: 8 } as const

export function HomePage() {
  const categories = useCategories()
  const featured = useQuery({ queryKey: queryKeys.products(featuredQuery), queryFn: () => catalogApi.products(featuredQuery) })

  return (
    <div className="space-y-12">
      <section className="rounded-2xl bg-gradient-to-br from-brand-600 to-indigo-800 px-6 py-14 text-white sm:px-12">
        <h1 className="text-3xl font-bold sm:text-4xl">Everything you need, delivered.</h1>
        <p className="mt-3 max-w-xl text-brand-100">Electronics, books, home and outdoor gear — with real-time stock and safe checkout.</p>
        <Link to="/products" className="btn mt-6 bg-white text-brand-700 hover:bg-brand-50">
          Browse products →
        </Link>
      </section>

      <section>
        <h2 className="mb-4 text-xl font-semibold">Categories</h2>
        {categories.isPending ? (
          <Spinner />
        ) : categories.isError ? (
          <ErrorMessage error={categories.error} onRetry={() => categories.refetch()} />
        ) : (
          <div className="flex flex-wrap gap-2">
            {categories.data.map((category) => (
              <Link
                key={category.id}
                to={`/products?categoryId=${category.id}`}
                className="rounded-full border border-slate-200 bg-white px-4 py-2 text-sm font-medium shadow-sm hover:border-brand-500 hover:text-brand-700"
              >
                {category.name}
              </Link>
            ))}
          </div>
        )}
      </section>

      <section>
        <h2 className="mb-4 text-xl font-semibold">New arrivals</h2>
        {featured.isPending ? (
          <Spinner />
        ) : featured.isError ? (
          <ErrorMessage error={featured.error} onRetry={() => featured.refetch()} />
        ) : featured.data.items.length === 0 ? (
          <EmptyState title="No products yet" />
        ) : (
          <div className="grid grid-cols-2 gap-4 md:grid-cols-4">
            {featured.data.items.map((product) => (
              <ProductCard key={product.id} product={product} />
            ))}
          </div>
        )}
      </section>
    </div>
  )
}
