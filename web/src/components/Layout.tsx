import { Outlet, ScrollRestoration } from 'react-router'
import { Footer } from './layout/Footer'
import { Header } from './layout/Header'
import { ToastProvider } from './Toast'

export function Layout() {
  return (
    <ToastProvider>
      <div className="flex min-h-screen flex-col bg-slate-50">
        <Header />
        <main className="container-page flex-1 py-6">
          <Outlet />
        </main>
        <Footer />
      </div>
      <ScrollRestoration />
    </ToastProvider>
  )
}
