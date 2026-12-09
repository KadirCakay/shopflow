import { useForm, Controller } from 'react-hook-form'
import { zodResolver } from '@hookform/resolvers/zod'
import { z } from 'zod'
import { Field } from '../../components/Field'
import { StarInput } from '../../components/StarRating'
import type { CreateReviewRequest } from '../../types/api'

const reviewSchema = z.object({
  rating: z.number().int().min(1, 'Choose a star rating.').max(5),
  title: z.string().trim().max(120, 'At most 120 characters.'),
  comment: z.string().trim().min(10, 'Tell us a bit more (at least 10 characters).').max(2000, 'At most 2000 characters.'),
})

type ReviewFormValues = z.infer<typeof reviewSchema>

interface ReviewFormProps {
  onSubmit: (review: CreateReviewRequest) => Promise<unknown>
  onCancel: () => void
}

export function ReviewForm({ onSubmit, onCancel }: ReviewFormProps) {
  const {
    control,
    register,
    handleSubmit,
    setError,
    formState: { errors, isSubmitting },
  } = useForm<ReviewFormValues>({ resolver: zodResolver(reviewSchema), defaultValues: { rating: 0, title: '', comment: '' } })

  const submit = handleSubmit(async (values) => {
    try {
      await onSubmit({ rating: values.rating, title: values.title || null, comment: values.comment })
    } catch (error) {
      setError('root', { message: error instanceof Error ? error.message : 'Could not save your review.' })
    }
  })

  return (
    <form onSubmit={submit} noValidate className="space-y-4 rounded-xl border border-brand-200 bg-brand-50/40 p-4">
      <div>
        <p className="label">Overall rating</p>
        <Controller control={control} name="rating" render={({ field }) => <StarInput value={field.value} onChange={field.onChange} />} />
        {errors.rating && (
          <p role="alert" className="mt-1 text-xs text-red-600">
            {errors.rating.message}
          </p>
        )}
      </div>
      <Field label="Headline (optional)" htmlFor="review-title" error={errors.title?.message}>
        <input id="review-title" className="input" placeholder="What's most important to know?" {...register('title')} />
      </Field>
      <Field label="Your review" htmlFor="review-comment" error={errors.comment?.message}>
        <textarea id="review-comment" rows={4} className="input" placeholder="What did you like or dislike? How did you use the product?" {...register('comment')} />
      </Field>
      {errors.root?.message && (
        <p role="alert" className="text-sm text-red-600">
          {errors.root.message}
        </p>
      )}
      <div className="flex gap-2">
        <button type="submit" className="btn-primary" disabled={isSubmitting}>
          {isSubmitting ? 'Submitting…' : 'Submit review'}
        </button>
        <button type="button" className="btn-ghost" onClick={onCancel}>
          Cancel
        </button>
      </div>
    </form>
  )
}
