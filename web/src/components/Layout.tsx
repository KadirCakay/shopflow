import { useState } from 'react'
import { Link, NavLink, Outlet, useNavigate } from 'react-router'
import { useAuth } from '../features/auth/AuthContext'
import { useCart } from '../features/cart/useCart'

const navLinkClass = ({ isActive }: { isActive: boolean }) =>
  `rounded-md px-3 py-2 text-sm font-medium ${isActive ? 'bg-brand-50 text-brand-700' : 'text-slate-600 hover:text-slate-900'}`

export function Layout() {
  const { user, isAdmin, logout } = useAuth()
  const { data: cart } = useCart()
  const navigate = useNavigate()
  const [menuOpen, setMenuOpen] = useState(false)

  const handleLogout = () => {
    logout()
    navigate('/')
  }

  const links = (
    <>
      <NavLink to="/products" className={navLinkClass} onClick={() => setMenuOpen(false)}>
        Products
      </NavLink>
      {user && (
        <NavLink to="/orders" className={navLinkClass} onClick={() => setMenuOpen(false)}>
          My orders
        </NavLink>
      )}
      {isAdmin && (
        <NavLink to="/admin" className={navLinkClass} onClick={() => setMenuOpen(false)}>
          Admin
        </NavLink>
      )}
    </>
  )

  return (
    <div className="flex min-h-screen flex-col">
      <header className="sticky top-0 z-10 border-b border-slate-200 bg-white/90 backdrop-blur">
        <div className="mx-auto flex h-16 max-w-6xl items-center gap-4 px-4">
          <Link to="/" className="flex items-center gap-2 text-lg font-bold text-brand-700">
            <img src="/favicon.svg" alt="" className="h-7 w-7" /> ShopFlow
          </Link>
          <nav className="hidden flex-1 items-center gap-1 md:flex">{links}</nav>
          <div className="ml-auto flex items-center gap-2">
            <Link to="/cart" className="relative rounded-md px-3 py-2 text-sm font-medium text-slate-700 hover:bg-slate-100" aria-label="Cart">
              🛒 Cart
              {cart && cart.totalQuantity > 0 && (
                <span className="ml-1 rounded-full bg-brand-600 px-2 py-0.5 text-xs text-white">{cart.totalQuantity}</span>
              )}
            </Link>
            {user ? (
              <div className="hidden items-center gap-2 md:flex">
                <span className="text-sm text-slate-500">{user.fullName}</span>
                <button type="button" className="btn-secondary" onClick={handleLogout}>
                  Sign out
                </button>
              </div>
            ) : (
              <Link to="/login" className="btn-primary hidden md:inline-flex">
                Sign in
              </Link>
            )}
            <button
              type="button"
              className="rounded-md p-2 text-slate-700 hover:bg-slate-100 md:hidden"
              aria-label="Toggle menu"
              aria-expanded={menuOpen}
              onClick={() => setMenuOpen((open) => !open)}
            >
              ☰
            </button>
          </div>
        </div>
        {menuOpen && (
          <nav className="flex flex-col gap-1 border-t border-slate-200 px-4 py-3 md:hidden">
            {links}
            {user ? (
              <button type="button" className="btn-secondary mt-2" onClick={handleLogout}>
                Sign out ({user.fullName})
              </button>
            ) : (
              <Link to="/login" className="btn-primary mt-2" onClick={() => setMenuOpen(false)}>
                Sign in
              </Link>
            )}
          </nav>
        )}
      </header>
      <main className="mx-auto w-full max-w-6xl flex-1 px-4 py-8">
        <Outlet />
      </main>
      <footer className="border-t border-slate-200 bg-white py-6 text-center text-xs text-slate-500">
        ShopFlow — portfolio project. Payments are simulated; no real cards are charged.
      </footer>
    </div>
  )
}
