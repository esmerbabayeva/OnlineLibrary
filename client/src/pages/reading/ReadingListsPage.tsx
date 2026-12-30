import { useTranslation } from 'react-i18next'
import { Link } from 'react-router'
import { BookCover } from '../../components/BookCover'
import { SearchBox } from '../../components/filters'
import { Pagination } from '../../components/Pagination'
import { ReadingProgress } from '../../components/ReadingProgress'
import { ShelfSelect } from '../../components/ShelfSelect'
import { EmptyState, ErrorState, SkeletonRows } from '../../components/states'
import { Button, PageHeader } from '../../components/ui'
import { useCatalogPage } from '../../lib/catalog'
import { formatDate } from '../../lib/format'
import { usePageTitle } from '../../lib/hooks'
import { SHELVES, type ReadingItem, type ReadingShelf } from '../../lib/reading'
import { useListParams } from '../../lib/useListParams'

export function ReadingListsPage() {
  const { t } = useTranslation()
  const list = useListParams()
  const shelf = SHELVES.find((name) => name === list.get('shelf')) ?? 'Reading'
  const [search, page] = [list.get('search'), list.get('page') || '1']
  const books = useCatalogPage<ReadingItem>(`/me/reading?${new URLSearchParams({ shelf, search, page, pageSize: '12' })}`)
  usePageTitle(t('nav.readingLists'))

  return (
    <>
      <PageHeader title={t('nav.readingLists')} lead={t('reading.lead')} />
      <nav className="tabs" aria-label={t('nav.readingLists')}>
        {SHELVES.map((name) => (
          <Link key={name} to={`?shelf=${name}`} aria-current={name === shelf ? 'page' : undefined}>{t(`reading.shelf.${name}`)}</Link>
        ))}
      </nav>
      {(search || !!books.data?.totalCount) && (
        <div className="filters"><SearchBox key={shelf} value={search} label={t('books.search')} onSearch={list.search} /></div>
      )}
      {books.isPending ? <SkeletonRows count={4} />
        : books.isError ? <ErrorState error={books.error} onRetry={() => books.refetch()} />
          : books.data.items.length > 0 ? (
            <>
              <ul className="reading-list" data-stale={books.isPlaceholderData}>
                {books.data.items.map((item) => <ReadingRow key={item.book.id} item={item} shelf={shelf} />)}
              </ul>
              <Pagination page={books.data.page} totalPages={books.data.totalPages} onChange={(next) => list.change({ page: String(next) })} />
            </>
          ) : search ? (
            <EmptyState title={t('books.emptyTitle')} text={t('books.emptyText')}>
              <Button variant="secondary" onClick={() => list.search('')}>{t('common.clearFilters')}</Button>
            </EmptyState>
          ) : (
            <EmptyState title={t(`reading.empty.${shelf}`)} text={t(`reading.emptyText.${shelf}`)}>
              <Link to="/books" className="button button-primary">{t('home.browse')}</Link>
            </EmptyState>
          )}
    </>
  )
}

function ReadingRow({ item, shelf }: { item: ReadingItem; shelf: ReadingShelf }) {
  const { t, i18n } = useTranslation()
  const { book, pageCount, lastPage, shelvedUtc } = item
  const date = formatDate(shelvedUtc, i18n.language)
  return (
    <li>
      <Link to={`/books/${book.slug}`} tabIndex={-1} aria-hidden className="reading-cover"><BookCover coverKey={book.coverKey} /></Link>
      <div className="reading-text">
        <h2 lang={book.languageCode}><Link to={`/books/${book.slug}`}>{book.title}</Link></h2>
        <p>{book.authors.map((author) => author.name).join(', ')}</p>
        {shelf === 'Reading' && lastPage ? <ReadingProgress page={lastPage} total={pageCount} />
          : <p>{t(shelf === 'Finished' ? 'reading.finishedOn' : 'reading.addedOn', { date })}</p>}
      </div>
      <div className="reading-actions">
        <Link to={`/books/${book.slug}/read`} className={`button button-${shelf === 'Reading' ? 'primary' : 'secondary'}`}>
          {t(shelf === 'Finished' ? 'book.readAgain' : lastPage ? 'book.continue' : 'book.read')}
        </Link>
        <ShelfSelect book={book} shelf={shelf} />
      </div>
    </li>
  )
}
