import { useCallback, useState } from 'react'
import { Link } from 'react-router'
import { useAuth } from '../../features/auth/AuthContext'
import { useCart } from '../../features/cart/useCart'
import { useFavoriteIds } from '../../features/favorites/useFavorites'
import { CartIcon, HeartIcon, MenuIcon, ReturnIcon, ShieldIcon, TruckIcon } from '../Icons'
import { AccountMenu } from './AccountMenu'
import { CategoryNav } from './CategoryNav'
import { MobileDrawer } from './MobileDrawer'
import { SearchBox } from './SearchBox'

function Logo() {
  return (
    <Link to="/" className="flex shrink-0 items-center gap-2 text-xl font-extrabold tracking-tight text-white">
      <img src="/favicon.svg" alt="" className="h-8 w-8 rounded-lg bg-white p-0.5" />
      <span>
        Shop<span className="text-accent-500">Flow</span>
      </span>
    </Link>
  )
}

function CountBadge({ count }: { count: number }) {
  if (count <= 0) return null
  return (
    <span className="absolute -top-1.5 -right-1.5 flex h-5 min-w-5 items-center justify-center rounded-full bg-accent-500 px-1 text-[11px] font-bold text-white ring-2 ring-brand-950">
      {count > 99 ? '99+' : count}
    </span>
  )
}

export function Header() {
  const { user } = useAuth()
  const { data: cart } = useCart()
  const favorites = useFavoriteIds()
  const [drawerOpen, setDrawerOpen] = useState(false)
  const closeDrawer = useCallback(() => setDrawerOpen(false), [])
  const iconLink = 'relative flex items-center gap-2 rounded-lg px-2 py-1.5 hover:bg-white/10'

  return (
    <header className="sticky top-0 z-30 shadow-md">
      <div className="hidden bg-brand-950 text-xs text-brand-100 sm:block">
        <div className="container-page flex h-8 items-center justify-center gap-6 border-b border-white/10">
          <span className="flex items-center gap-1.5">
            <TruckIcon size={14} /> Free shipping on every order
          </span>
          <span className="flex items-center gap-1.5">
            <ReturnIcon size={14} /> 14-day easy returns
          </span>
          <span className="hidden items-center gap-1.5 md:flex">
            <ShieldIcon size={14} /> Secure checkout (demo: no real payments)
          </span>
        </div>
      </div>

      <div className="bg-brand-950 text-white">
        <div className="container-page flex flex-wrap items-center gap-x-3 gap-y-2 py-2.5 md:flex-nowrap md:gap-6">
          <button type="button" onClick={() => setDrawerOpen(true)} className="rounded-lg p-1.5 hover:bg-white/10 md:hidden" aria-label="Open menu">
            <MenuIcon size={24} />
          </button>
          <Logo />
          <div className="order-last w-full md:order-none md:flex-1">
            <SearchBox />
          </div>
          <nav className="ml-auto flex items-center gap-1 sm:gap-2" aria-label="Account">
            <AccountMenu />
            <Link to={user ? '/favorites' : '/login'} className={iconLink} aria-label="Favorites">
              <HeartIcon size={22} />
              <span className="hidden text-sm font-semibold lg:inline">Favorites</span>
              <CountBadge count={favorites.data?.length ?? 0} />
            </Link>
            <Link to="/cart" className={iconLink} aria-label={`Cart, ${cart?.totalQuantity ?? 0} items`}>
              <CartIcon size={24} />
              <span className="hidden text-sm font-semibold lg:inline">Cart</span>
              <CountBadge count={cart?.totalQuantity ?? 0} />
            </Link>
          </nav>
        </div>
      </div>

      <CategoryNav />
      <MobileDrawer open={drawerOpen} onClose={closeDrawer} />
    </header>
  )
}
