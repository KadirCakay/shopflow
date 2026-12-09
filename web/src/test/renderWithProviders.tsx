import type { ReactNode } from 'react'
import { render } from '@testing-library/react'
import { QueryClient, QueryClientProvider } from '@tanstack/react-query'
import { Outlet, RouterProvider, createMemoryRouter } from 'react-router'
import { ToastProvider } from '../components/Toast'
import { AuthProvider } from '../features/auth/AuthContext'

/**
 * Renders a component with the app's providers (TanStack Query, auth, router, toasts).
 * A "/login" route is included so tests can check that guests are sent to sign in.
 */
export function renderWithProviders(ui: ReactNode) {
  const queryClient = new QueryClient({ defaultOptions: { queries: { retry: false }, mutations: { retry: false } } })
  const router = createMemoryRouter([
    {
      element: (
        <ToastProvider>
          <Outlet />
        </ToastProvider>
      ),
      children: [
        { path: '/', element: ui },
        { path: '/login', element: <p>Sign-in page</p> },
      ],
    },
  ])
  return render(
    <QueryClientProvider client={queryClient}>
      <AuthProvider>
        <RouterProvider router={router} />
      </AuthProvider>
    </QueryClientProvider>,
  )
}
