import { Link } from 'react-router'
import { useCategories } from '../../features/catalog/useCategories'
import { CardIcon, ReturnIcon, ShieldIcon, TruckIcon } from '../Icons'

const perks = [
  { icon: TruckIcon, title: 'Free shipping', text: 'On every order, no minimum' },
  { icon: ReturnIcon, title: '14-day returns', text: 'Changed your mind? No problem' },
  { icon: ShieldIcon, title: 'Secure checkout', text: 'Card numbers are never stored' },
  { icon: CardIcon, title: 'Pay your way', text: 'All major cards (simulated)' },
]

export function Footer() {
  const categories = useCategories()
  return (
    <footer className="mt-16 bg-brand-950 text-brand-100">
      <div className="border-b border-white/10 bg-brand-900">
        <div className="container-page grid gap-6 py-6 sm:grid-cols-2 lg:grid-cols-4">
          {perks.map(({ icon: Icon, title, text }) => (
            <div key={title} className="flex items-center gap-3">
              <span className="flex h-11 w-11 shrink-0 items-center justify-center rounded-full bg-white/10 text-white">
                <Icon size={22} />
              </span>
              <span>
                <span className="block text-sm font-semibold text-white">{title}</span>
                <span className="block text-xs text-brand-200">{text}</span>
              </span>
            </div>
          ))}
        </div>
      </div>
      <div className="container-page grid gap-8 py-10 text-sm sm:grid-cols-2 lg:grid-cols-4">
        <div className="space-y-3">
          <p className="text-lg font-extrabold text-white">
            Shop<span className="text-accent-500">Flow</span>
          </p>
          <p className="text-brand-200">
            A full-stack e-commerce portfolio project built with ASP.NET Core, EF Core, PostgreSQL and React.
          </p>
        </div>
        <div>
          <p className="mb-3 font-semibold text-white">Shop</p>
          <ul className="space-y-2">
            {(categories.data ?? []).map((c) => (
              <li key={c.id}>
                <Link to={`/products?categoryId=${c.id}`} className="hover:text-white hover:underline">
                  {c.name}
                </Link>
              </li>
            ))}
          </ul>
        </div>
        <div>
          <p className="mb-3 font-semibold text-white">Your account</p>
          <ul className="space-y-2">
            <li>
              <Link to="/orders" className="hover:text-white hover:underline">
                Orders &amp; returns
              </Link>
            </li>
            <li>
              <Link to="/favorites" className="hover:text-white hover:underline">
                Favorites
              </Link>
            </li>
            <li>
              <Link to="/addresses" className="hover:text-white hover:underline">
                Addresses
              </Link>
            </li>
            <li>
              <Link to="/cart" className="hover:text-white hover:underline">
                Cart
              </Link>
            </li>
          </ul>
        </div>
        <div>
          <p className="mb-3 font-semibold text-white">Good to know</p>
          <ul className="space-y-2 text-brand-200">
            <li>Payments are simulated: no real card is ever charged.</li>
            <li>
              Test card: <code className="text-white">4111 1111 1111 1111</code>
            </li>
            <li>Product photos: public domain (CC0).</li>
          </ul>
        </div>
      </div>
      <div className="border-t border-white/10 py-4 text-center text-xs text-brand-300">
        © {new Date().getFullYear()} ShopFlow — portfolio project. Brands and products are fictional.
      </div>
    </footer>
  )
}
