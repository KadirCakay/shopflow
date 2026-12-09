import { useState } from 'react'
import { useForm } from 'react-hook-form'
import { zodResolver } from '@hookform/resolvers/zod'
import { z } from 'zod'
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { Link, useNavigate } from 'react-router'
import { addressApi, orderApi } from '../../api/endpoints'
import { Field } from '../../components/Field'
import { CardIcon, MapPinIcon, ShieldIcon } from '../../components/Icons'
import { ProductImage } from '../../components/ProductImage'
import { EmptyState, ErrorMessage, Spinner } from '../../components/States'
import { usePageTitle } from '../../hooks/usePageTitle'
import { formatPrice } from '../../lib/format'
import { isValidLuhn } from '../../lib/luhn'
import { queryKeys } from '../../lib/queryKeys'
import type { PaymentCard } from '../../types/api'
import { useCart } from '../cart/useCart'
import { AddressForm } from './AddressForm'
import { CheckoutSteps } from './CheckoutSteps'

const currentYear = new Date().getFullYear()

const cardSchema = z.object({
  cardNumber: z.string().refine((value) => isValidLuhn(value.replace(/[\s-]/g, '')), 'Card number is invalid.'),
  cardHolderName: z.string().trim().min(1, 'Required').max(100),
  expiryMonth: z.coerce.number<string>().int().min(1).max(12),
  expiryYear: z.coerce.number<string>().int().min(currentYear, 'Card has expired.').max(currentYear + 20),
  cvv: z.string().regex(/^[0-9]{3,4}$/, '3 or 4 digits'),
})

export function CheckoutPage() {
  usePageTitle('Checkout')
  const navigate = useNavigate()
  const queryClient = useQueryClient()
  const cart = useCart()
  const addresses = useQuery({ queryKey: queryKeys.addresses, queryFn: addressApi.list })
  const [selectedAddressId, setSelectedAddressId] = useState<string | null>(null)
  const [showAddressForm, setShowAddressForm] = useState(false)

  // One key per checkout attempt. A double click or a network retry re-sends the same key,
  // so the server returns the existing order instead of charging twice.
  const [idempotencyKey, setIdempotencyKey] = useState(() => crypto.randomUUID())

  const createAddress = useMutation({
    mutationFn: addressApi.create,
    onSuccess: async (address) => {
      await queryClient.invalidateQueries({ queryKey: queryKeys.addresses })
      setSelectedAddressId(address.id)
      setShowAddressForm(false)
    },
  })

  const placeOrder = useMutation({
    mutationFn: (card: PaymentCard) => {
      const addressId = selectedAddressId ?? addresses.data?.[0]?.id
      if (!addressId) throw new Error('Please add a shipping address.')
      return orderApi.create({ addressId, card }, idempotencyKey)
    },
    onSuccess: (order) => {
      queryClient.invalidateQueries({ queryKey: queryKeys.cart })
      queryClient.invalidateQueries({ queryKey: ['orders'] })
      queryClient.invalidateQueries({ queryKey: ['products'] })
      if (order.status === 'Cancelled') {
        // Payment declined: the server restored the cart. A new attempt needs a new key.
        setIdempotencyKey(crypto.randomUUID())
        return
      }
      navigate(`/orders/${order.id}`, { replace: true, state: { justPlaced: true } })
    },
  })

  const {
    register,
    handleSubmit,
    formState: { errors },
  } = useForm<z.input<typeof cardSchema>, unknown, z.output<typeof cardSchema>>({
    resolver: zodResolver(cardSchema),
    defaultValues: { cardNumber: '', cardHolderName: '', expiryMonth: '12', expiryYear: String(currentYear + 2), cvv: '' },
  })

  if (cart.isPending || addresses.isPending) return <Spinner />
  if (cart.isError) return <ErrorMessage error={cart.error} onRetry={() => cart.refetch()} />
  if (addresses.isError) return <ErrorMessage error={addresses.error} onRetry={() => addresses.refetch()} />
  if (cart.data.items.length === 0 && !placeOrder.data) {
    return (
      <EmptyState title="Your cart is empty">
        <Link to="/products" className="btn-primary mt-2">
          Browse products
        </Link>
      </EmptyState>
    )
  }

  const activeAddressId = selectedAddressId ?? addresses.data[0]?.id ?? null
  const declined = placeOrder.data?.status === 'Cancelled' ? placeOrder.data.payments.at(-1)?.failureReason : null

  return (
    <div>
      <CheckoutSteps current={1} />
      <div className="grid gap-6 lg:grid-cols-[1fr_22rem]">
        <div className="space-y-6">
          <h1 className="text-2xl font-bold">Checkout</h1>

          <section className="card space-y-4 p-5">
            <h2 className="flex items-center gap-2 text-lg font-semibold">
              <MapPinIcon className="text-brand-600" /> 1. Delivery address
            </h2>
            {addresses.data.length === 0 && !showAddressForm && <p className="text-sm text-slate-500">You have no saved addresses yet.</p>}
            <div className="grid gap-3 sm:grid-cols-2">
              {addresses.data.map((address) => (
                <label
                  key={address.id}
                  className={`cursor-pointer rounded-lg border p-3 text-sm ${activeAddressId === address.id ? 'border-brand-500 ring-2 ring-brand-500/30' : 'border-slate-200'}`}
                >
                  <input type="radio" name="address" className="sr-only" checked={activeAddressId === address.id} onChange={() => setSelectedAddressId(address.id)} />
                  <span className="font-medium">{address.title}</span>
                  <span className="block text-slate-600">{address.fullName}</span>
                  <span className="block text-slate-500">
                    {address.line}, {address.district}/{address.city} {address.postalCode}
                  </span>
                </label>
              ))}
            </div>
            {showAddressForm ? (
              <>
                {createAddress.isError && <ErrorMessage error={createAddress.error} />}
                <AddressForm onSubmit={(values) => createAddress.mutateAsync(values)} onCancel={() => setShowAddressForm(false)} />
              </>
            ) : (
              <button type="button" className="btn-secondary" onClick={() => setShowAddressForm(true)}>
                + Add new address
              </button>
            )}
          </section>

          <section className="card space-y-4 p-5">
            <h2 className="flex items-center gap-2 text-lg font-semibold">
              <CardIcon className="text-brand-600" /> 2. Payment method
            </h2>
            <p className="rounded-lg bg-amber-50 p-3 text-xs text-amber-800">
              Test mode. Use <code>4111 1111 1111 1111</code> (approved) or <code>4000 0000 0000 0002</code> (insufficient funds). The card
              number is never stored — only its last 4 digits.
            </p>
            <form id="payment-form" onSubmit={handleSubmit((card) => placeOrder.mutate(card))} noValidate className="grid gap-3 sm:grid-cols-2">
              <div className="sm:col-span-2">
                <Field label="Card number" htmlFor="cardNumber" error={errors.cardNumber?.message}>
                  <input id="cardNumber" inputMode="numeric" autoComplete="cc-number" className="input" placeholder="4111 1111 1111 1111" {...register('cardNumber')} />
                </Field>
              </div>
              <div className="sm:col-span-2">
                <Field label="Name on card" htmlFor="cardHolderName" error={errors.cardHolderName?.message}>
                  <input id="cardHolderName" autoComplete="cc-name" className="input" {...register('cardHolderName')} />
                </Field>
              </div>
              <Field label="Expiry month" htmlFor="expiryMonth" error={errors.expiryMonth?.message}>
                <input id="expiryMonth" inputMode="numeric" autoComplete="cc-exp-month" className="input" {...register('expiryMonth')} />
              </Field>
              <Field label="Expiry year" htmlFor="expiryYear" error={errors.expiryYear?.message}>
                <input id="expiryYear" inputMode="numeric" autoComplete="cc-exp-year" className="input" {...register('expiryYear')} />
              </Field>
              <Field label="CVV" htmlFor="cvv" error={errors.cvv?.message}>
                <input id="cvv" inputMode="numeric" autoComplete="cc-csc" className="input" {...register('cvv')} />
              </Field>
            </form>
          </section>
        </div>

        <aside className="card h-fit space-y-4 p-5 lg:sticky lg:top-36">
          <h2 className="text-lg font-semibold">Order summary</h2>
          <ul className="space-y-3 text-sm">
            {cart.data.items.map((item) => (
              <li key={item.productId} className="flex items-center gap-3">
                <span className="relative shrink-0">
                  <ProductImage src={item.imageUrl} alt="" className="h-12 w-12 rounded-md" />
                  <span className="absolute -top-1.5 -right-1.5 flex h-5 min-w-5 items-center justify-center rounded-full bg-slate-700 px-1 text-[11px] font-bold text-white">
                    {item.quantity}
                  </span>
                </span>
                <span className="line-clamp-2 flex-1 text-slate-700">{item.name}</span>
                <span className="font-medium">{formatPrice(item.lineTotal)}</span>
              </li>
            ))}
          </ul>
          <dl className="space-y-1.5 border-t border-slate-100 pt-3 text-sm">
            {cart.data.savings > 0 && (
              <div className="flex justify-between text-emerald-700">
                <dt>Discounts</dt>
                <dd>−{formatPrice(cart.data.savings)}</dd>
              </div>
            )}
            <div className="flex justify-between">
              <dt className="text-slate-600">Shipping</dt>
              <dd className="font-medium text-emerald-700">Free</dd>
            </div>
            <div className="flex justify-between pt-1 text-lg font-bold">
              <dt>Total</dt>
              <dd>{formatPrice(cart.data.subtotal)}</dd>
            </div>
          </dl>
          {declined && (
            <p role="alert" className="rounded-lg bg-red-50 p-3 text-sm text-red-700">
              Payment declined: {declined} Your cart has been restored — try another card.
            </p>
          )}
          {placeOrder.isError && <ErrorMessage error={placeOrder.error} />}
          <button type="submit" form="payment-form" className="btn-accent h-12 w-full text-base" disabled={placeOrder.isPending || !activeAddressId || cart.data.hasUnavailableItems}>
            {placeOrder.isPending ? 'Placing order…' : `Pay ${formatPrice(cart.data.subtotal)}`}
          </button>
          {!activeAddressId && <p className="text-xs text-slate-500">Add a delivery address to continue.</p>}
          <p className="flex items-center justify-center gap-1.5 text-xs text-slate-500">
            <ShieldIcon size={14} /> Your card number is never stored.
          </p>
        </aside>
      </div>
    </div>
  )
}
