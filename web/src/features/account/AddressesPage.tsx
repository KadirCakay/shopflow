import { useState } from 'react'
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { addressApi } from '../../api/endpoints'
import { MapPinIcon, PlusIcon } from '../../components/Icons'
import { Skeleton } from '../../components/Skeleton'
import { ErrorMessage } from '../../components/States'
import { useToast } from '../../components/Toast'
import { usePageTitle } from '../../hooks/usePageTitle'
import { errorMessage } from '../../lib/errors'
import { queryKeys } from '../../lib/queryKeys'
import type { Address, SaveAddressRequest } from '../../types/api'
import { AddressForm } from '../checkout/AddressForm'

const toRequest = (a: Address): SaveAddressRequest => ({
  title: a.title,
  fullName: a.fullName,
  phone: a.phone,
  city: a.city,
  district: a.district,
  line: a.line,
  postalCode: a.postalCode,
})

/** Address book: add, edit and delete delivery addresses. */
export function AddressesPage() {
  usePageTitle('Addresses')
  const queryClient = useQueryClient()
  const toast = useToast()
  const addresses = useQuery({ queryKey: queryKeys.addresses, queryFn: addressApi.list })
  // null: no form open; 'new': adding; an id: editing that address.
  const [editing, setEditing] = useState<string | null>(null)

  const refresh = () => queryClient.invalidateQueries({ queryKey: queryKeys.addresses })
  const save = useMutation({
    mutationFn: ({ id, values }: { id: string | null; values: SaveAddressRequest }) => (id ? addressApi.update(id, values) : addressApi.create(values)),
    onSuccess: async () => {
      await refresh()
      setEditing(null)
      toast({ title: 'Address saved' })
    },
  })
  const remove = useMutation({
    mutationFn: addressApi.remove,
    onSuccess: async () => {
      await refresh()
      toast({ title: 'Address deleted' })
    },
    onError: (error) => toast({ title: 'Could not delete the address', description: errorMessage(error), tone: 'error' }),
  })

  return (
    <div>
      <div className="mb-4 flex items-center justify-between gap-3">
        <h1 className="text-2xl font-bold">Addresses</h1>
        {editing === null && (
          <button type="button" className="btn-primary" onClick={() => setEditing('new')}>
            <PlusIcon size={16} /> Add address
          </button>
        )}
      </div>

      {editing === 'new' && (
        <div className="card mb-4 p-5">
          <h2 className="mb-3 font-semibold">New address</h2>
          {save.isError && <ErrorMessage error={save.error} />}
          <AddressForm onSubmit={(values) => save.mutateAsync({ id: null, values })} onCancel={() => setEditing(null)} />
        </div>
      )}

      {addresses.isPending ? (
        <div className="grid gap-4 sm:grid-cols-2">
          <Skeleton className="h-36 rounded-xl" />
          <Skeleton className="h-36 rounded-xl" />
        </div>
      ) : addresses.isError ? (
        <ErrorMessage error={addresses.error} onRetry={() => addresses.refetch()} />
      ) : addresses.data.length === 0 && editing !== 'new' ? (
        <div className="card flex flex-col items-center gap-3 px-6 py-14 text-center">
          <MapPinIcon size={36} className="text-brand-400" />
          <p className="text-lg font-semibold">No saved addresses</p>
          <p className="text-sm text-slate-500">Save an address to check out faster.</p>
        </div>
      ) : (
        <ul className="grid gap-4 sm:grid-cols-2">
          {addresses.data.map((address) =>
            editing === address.id ? (
              <li key={address.id} className="card p-5 sm:col-span-2">
                <h2 className="mb-3 font-semibold">Edit address</h2>
                {save.isError && <ErrorMessage error={save.error} />}
                <AddressForm initialValues={toRequest(address)} onSubmit={(values) => save.mutateAsync({ id: address.id, values })} onCancel={() => setEditing(null)} />
              </li>
            ) : (
              <li key={address.id} className="card flex flex-col p-5 text-sm">
                <p className="mb-1 flex items-center gap-2 font-semibold text-slate-900">
                  <MapPinIcon size={16} className="text-brand-600" /> {address.title}
                </p>
                <p>{address.fullName}</p>
                <p className="text-slate-600">{address.line}</p>
                <p className="text-slate-600">
                  {address.district}/{address.city} {address.postalCode}
                </p>
                <p className="text-slate-600">{address.phone}</p>
                <div className="mt-4 flex gap-4 border-t border-slate-100 pt-3">
                  <button type="button" className="font-medium text-brand-600 hover:underline" onClick={() => setEditing(address.id)}>
                    Edit
                  </button>
                  <button
                    type="button"
                    className="font-medium text-slate-500 hover:text-red-600 hover:underline"
                    disabled={remove.isPending}
                    onClick={() => {
                      if (window.confirm(`Delete the address "${address.title}"?`)) remove.mutate(address.id)
                    }}
                  >
                    Delete
                  </button>
                </div>
              </li>
            ),
          )}
        </ul>
      )}
    </div>
  )
}
