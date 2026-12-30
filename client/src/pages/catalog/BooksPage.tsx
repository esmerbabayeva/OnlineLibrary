import { useTranslation } from 'react-i18next'
import { Link, useParams } from 'react-router'
import { BookShelf, BookShelfSkeleton } from '../../components/BookShelf'
import { SearchBox, Select, YearRange } from '../../components/filters'
import { Pagination } from '../../components/Pagination'
import { EmptyState, ErrorState, PageLoader } from '../../components/states'
import { Button, PageHeader, type Option } from '../../components/ui'
import { useCatalog, useCatalogPage, useCategories, useNameOf, type BookFilters, type BookListItem } from '../../lib/catalog'
import { usePageTitle } from '../../lib/hooks'
import { useListParams } from '../../lib/useListParams'

export function BooksPage() {
  const { t } = useTranslation()
  usePageTitle(t('books.title'))
  return <Catalogue title={t('books.title')} />
}

export function CategoryPage() {
  const { t } = useTranslation()
  const { slug } = useParams()
  const nameOf = useNameOf()
  const categories = useCategories()
  const category = categories.data?.find((item) => item.slug === slug)
  usePageTitle(category ? nameOf(category) : t('nav.categories'))

  if (categories.isPending) return <PageLoader />
  if (categories.isError) return <ErrorState error={categories.error} onRetry={() => categories.refetch()} />
  if (!category) {
    return (
      <EmptyState title={t('categories.notFoundTitle')} text={t('categories.notFoundText')}>
        <Link to="/categories" className="button button-primary">{t('nav.allCategories')}</Link>
      </EmptyState>
    )
  }
  return <Catalogue title={nameOf(category)} category={category.slug} />
}

function Catalogue({ title, category }: { title: string; category?: string }) {
  const { t } = useTranslation()
  const list = useListParams()
  const query = new URLSearchParams(list.query)
  if (category) query.set('category', category)
  const books = useCatalogPage<BookListItem>(`/books?${query}`)

  const isFiltered = ['search', 'category', 'language', 'yearFrom', 'yearTo', 'page'].some(list.get)
  return (
    <>
      <PageHeader title={title} lead={books.data && t('books.count', { count: books.data.totalCount })} />
      <BookFilterBar list={list} withCategory={!category} />

      {books.isPending ? <BookShelfSkeleton count={12} />
        : books.isError ? <ErrorState error={books.error} onRetry={() => books.refetch()} />
          : books.data.items.length > 0 ? (
            <>
              <BookShelf books={books.data.items} isStale={books.isPlaceholderData} />
              <Pagination page={books.data.page} totalPages={books.data.totalPages} onChange={(page) => list.change({ page: String(page) })} />
            </>
          ) : isFiltered ? (
            <EmptyState title={t('books.emptyTitle')} text={t('books.emptyText')}>
              <div className="actions">
                <Button variant="secondary" onClick={list.clear}>{t('common.clearFilters')}</Button>
                {list.get('search') && (
                  <Link to={`/requests?${new URLSearchParams({ title: list.get('search') })}`} className="button button-primary">{t('requests.new')}</Link>
                )}
              </div>
            </EmptyState>
          ) : <EmptyState title={t('books.noneTitle')} text={t('books.noneText')} />}
    </>
  )
}

function BookFilterBar({ list, withCategory }: { list: ReturnType<typeof useListParams>; withCategory: boolean }) {
  const { t } = useTranslation()
  const nameOf = useNameOf()
  const { data: categories = [] } = useCategories()
  const { data: filters } = useCatalog<BookFilters>('/book-filters')
  const languages = (filters?.languages ?? []).map((code): Option => [code, t(`bookLanguage.${code}`)])

  return (
    <div className="filters">
      <SearchBox value={list.get('search')} label={t('books.search')} onSearch={list.search} />
      {withCategory && (
        <Select label={t('books.category')} value={list.get('category')} onChange={(category) => list.change({ category })}
          options={[['', t('nav.allCategories')], ...categories.map((item): Option => [item.slug, nameOf(item)])]} />
      )}
      <Select label={t('books.language')} value={list.get('language')} onChange={(language) => list.change({ language })}
        options={[['', t('books.allLanguages')], ...languages]} />
      <YearRange from={list.get('yearFrom')} to={list.get('yearTo')} onChange={(yearFrom, yearTo) => list.change({ yearFrom, yearTo })} />
      <Select label={t('books.sort')} value={list.get('sort') || 'Newest'} onChange={(sort) => list.change({ sort })}
        options={[
          ['Newest', t('books.sortNewest')], ['Rating', t('books.sortRating')],
          ['Downloads', t('books.sortDownloads')], ['Title', t('books.sortTitle')],
        ]} />
    </div>
  )
}
