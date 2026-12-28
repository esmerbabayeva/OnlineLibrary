import { useTranslation } from 'react-i18next'
import { Link } from 'react-router'
import { BookShelf, BookShelfSkeleton } from '../components/BookShelf'
import { SearchBox } from '../components/filters'
import { Pagination } from '../components/Pagination'
import { EmptyState, ErrorState } from '../components/states'
import { Button, PageHeader } from '../components/ui'
import { useCatalogPage, type BookListItem } from '../lib/catalog'
import { usePageTitle } from '../lib/hooks'
import { useListParams } from '../lib/useListParams'

export function FavoritesPage() {
  const { t } = useTranslation()
  const list = useListParams()
  const books = useCatalogPage<BookListItem>(`/me/favorites?${list.query}`)
  usePageTitle(t('nav.favorites'))

  return (
    <>
      <PageHeader title={t('nav.favorites')} lead={books.data && t('books.count', { count: books.data.totalCount })} />
      {(list.query || !!books.data?.totalCount) && (
        <div className="filters"><SearchBox value={list.get('search')} label={t('books.search')} onSearch={list.search} /></div>
      )}
      {books.isPending ? <BookShelfSkeleton count={6} />
        : books.isError ? <ErrorState error={books.error} onRetry={() => books.refetch()} />
          : books.data.items.length > 0 ? (
            <>
              <BookShelf books={books.data.items} isStale={books.isPlaceholderData} />
              <Pagination page={books.data.page} totalPages={books.data.totalPages} onChange={(page) => list.change({ page: String(page) })} />
            </>
          ) : list.query ? (
            <EmptyState title={t('books.emptyTitle')} text={t('books.emptyText')}>
              <Button variant="secondary" onClick={list.clear}>{t('common.clearFilters')}</Button>
            </EmptyState>
          ) : (
            <EmptyState title={t('favorites.emptyTitle')} text={t('favorites.emptyText')}>
              <Link to="/books" className="button button-primary">{t('home.browse')}</Link>
            </EmptyState>
          )}
    </>
  )
}
