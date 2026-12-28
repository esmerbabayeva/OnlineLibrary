import { useState } from 'react'
import { useTranslation } from 'react-i18next'
import { Link } from 'react-router'
import { useAuth } from '../../auth/AuthContext'
import { Avatar } from '../../components/Avatar'
import { ConfirmDialog } from '../../components/ConfirmDialog'
import { ErrorState, SkeletonRows } from '../../components/states'
import { RatingInput, Stars } from '../../components/Stars'
import { useToast } from '../../components/toast'
import { Button, FormError, TextAreaField } from '../../components/ui'
import { api } from '../../lib/api'
import { useCatalogAction, useCatalogPage, useCatalogRefresh, type BookDetails } from '../../lib/catalog'
import { formatDate, formatRating } from '../../lib/format'
import { useReaderBook, type OwnReview, type ReviewItem } from '../../lib/reader'
import { useForm } from '../../lib/useForm'

const PAGE_SIZE = 5

export function BookReviews({ book }: { book: BookDetails }) {
  const { t, i18n } = useTranslation()
  return (
    <section className="reviews" aria-labelledby="reviews-title">
      <header>
        <h2 id="reviews-title">{t('reviews.title')}</h2>
        {book.ratingCount > 0 ? (
          <p className="reviews-score">
            <strong>{formatRating(book.ratingAverage, i18n.language)}</strong>
            <Stars value={book.ratingAverage} size={22} />
            <span>{t('reviews.ratings', { count: book.ratingCount })}</span>
          </p>
        ) : <p className="reviews-score">{t('reviews.none')}</p>}
      </header>
      <Mine book={book} />
      <ReviewList bookId={book.id} />
    </section>
  )
}

function Mine({ book }: { book: BookDetails }) {
  const { t } = useTranslation()
  const { user, isLoading } = useAuth()
  const mine = useReaderBook(book.id)
  const [isEditing, setIsEditing] = useState(false)

  if (isLoading) return null
  if (!user) {
    return (
      <p className="own-review">
        <Link to="/login" state={{ from: `/books/${book.slug}` }}>{t('reviews.signIn')}</Link>
      </p>
    )
  }
  if (mine.isPending) return <SkeletonRows count={1} />
  if (mine.isError) return <ErrorState error={mine.error} onRetry={() => mine.refetch()} />

  const review = mine.data.review
  if (review && !isEditing) return <OwnReviewCard bookId={book.id} review={review} onEdit={() => setIsEditing(true)} />
  return <ReviewForm bookId={book.id} review={review} onClose={() => setIsEditing(false)} />
}

function OwnReviewCard({ bookId, review, onEdit }: { bookId: string; review: OwnReview; onEdit: () => void }) {
  const { t } = useTranslation()
  const [isDeleting, setIsDeleting] = useState(false)
  const removal = useCatalogAction<void>(
    () => api(`/me/books/${bookId}/review`, { method: 'DELETE' }), () => t('reviews.deleted'), () => setIsDeleting(false))

  return (
    <div className="own-review">
      <h3>{t('reviews.mine')}</h3>
      <Stars value={review.rating} />
      {review.text && <p className="prose">{review.text}</p>}
      {review.isHidden ? <p className="reason">{t('reviews.hiddenByStaff')}</p> : (
        <div className="actions">
          <Button variant="secondary" onClick={onEdit}>{t('common.edit')}</Button>
          <Button variant="quiet" onClick={() => setIsDeleting(true)}>{t('common.delete')}</Button>
        </div>
      )}
      {isDeleting && (
        <ConfirmDialog danger title={t('reviews.deleteTitle')} text={t('reviews.deleteText')} action={t('common.delete')}
          pending={removal.isPending} onConfirm={() => removal.mutate()} onClose={() => setIsDeleting(false)} />
      )}
    </div>
  )
}

function ReviewForm({ bookId, review, onClose }: { bookId: string; review: OwnReview | null; onClose: () => void }) {
  const { t } = useTranslation()
  const toast = useToast()
  const refresh = useCatalogRefresh()
  const form = useForm(
    { rating: review ? String(review.rating) : '', text: review?.text ?? '' },
    async ({ rating, text }) => {
      await api(`/me/books/${bookId}/review`, { method: 'PUT', body: { rating: Number(rating), text } })
      await refresh()
      toast(t('reviews.saved'))
      onClose()
    },
    ({ rating }) => ({ rating: rating ? undefined : 'validation.rating_required' }),
    ['text'],
  )

  return (
    <form className="own-review" onSubmit={form.onSubmit} noValidate>
      <RatingInput label={t('reviews.yourRating')} name="rating" value={form.values.rating} error={form.field('rating').error}
        onChange={(value) => form.setValue('rating', value)} />
      <TextAreaField label={t('reviews.yourText')} hint={t('reviews.textHint')} rows={4} maxLength={2000} {...form.field('text')} />
      <FormError code={form.formError} />
      <div className="actions">
        <Button type="submit" pending={form.pending}>{t(review ? 'common.save' : 'reviews.publish')}</Button>
        {review && <Button variant="secondary" disabled={form.pending} onClick={onClose}>{t('common.cancel')}</Button>}
      </div>
    </form>
  )
}

function ReviewList({ bookId }: { bookId: string }) {
  const { t } = useTranslation()
  const [size, setSize] = useState(PAGE_SIZE)
  const ownId = useReaderBook(bookId).data?.review?.id
  const reviews = useCatalogPage<ReviewItem>(`/books/${bookId}/reviews?pageSize=${size}`)

  if (reviews.isPending) return <SkeletonRows count={2} />
  if (reviews.isError) return <ErrorState error={reviews.error} onRetry={() => reviews.refetch()} />
  // The reader's own review already stands above the list.
  const others = reviews.data.items.filter((review) => review.id !== ownId)
  if (others.length === 0) return null
  return (
    <>
      <ul className="review-list">{others.map((review) => <Review key={review.id} review={review} />)}</ul>
      {reviews.data.totalCount > reviews.data.items.length && size < 100 && (
        <Button variant="secondary" pending={reviews.isPlaceholderData} onClick={() => setSize(Math.min(100, size + PAGE_SIZE * 2))}>{t('reviews.more')}</Button>
      )}
    </>
  )
}

function Review({ review }: { review: ReviewItem }) {
  const { i18n } = useTranslation()
  return (
    <li>
      <Avatar user={review.user} size={44} />
      <div>
        <p className="review-head"><strong>{review.user.fullName}</strong><span>{formatDate(review.createdUtc, i18n.language)}</span></p>
        <Stars value={review.rating} size={16} />
        <p className="prose">{review.text}</p>
      </div>
    </li>
  )
}
