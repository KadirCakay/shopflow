import { useForm } from 'react-hook-form'
import { zodResolver } from '@hookform/resolvers/zod'
import { z } from 'zod'
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { useNavigate, useParams } from 'react-router'
import { ApiError } from '../../api/client'
import { adminApi } from '../../api/endpoints'
import { Field } from '../../components/Field'
import { ErrorMessage, Spinner } from '../../components/States'
import { queryKeys } from '../../lib/queryKeys'
import type { ProductDetail } from '../../types/api'
import { flattenCategories, useCategories } from '../catalog/useCategories'

/** An absolute http(s) URL, or a path on this site such as /images/products/mouse.jpg (same rule as the API). */
const imageUrlSchema = z.union([
  z.literal(''),
  z.url({ protocol: /^https?$/, error: 'Must be an http(s) URL or a path such as /images/products/mouse.jpg' }),
  z.string().regex(/^\/(?!\/)[^\s\\]*$/, 'Must be an http(s) URL or a path such as /images/products/mouse.jpg'),
])

const schema = z
  .object({
  name: z.string().trim().min(1, 'Required').max(200),
  slug: z
    .string()
    .trim()
    .regex(/^([a-z0-9]+(-[a-z0-9]+)*)?$/, 'Lowercase letters, digits and single dashes'),
  description: z.string().max(4000),
  brand: z.string().trim().max(100),
  price: z.coerce.number<string>().min(0, 'Cannot be negative').max(10_000_000),
  listPrice: z.union([z.literal(''), z.coerce.number<string>().positive().max(10_000_000)]),
  stockQuantity: z.coerce.number<string>().int().min(0, 'Cannot be negative'),
  categoryId: z.string().min(1, 'Choose a category'),
  imageUrl: imageUrlSchema,
  isActive: z.boolean(),
  })
  .refine((v) => v.listPrice === '' || v.listPrice > v.price, {
    path: ['listPrice'],
    message: 'The original price must be higher than the price (leave it empty when there is no discount).',
  })

type FormInput = z.input<typeof schema>
type FormOutput = z.output<typeof schema>

export function AdminProductFormPage() {
  const { id } = useParams()
  const isNew = id === undefined
  const product = useQuery({ queryKey: queryKeys.adminProduct(id ?? ''), queryFn: () => adminApi.product(id ?? ''), enabled: !isNew })

  if (!isNew && product.isPending) return <Spinner />
  if (!isNew && product.isError) return <ErrorMessage error={product.error} onRetry={() => product.refetch()} />
  return <ProductForm product={product.data} />
}

function ProductForm({ product }: { product?: ProductDetail }) {
  const navigate = useNavigate()
  const queryClient = useQueryClient()
  const categories = useCategories()
  const {
    register,
    handleSubmit,
    setError,
    formState: { errors },
  } = useForm<FormInput, unknown, FormOutput>({
    resolver: zodResolver(schema),
    defaultValues: {
      name: product?.name ?? '',
      slug: product?.slug ?? '',
      description: product?.description ?? '',
      brand: product?.brand ?? '',
      price: String(product?.price ?? ''),
      listPrice: product?.listPrice != null ? String(product.listPrice) : '',
      stockQuantity: String(product?.stockQuantity ?? 0),
      categoryId: product?.categoryId ?? '',
      imageUrl: product?.imageUrl ?? '',
      isActive: product?.isActive ?? true,
    },
  })

  const save = useMutation({
    mutationFn: (values: FormOutput) => {
      const common = {
        name: values.name,
        slug: values.slug || null,
        description: values.description,
        price: values.price,
        listPrice: values.listPrice === '' ? null : values.listPrice,
        brand: values.brand || null,
        categoryId: values.categoryId,
        imageUrl: values.imageUrl || null,
      }
      return product
        ? adminApi.updateProduct(product.id, { ...common, isActive: values.isActive })
        : adminApi.createProduct({ ...common, stockQuantity: values.stockQuantity })
    },
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ['admin'] })
      queryClient.invalidateQueries({ queryKey: ['products'] })
      queryClient.invalidateQueries({ queryKey: ['product'] })
      navigate('/admin/products')
    },
    onError: (error) => {
      if (error instanceof ApiError) {
        for (const [field, messages] of Object.entries(error.fieldErrors)) {
          if (field in schema.shape) setError(field as keyof FormInput, { message: messages.join(' ') })
        }
      }
    },
  })

  return (
    <form onSubmit={handleSubmit((values) => save.mutate(values))} noValidate className="card grid max-w-3xl gap-4 p-6 sm:grid-cols-2">
      <h2 className="text-lg font-semibold sm:col-span-2">{product ? `Edit ${product.name}` : 'New product'}</h2>
      {save.isError && (
        <div className="sm:col-span-2">
          <ErrorMessage error={save.error} />
        </div>
      )}
      <Field label="Name" htmlFor="name" error={errors.name?.message}>
        <input id="name" className="input" {...register('name')} />
      </Field>
      <Field label="Slug (optional, generated from name)" htmlFor="slug" error={errors.slug?.message}>
        <input id="slug" className="input" {...register('slug')} />
      </Field>
      <div className="sm:col-span-2">
        <Field label="Description" htmlFor="description" error={errors.description?.message}>
          <textarea id="description" rows={4} className="input" {...register('description')} />
        </Field>
      </div>
      <Field label="Brand (optional)" htmlFor="brand" error={errors.brand?.message}>
        <input id="brand" className="input" {...register('brand')} />
      </Field>
      <Field label="Price (₺)" htmlFor="price" error={errors.price?.message}>
        <input id="price" inputMode="decimal" className="input" {...register('price')} />
      </Field>
      <Field label="Original price (₺, optional: shows a discount)" htmlFor="listPrice" error={errors.listPrice?.message}>
        <input id="listPrice" inputMode="decimal" className="input" {...register('listPrice')} />
      </Field>
      {!product && (
        <Field label="Initial stock" htmlFor="stockQuantity" error={errors.stockQuantity?.message}>
          <input id="stockQuantity" inputMode="numeric" className="input" {...register('stockQuantity')} />
        </Field>
      )}
      <Field label="Category" htmlFor="categoryId" error={errors.categoryId?.message}>
        <select id="categoryId" className="input" {...register('categoryId')}>
          <option value="">Choose…</option>
          {flattenCategories(categories.data ?? []).map((c) => (
            <option key={c.id} value={c.id}>
              {c.label}
            </option>
          ))}
        </select>
      </Field>
      <Field label="Image URL" htmlFor="imageUrl" error={errors.imageUrl?.message}>
        <input id="imageUrl" className="input" {...register('imageUrl')} />
      </Field>
      {product && (
        <label className="flex items-center gap-2 text-sm">
          <input type="checkbox" {...register('isActive')} /> Active (visible in the store)
        </label>
      )}
      <div className="flex gap-2 sm:col-span-2">
        <button type="submit" className="btn-primary" disabled={save.isPending}>
          {save.isPending ? 'Saving…' : 'Save'}
        </button>
        <button type="button" className="btn-secondary" onClick={() => navigate('/admin/products')}>
          Cancel
        </button>
      </div>
    </form>
  )
}
