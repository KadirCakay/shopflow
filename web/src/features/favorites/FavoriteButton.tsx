import { HeartIcon } from '../../components/Icons'
import { useFavoriteIds, useToggleFavorite } from './useFavorites'

interface FavoriteButtonProps {
  productId: string
  productName: string
  variant?: 'icon' | 'button'
}

export function FavoriteButton({ productId, productName, variant = 'icon' }: FavoriteButtonProps) {
  const ids = useFavoriteIds()
  const toggle = useToggleFavorite()
  const isFavorite = ids.data?.includes(productId) ?? false
  const label = isFavorite ? `Remove ${productName} from favorites` : `Add ${productName} to favorites`

  const onClick = (event: React.MouseEvent) => {
    event.preventDefault() // the button sits inside a product link
    event.stopPropagation()
    toggle(productId, !isFavorite)
  }

  if (variant === 'button') {
    return (
      <button type="button" onClick={onClick} aria-pressed={isFavorite} aria-label={label} className="btn-secondary h-12 px-4">
        <HeartIcon filled={isFavorite} className={isFavorite ? 'text-rose-500' : ''} />
        <span className="hidden sm:inline">{isFavorite ? 'Saved' : 'Save'}</span>
      </button>
    )
  }

  return (
    <button
      type="button"
      onClick={onClick}
      aria-pressed={isFavorite}
      aria-label={label}
      className={`flex h-9 w-9 items-center justify-center rounded-full bg-white/95 shadow-sm ring-1 ring-slate-200 transition hover:scale-110 ${isFavorite ? 'text-rose-500' : 'text-slate-500 hover:text-rose-500'}`}
    >
      <HeartIcon size={18} filled={isFavorite} />
    </button>
  )
}
