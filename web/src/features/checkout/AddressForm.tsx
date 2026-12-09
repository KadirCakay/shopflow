import { useForm } from 'react-hook-form'
import { zodResolver } from '@hookform/resolvers/zod'
import { z } from 'zod'
import { Field } from '../../components/Field'
import type { SaveAddressRequest } from '../../types/api'

const schema = z.object({
  title: z.string().trim().min(1, 'Required').max(50),
  fullName: z.string().trim().min(1, 'Required').max(100),
  phone: z.string().regex(/^\+?[0-9 ()-]{10,20}$/, '10–20 digits'),
  city: z.string().trim().min(1, 'Required').max(50),
  district: z.string().trim().min(1, 'Required').max(50),
  line: z.string().trim().min(1, 'Required').max(250),
  postalCode: z.string().regex(/^[0-9]{5}$/, '5 digits'),
})

interface AddressFormProps {
  onSubmit: (values: SaveAddressRequest) => Promise<unknown>
  onCancel?: () => void
  /** Values of an address being edited; a new address starts with the title "Home". */
  initialValues?: SaveAddressRequest
}

export function AddressForm({ onSubmit, onCancel, initialValues }: AddressFormProps) {
  const {
    register,
    handleSubmit,
    formState: { errors, isSubmitting },
  } = useForm<SaveAddressRequest>({ resolver: zodResolver(schema), defaultValues: initialValues ?? { title: 'Home' } })

  const fields: { name: keyof SaveAddressRequest; label: string; autoComplete?: string; wide?: boolean }[] = [
    { name: 'title', label: 'Title (Home, Work…)' },
    { name: 'fullName', label: 'Recipient', autoComplete: 'name' },
    { name: 'phone', label: 'Phone', autoComplete: 'tel' },
    { name: 'city', label: 'City', autoComplete: 'address-level1' },
    { name: 'district', label: 'District', autoComplete: 'address-level2' },
    { name: 'postalCode', label: 'Postal code', autoComplete: 'postal-code' },
    { name: 'line', label: 'Address', autoComplete: 'street-address', wide: true },
  ]

  return (
    <form onSubmit={handleSubmit(onSubmit)} noValidate className="grid gap-3 sm:grid-cols-2">
      {fields.map((f) => (
        <div key={f.name} className={f.wide ? 'sm:col-span-2' : ''}>
          <Field label={f.label} htmlFor={`address-${f.name}`} error={errors[f.name]?.message}>
            <input id={`address-${f.name}`} className="input" autoComplete={f.autoComplete} {...register(f.name)} />
          </Field>
        </div>
      ))}
      <div className="flex gap-2 sm:col-span-2">
        <button type="submit" className="btn-primary" disabled={isSubmitting}>
          {isSubmitting ? 'Saving…' : 'Save address'}
        </button>
        {onCancel && (
          <button type="button" className="btn-secondary" onClick={onCancel}>
            Cancel
          </button>
        )}
      </div>
    </form>
  )
}
