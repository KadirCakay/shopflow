import { useState } from 'react'
import { keepPreviousData, useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { Link, useLocation } from 'react-router'
import { reviewApi } from '../../api/endpoints'
import { Pagination } from '../../components/Pagination'
import { Skeleton } from '../../components/Skeleton'
import { StarRating } from '../../components/StarRating'
import { ErrorMessage } from '../../components/States'
import { useToast } from '../../components/Toast'
import { formatDate } from '../../lib/format'
import { queryKeys } from '../../lib/queryKeys'
import type { CreateReviewRequest, ReviewSort, ReviewSummary } from '../../types/api'
import { useAuth } from '../auth/AuthContext'
import { ReviewForm } from './ReviewForm'

function RatingBreakdown({ summary }: { summary: ReviewSummary }) {
  return (
    <div className="space-y-3">
      <div className="flex items-center gap-3">
        <span className="text-5xl font-extrabold text-slate-900">{summary.count > 0 ? summary.average.toFixed(1) : '–'}</span>
        <div>
          <StarRating value={summary.average} size={20} />
          <p className="text-sm text-slate-500">
            {summary.count} {summary.count === 1 ? 'review' : 'reviews'}
          </p>
        </div>
      </div>
      <ul className="space-y-1.5" aria-label="Rating distribution">
        {[5, 4, 3, 2, 1].map((stars) => {
          const count = summary.distribution[stars - 1] ?? 0
          const percent = summary.count > 0 ? Math.round((count / summary.count) * 100) : 0
          return (
            <li key={stars} className="flex items-center gap-2 text-sm">
              <span className="w-12 shrink-0 text-slate-600">{stars} star</span>
              <span className="h-2.5 flex-1 overflow-hidden rounded-full bg-slate-100">
                <span className="block h-full rounded-full bg-amber-400" style={{ width: `${percent}%` }} />
              </span>
              <span className="w-10 shrink-0 text-right text-slate-500">{percent}%</span>
            </li>
          )
        })}
      </ul>
    </div>
  )
}

function WriteReview({ slug }: { slug: string }) {
  const { user } = useAuth()
  const location = useLocation()
  const queryClient = useQueryClient()
  const toast = useToast()
  const [open, setOpen] = useState(false)
  const eligibility = useQuery({ queryKey: queryKeys.reviewEligibility(slug), queryFn: () => reviewApi.eligibility(slug), enabled: user !== null })
  const create = useMutation({
    mutationFn: (review: CreateReviewRequest) => reviewApi.create(slug, review),
    onSuccess: () => {
      setOpen(false)
      toast({ title: 'Thanks for your review!', description: 'It is now visible to other customers.' })
      queryClient.invalidateQueries({ queryKey: ['reviews', slug] })
      queryClient.invalidateQueries({ queryKey: queryKeys.product(slug) })
      queryClient.invalidateQueries({ queryKey: ['products'] })
    },
  })

  const box = 'rounded-xl bg-slate-50 p-4 text-sm text-slate-600'
  if (!user) {
    return (
      <div className={box}>
        <p className="font-semibold text-slate-800">Bought this product?</p>
        <Link to="/login" state={{ from: location.pathname }} className="mt-1 inline-block font-semibold text-brand-600 hover:underline">
          Sign in to write a review
        </Link>
      </div>
    )
  }
  if (eligibility.isPending) return <Skeleton className="h-16" />
  if (eligibility.isError) return null
  if (!eligibility.data.canReview) {
    return (
      <p className={box}>
        {eligibility.data.reason === 'already_reviewed'
          ? 'You have reviewed this product. Thank you!'
          : 'Only customers who bought this product can review it. Reviews are verified against orders.'}
      </p>
    )
  }
  return open ? (
    <ReviewForm onSubmit={(review) => create.mutateAsync(review)} onCancel={() => setOpen(false)} />
  ) : (
    <div className={box}>
      <p className="font-semibold text-slate-800">Share your thoughts</p>
      <p>You bought this product. Help other customers decide.</p>
      <button type="button" className="btn-primary mt-3" onClick={() => setOpen(true)}>
        Write a review
      </button>
    </div>
  )
}

export function ReviewsSection({ slug }: { slug: string }) {
  const [sort, setSort] = useState<ReviewSort>('newest')
  const [page, setPage] = useState(1)
  const reviews = useQuery({ queryKey: queryKeys.reviews(slug, sort, page), queryFn: () => reviewApi.list(slug, sort, page), placeholderData: keepPreviousData })

  return (
    <section id="reviews" className="card scroll-mt-36 p-5 sm:p-6" aria-labelledby="reviews-title">
      <h2 id="reviews-title" className="mb-5 text-xl font-bold">
        Customer reviews
      </h2>
      {reviews.isPending ? (
        <Skeleton className="h-40" />
      ) : reviews.isError ? (
        <ErrorMessage error={reviews.error} onRetry={() => reviews.refetch()} />
      ) : (
        <div className="grid gap-8 md:grid-cols-[18rem_1fr]">
          <div className="space-y-5">
            <RatingBreakdown summary={reviews.data.summary} />
            <WriteReview slug={slug} />
          </div>
          <div>
            {reviews.data.summary.count === 0 ? (
              <p className="py-8 text-center text-slate-500">No reviews yet. Be the first to share your experience!</p>
            ) : (
              <>
                <div className="mb-3 flex items-center justify-end gap-2">
                  <label htmlFor="review-sort" className="text-sm text-slate-600">
                    Sort by
                  </label>
                  <select
                    id="review-sort"
                    className="input w-auto py-1.5"
                    value={sort}
                    onChange={(e) => {
                      setSort(e.target.value as ReviewSort)
                      setPage(1)
                    }}
                  >
                    <option value="newest">Most recent</option>
                    <option value="highest">Highest rated</option>
                    <option value="lowest">Lowest rated</option>
                  </select>
                </div>
                <ul className={`divide-y divide-slate-100 ${reviews.isPlaceholderData ? 'opacity-60' : ''}`}>
                  {reviews.data.reviews.items.map((review) => (
                    <li key={review.id} className="py-4 first:pt-0">
                      <div className="flex items-center gap-2">
                        <span className="flex h-8 w-8 items-center justify-center rounded-full bg-brand-100 text-sm font-bold text-brand-700" aria-hidden="true">
                          {review.authorName.charAt(0)}
                        </span>
                        <span className="text-sm font-medium text-slate-800">{review.authorName}</span>
                      </div>
                      <div className="mt-2 flex flex-wrap items-center gap-2">
                        <StarRating value={review.rating} size={14} />
                        {review.title && <span className="font-semibold text-slate-900">{review.title}</span>}
                      </div>
                      <p className="mt-0.5 text-xs text-slate-500">Reviewed on {formatDate(review.createdAt)}</p>
                      <p className="mt-2 text-sm leading-relaxed whitespace-pre-line text-slate-700">{review.comment}</p>
                    </li>
                  ))}
                </ul>
                <Pagination page={page} totalPages={reviews.data.reviews.totalPages} onChange={setPage} />
              </>
            )}
          </div>
        </div>
      )}
    </section>
  )
}
