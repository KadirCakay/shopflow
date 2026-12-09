import { createBrowserRouter } from 'react-router'
import { Layout } from '../components/Layout'
import { NotFoundPage } from '../components/NotFoundPage'
import { AccountLayout } from '../features/account/AccountLayout'
import { AddressesPage } from '../features/account/AddressesPage'
import { LoginPage } from '../features/auth/LoginPage'
import { RegisterPage } from '../features/auth/RegisterPage'
import { RequireAdmin, RequireAuth } from '../features/auth/RouteGuards'
import { CartPage } from '../features/cart/CartPage'
import { HomePage } from '../features/catalog/HomePage'
import { ProductDetailPage } from '../features/catalog/ProductDetailPage'
import { ProductListPage } from '../features/catalog/ProductListPage'
import { CheckoutPage } from '../features/checkout/CheckoutPage'
import { FavoritesPage } from '../features/favorites/FavoritesPage'
import { OrderDetailPage } from '../features/orders/OrderDetailPage'
import { OrdersPage } from '../features/orders/OrdersPage'

const adminProductForm = async () => ({
  Component: (await import('../features/admin/AdminProductFormPage')).AdminProductFormPage,
})

export const router = createBrowserRouter([
  {
    element: <Layout />,
    children: [
      { path: '/', element: <HomePage /> },
      { path: '/products', element: <ProductListPage /> },
      { path: '/products/:slug', element: <ProductDetailPage /> },
      { path: '/cart', element: <CartPage /> },
      { path: '/login', element: <LoginPage /> },
      { path: '/register', element: <RegisterPage /> },
      {
        element: <RequireAuth />,
        children: [
          { path: '/checkout', element: <CheckoutPage /> },
          {
            element: <AccountLayout />,
            children: [
              { path: '/orders', element: <OrdersPage /> },
              { path: '/orders/:id', element: <OrderDetailPage /> },
              { path: '/favorites', element: <FavoritesPage /> },
              { path: '/addresses', element: <AddressesPage /> },
            ],
          },
        ],
      },
      {
        path: '/admin',
        element: <RequireAdmin />,
        children: [
          {
            // Admin pages (and the charting library they use) are split into their own chunks,
            // so customers never download them.
            lazy: async () => ({ Component: (await import('../features/admin/AdminLayout')).AdminLayout }),
            children: [
              { index: true, lazy: async () => ({ Component: (await import('../features/admin/AdminDashboardPage')).AdminDashboardPage }) },
              { path: 'products', lazy: async () => ({ Component: (await import('../features/admin/AdminProductsPage')).AdminProductsPage }) },
              { path: 'products/new', lazy: adminProductForm },
              { path: 'products/:id', lazy: adminProductForm },
              { path: 'orders', lazy: async () => ({ Component: (await import('../features/admin/AdminOrdersPage')).AdminOrdersPage }) },
              { path: 'orders/:id', lazy: async () => ({ Component: (await import('../features/admin/AdminOrderDetailPage')).AdminOrderDetailPage }) },
            ],
          },
        ],
      },
      { path: '*', element: <NotFoundPage /> },
    ],
  },
])
