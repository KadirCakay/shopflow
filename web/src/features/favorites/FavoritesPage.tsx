import { Link } from 'react-router'
import { HeartIcon } from '../../components/Icons'
import { ProductGridSkeleton } from '../../components/Skeleton'
import { ErrorMessage } from '../../components/States'
import { usePageTitle } from '../../hooks/usePageTitle'
import { ProductCard } from '../catalog/ProductCard'
import { useFavorites } from './useFavorites'

const gridClass = 'grid grid-cols-2 gap-3 sm:gap-4 lg:grid-cols-3 xl:grid-cols-4'

export function FavoritesPage() {
  usePageTitle('Favorites')
  const favorites = useFavorites()

  return (
    <div>
      <h1 className="mb-4 text-2xl font-bold">Favorites</h1>
      {favorites.isPending ? (
        <ProductGridSkeleton count={4} className={gridClass} />
      ) : favorites.isError ? (
        <ErrorMessage error={favorites.error} onRetry={() => favorites.refetch()} />
      ) : favorites.data.length === 0 ? (
        <div className="card flex flex-col items-center gap-3 px-6 py-14 text-center">
          <span className="flex h-16 w-16 items-center justify-center rounded-full bg-rose-50 text-rose-500">
            <HeartIcon size={32} />
          </span>
          <p className="text-lg font-semibold">No favorites yet</p>
          <p className="text-sm text-slate-500">Tap the heart on any product to save it here for later.</p>
          <Link to="/products" className="btn-primary mt-2">
            Discover products
          </Link>
        </div>
      ) : (
        <>
          <p className="mb-3 text-sm text-slate-500">
            {favorites.data.length} saved {favorites.data.length === 1 ? 'product' : 'products'}
          </p>
          <div className={gridClass}>
            {favorites.data.map((product) => (
              <ProductCard key={product.id} product={product} />
            ))}
          </div>
        </>
      )}
    </div>
  )
}
