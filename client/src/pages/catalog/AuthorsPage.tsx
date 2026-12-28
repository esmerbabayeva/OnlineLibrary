import { useTranslation } from 'react-i18next'
import { Link } from 'react-router'
import { SearchBox, Select } from '../../components/filters'
import { Pagination } from '../../components/Pagination'
import { Portrait } from '../../components/Portrait'
import { EmptyState, ErrorState, PageLoader } from '../../components/states'
import { Button, PageHeader } from '../../components/ui'
import { useCatalogPage, type AuthorListItem } from '../../lib/catalog'
import { formatRange, formatYear } from '../../lib/format'
import { usePageTitle } from '../../lib/hooks'
import { useListParams } from '../../lib/useListParams'

export function AuthorsPage() {
  const { t } = useTranslation()
  const list = useListParams()
  const authors = useCatalogPage<AuthorListItem>(`/authors?${list.query}`)
  usePageTitle(t('authors.title'))

  return (
    <>
      <PageHeader title={t('authors.title')} lead={authors.data && t('authors.count', { count: authors.data.totalCount })} />
      <div className="filters">
        <SearchBox value={list.get('search')} label={t('authors.search')} onSearch={list.search} />
        <Select label={t('books.sort')} value={list.get('sort') || 'Name'} onChange={(sort) => list.change({ sort })}
          options={[['Name', t('authors.sortName')], ['Books', t('authors.sortBooks')], ['Newest', t('books.sortNewest')]]} />
      </div>

      {authors.isPending ? <PageLoader />
        : authors.isError ? <ErrorState error={authors.error} onRetry={() => authors.refetch()} />
          : authors.data.items.length > 0 ? (
            <>
              <AuthorGrid authors={authors.data.items} isStale={authors.isPlaceholderData} />
              <Pagination page={authors.data.page} totalPages={authors.data.totalPages} onChange={(page) => list.change({ page: String(page) })} />
            </>
          ) : (
            <EmptyState title={t('authors.emptyTitle')} text={t('authors.emptyText')}>
              {list.query && <Button variant="secondary" onClick={list.clear}>{t('common.clearFilters')}</Button>}
            </EmptyState>
          )}
    </>
  )
}

function AuthorGrid({ authors, isStale }: { authors: AuthorListItem[]; isStale: boolean }) {
  const { t, i18n } = useTranslation()
  const year = (value: number | null) => (value === null ? null : formatYear(value, i18n.language))
  return (
    <ul className="author-grid" data-stale={isStale}>
      {authors.map((author) => {
        const life = formatRange(year(author.birthYear), year(author.deathYear))
        return (
          <li key={author.id}>
            <Link to={`/authors/${author.slug}`} className="author-card">
              <Portrait author={author} size={108} />
              <strong>{author.fullName}</strong>
              {life && <span>{life}</span>}
              <span>{t('books.count', { count: author.bookCount })}</span>
            </Link>
          </li>
        )
      })}
    </ul>
  )
}
