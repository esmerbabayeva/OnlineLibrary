import { useTranslation } from 'react-i18next'
import { Link } from 'react-router'
import { useAuth } from '../../auth/AuthContext'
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
  const { user, isLoading } = useAuth()
  const list = useListParams()
  const isFollowed = !!user && list.get('view') === 'followed'
  const [search, sort, page] = [list.get('search'), list.get('sort') || 'Name', list.get('page') || '1']
  const authors = useCatalogPage<AuthorListItem>(`${isFollowed ? '/me' : ''}/authors?${new URLSearchParams({ search, sort, page })}`, !isLoading)
  usePageTitle(t('authors.title'))

  return (
    <>
      <PageHeader title={t('authors.title')} lead={authors.data && t('authors.count', { count: authors.data.totalCount })} />
      {user && (
        <nav className="tabs" aria-label={t('authors.title')}>
          <Link to="?" aria-current={isFollowed ? undefined : 'page'}>{t('authors.all')}</Link>
          <Link to="?view=followed" aria-current={isFollowed ? 'page' : undefined}>{t('authors.following')}</Link>
        </nav>
      )}
      <div className="filters">
        <SearchBox key={String(isFollowed)} value={search} label={t('authors.search')} onSearch={list.search} />
        <Select label={t('books.sort')} value={sort} onChange={(sort) => list.change({ sort })}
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
            <EmptyState title={t(isFollowed && !search ? 'authors.noneFollowed' : 'authors.emptyTitle')}
              text={t(isFollowed && !search ? 'authors.noneFollowedText' : 'authors.emptyText')}>
              {search && <Button variant="secondary" onClick={() => list.search('')}>{t('common.clearFilters')}</Button>}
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
