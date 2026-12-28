import { useTranslation } from 'react-i18next'
import { Link } from 'react-router'
import { Avatar } from '../../components/Avatar'
import { SearchBox, Select } from '../../components/filters'
import { Pagination } from '../../components/Pagination'
import { Stars } from '../../components/Stars'
import { EmptyState, ErrorState, SkeletonRows } from '../../components/states'
import { Button, PageHeader, type Option } from '../../components/ui'
import { api } from '../../lib/api'
import { useCatalogAction, useCatalogPage } from '../../lib/catalog'
import { formatDate } from '../../lib/format'
import { usePageTitle } from '../../lib/hooks'
import type { ManagedReview } from '../../lib/moderation'
import { useListParams } from '../../lib/useListParams'

export function ManageReviewsPage() {
  const { t } = useTranslation()
  const list = useListParams()
  const reviews = useCatalogPage<ManagedReview>(`/manage/reviews?${list.query}`)
  usePageTitle(t('nav.reviews'))

  return (
    <>
      <PageHeader title={t('nav.reviews')} lead={reviews.data && t('reviews.count', { count: reviews.data.totalCount })} />
      <div className="filters">
        <SearchBox value={list.get('search')} label={t('reviews.search')} onSearch={list.search} />
        <Select label={t('reviews.rating')} value={list.get('rating')} onChange={(rating) => list.change({ rating })}
          options={[['', t('reviews.allRatings')], ...[5, 4, 3, 2, 1].map((rating): Option => [String(rating), t('reviews.stars', { count: rating })])]} />
        <Select label={t('manage.status')} value={list.get('isHidden')} onChange={(isHidden) => list.change({ isHidden })}
          options={[['', t('manage.allStatuses')], ['false', t('reviews.visible')], ['true', t('reviews.hidden')]]} />
      </div>
      {reviews.isPending ? <SkeletonRows count={5} />
        : reviews.isError ? <ErrorState error={reviews.error} onRetry={() => reviews.refetch()} />
          : reviews.data.items.length === 0 ? (
            <EmptyState title={t(list.query ? 'reviews.notFoundTitle' : 'reviews.emptyTitle')} text={t(list.query ? 'books.emptyText' : 'reviews.emptyText')}>
              {list.query && <Button variant="secondary" onClick={list.clear}>{t('common.clearFilters')}</Button>}
            </EmptyState>
          ) : (
            <>
              <ul className="book-rows" data-stale={reviews.isPlaceholderData}>
                {reviews.data.items.map((review) => <ReviewRow key={review.id} review={review} />)}
              </ul>
              <Pagination page={reviews.data.page} totalPages={reviews.data.totalPages} onChange={(page) => list.change({ page: String(page) })} />
            </>
          )}
    </>
  )
}

function ReviewRow({ review }: { review: ManagedReview }) {
  const { t, i18n } = useTranslation()
  const change = useCatalogAction<boolean>(
    (isHidden) => api(`/manage/reviews/${review.id}/hidden`, { method: 'PUT', body: { isHidden } }),
    (isHidden) => t(isHidden ? 'reviews.nowHidden' : 'reviews.nowVisible'), () => {})

  return (
    <li className="review-row" data-hidden={review.isHidden}>
      <Avatar user={review.user} size={44} />
      <div className="book-row-text">
        <p className="review-head"><strong>{review.user.fullName}</strong><span>{formatDate(review.createdUtc, i18n.language)}</span></p>
        <Link to={`/books/${review.book.slug}`}>{review.book.title}</Link>
        <Stars value={review.rating} />
        {review.text ? <p className="prose">{review.text}</p> : <p className="field-hint">{t('reviews.noText')}</p>}
      </div>
      <div className="review-row-side">
        {review.isHidden && <span className="stamp stamp-bad">{t('reviews.hidden')}</span>}
        <Button variant="secondary" pending={change.isPending} onClick={() => change.mutate(!review.isHidden)}>
          {t(review.isHidden ? 'visibility.show' : 'visibility.hide')}
        </Button>
      </div>
    </li>
  )
}
