import { useTranslation } from 'react-i18next'
import { Link } from 'react-router'
import { BookCover } from '../../components/BookCover'
import { SearchBox } from '../../components/filters'
import { Pagination } from '../../components/Pagination'
import { EmptyState, ErrorState, SkeletonRows } from '../../components/states'
import { Button, PageHeader } from '../../components/ui'
import { authorNames } from '../../lib/bookForm'
import { useCatalogPage, useNameOf, useStaffBase, type ManagedBookListItem } from '../../lib/catalog'
import { formatDate } from '../../lib/format'
import { usePageTitle } from '../../lib/hooks'
import { useListParams } from '../../lib/useListParams'

/** The longest waiting book comes first. */
export function PendingPage() {
  const { t } = useTranslation()
  const list = useListParams()
  const books = useCatalogPage<ManagedBookListItem>(`/manage/books?${new URLSearchParams([...new URLSearchParams(list.query), ['status', 'Pending'], ['sort', 'Oldest']])}`)
  usePageTitle(t('nav.pending'))

  return (
    <>
      <PageHeader title={t('nav.pending')} lead={books.data && t('books.count', { count: books.data.totalCount })} />
      <div className="filters"><SearchBox value={list.get('search')} label={t('books.search')} onSearch={list.search} /></div>
      {books.isPending ? <SkeletonRows count={4} />
        : books.isError ? <ErrorState error={books.error} onRetry={() => books.refetch()} />
          : books.data.items.length === 0 ? (
            <EmptyState title={t(list.query ? 'books.emptyTitle' : 'review.emptyTitle')} text={t(list.query ? 'books.emptyText' : 'review.emptyText')}>
              {list.query && <Button variant="secondary" onClick={list.clear}>{t('common.clearFilters')}</Button>}
            </EmptyState>
          ) : (
            <>
              <ul className="book-rows" data-stale={books.isPlaceholderData}>
                {books.data.items.map((book) => <PendingRow key={book.id} book={book} />)}
              </ul>
              <Pagination page={books.data.page} totalPages={books.data.totalPages} onChange={(page) => list.change({ page: String(page) })} />
            </>
          )}
    </>
  )
}

function PendingRow({ book }: { book: ManagedBookListItem }) {
  const { t, i18n } = useTranslation()
  const nameOf = useNameOf()
  const base = useStaffBase()
  return (
    <li className="book-row">
      <BookCover coverKey={book.coverKey} />
      <div className="book-row-text">
        <h2>{book.title}</h2>
        <p>{authorNames(book.authors)}</p>
        <p className="field-hint">{nameOf(book.category)}</p>
        <p className="field-hint">{t('review.sentBy', { name: book.uploadedBy, date: formatDate(book.createdUtc, i18n.language) })}</p>
        <div className="actions">
          <Link to={`${base}/pending/${book.id}`} className="button button-primary" aria-label={`${t('review.open')}: ${book.title}`}>{t('review.open')}</Link>
        </div>
      </div>
    </li>
  )
}
