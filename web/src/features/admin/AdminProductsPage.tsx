import { useState } from 'react'
import { keepPreviousData, useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { Link } from 'react-router'
import { adminApi } from '../../api/endpoints'
import { Pagination } from '../../components/Pagination'
import { EmptyState, ErrorMessage, Spinner } from '../../components/States'
import { errorMessage } from '../../lib/errors'
import { useDebouncedValue } from '../../hooks/useDebouncedValue'
import { formatPrice } from '../../lib/format'
import { queryKeys } from '../../lib/queryKeys'

export function AdminProductsPage() {
  const queryClient = useQueryClient()
  const [search, setSearch] = useState('')
  const [page, setPage] = useState(1)
  const debouncedSearch = useDebouncedValue(search)
  const products = useQuery({
    queryKey: queryKeys.adminProducts(debouncedSearch, page),
    queryFn: () => adminApi.products(debouncedSearch, page),
    placeholderData: keepPreviousData,
  })

  const invalidate = () => {
    queryClient.invalidateQueries({ queryKey: ['admin', 'products'] })
    queryClient.invalidateQueries({ queryKey: ['products'] })
    queryClient.invalidateQueries({ queryKey: ['product'] })
  }
  const setStock = useMutation({ mutationFn: ({ id, stock }: { id: string; stock: number }) => adminApi.setStock(id, stock), onSuccess: invalidate })
  const deactivate = useMutation({ mutationFn: adminApi.deactivateProduct, onSuccess: invalidate })
  const mutationError = setStock.error ?? deactivate.error

  return (
    <div className="space-y-4">
      <div className="flex flex-wrap items-center gap-3">
        <input
          type="search"
          className="input max-w-xs"
          placeholder="Search products"
          aria-label="Search products"
          value={search}
          onChange={(e) => {
            setSearch(e.target.value)
            setPage(1)
          }}
        />
        <Link to="/admin/products/new" className="btn-primary ml-auto">
          + New product
        </Link>
      </div>
      {mutationError && <p role="alert" className="text-sm text-red-600">{errorMessage(mutationError)}</p>}

      {products.isPending ? (
        <Spinner />
      ) : products.isError ? (
        <ErrorMessage error={products.error} onRetry={() => products.refetch()} />
      ) : products.data.items.length === 0 ? (
        <EmptyState title="No products found" />
      ) : (
        <>
          <div className="card overflow-x-auto">
            <table className="w-full text-sm">
              <thead className="bg-slate-50 text-left text-slate-500">
                <tr>
                  <th className="px-4 py-2 font-medium">Name</th>
                  <th className="px-4 py-2 font-medium">Category</th>
                  <th className="px-4 py-2 text-right font-medium">Price</th>
                  <th className="px-4 py-2 font-medium">Stock</th>
                  <th className="px-4 py-2 font-medium">Status</th>
                  <th className="px-4 py-2" />
                </tr>
              </thead>
              <tbody className="divide-y divide-slate-100">
                {products.data.items.map((p) => (
                  <tr key={p.id} className={p.isActive ? '' : 'opacity-60'}>
                    <td className="px-4 py-2 font-medium">{p.name}</td>
                    <td className="px-4 py-2 text-slate-600">{p.categoryName}</td>
                    <td className="px-4 py-2 text-right">{formatPrice(p.price)}</td>
                    <td className="px-4 py-2">
                      <input
                        type="number"
                        min={0}
                        aria-label={`Stock of ${p.name}`}
                        defaultValue={p.stockQuantity}
                        key={`${p.id}-${p.stockQuantity}`}
                        className={`input w-24 py-1 ${p.stockQuantity <= 5 ? 'border-amber-400' : ''}`}
                        onBlur={(e) => {
                          const stock = Number(e.target.value)
                          if (Number.isInteger(stock) && stock >= 0 && stock !== p.stockQuantity) setStock.mutate({ id: p.id, stock })
                        }}
                      />
                    </td>
                    <td className="px-4 py-2">{p.isActive ? 'Active' : 'Inactive'}</td>
                    <td className="space-x-3 whitespace-nowrap px-4 py-2 text-right">
                      <Link to={`/admin/products/${p.id}`} className="font-medium text-brand-600 hover:underline">
                        Edit
                      </Link>
                      {p.isActive && (
                        <button
                          type="button"
                          className="font-medium text-red-600 hover:underline"
                          onClick={() => {
                            if (window.confirm(`Deactivate "${p.name}"? It will disappear from the store.`)) deactivate.mutate(p.id)
                          }}
                        >
                          Deactivate
                        </button>
                      )}
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
          <Pagination page={page} totalPages={products.data.totalPages} onChange={setPage} />
        </>
      )}
    </div>
  )
}
