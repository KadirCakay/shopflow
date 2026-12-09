import { Link } from 'react-router'
import { usePageTitle } from '../hooks/usePageTitle'
import { SearchIcon } from './Icons'

export function NotFoundPage() {
  usePageTitle('Page not found')
  return (
    <div className="card mx-auto flex max-w-xl flex-col items-center gap-4 px-6 py-16 text-center">
      <p className="text-6xl font-extrabold text-brand-600">404</p>
      <h1 className="text-2xl font-bold">We couldn't find that page</h1>
      <p className="text-slate-500">The link may be broken, or the page may have been removed.</p>
      <div className="flex flex-wrap justify-center gap-2">
        <Link to="/" className="btn-primary">
          Go to the home page
        </Link>
        <Link to="/products" className="btn-secondary">
          <SearchIcon size={16} /> Browse products
        </Link>
      </div>
    </div>
  )
}
