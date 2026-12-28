import { Plus } from 'lucide-react'
import { useState } from 'react'
import { useTranslation } from 'react-i18next'
import { Link } from 'react-router'
import { ConfirmDialog } from '../../components/ConfirmDialog'
import { SearchBox, Select } from '../../components/filters'
import { Pagination } from '../../components/Pagination'
import { Portrait } from '../../components/Portrait'
import { EmptyState, ErrorState, SkeletonRows } from '../../components/states'
import { Button, PageHeader } from '../../components/ui'
import { api } from '../../lib/api'
import { useCatalogAction, useCatalogPage, useStaffBase, type AuthorListItem } from '../../lib/catalog'
import { countryName } from '../../lib/countries'
import { formatRange, formatYear } from '../../lib/format'
import { usePageTitle } from '../../lib/hooks'
import { useListParams } from '../../lib/useListParams'

export function ManageAuthorsPage() {
  const { t } = useTranslation()
  const base = useStaffBase()
  const list = useListParams()
  const authors = useCatalogPage<AuthorListItem>(`/manage/authors?${list.query}`)
  const [removed, setRemoved] = useState<AuthorListItem | null>(null)
  const removal = useCatalogAction<AuthorListItem>(
    (author) => api(`/manage/authors/${author.id}`, { method: 'DELETE' }),
    (author) => t('manage.deleted', { name: author.fullName }),
    () => setRemoved(null),
  )
  usePageTitle(t('authors.title'))

  return (
    <>
      <PageHeader title={t('authors.title')} lead={authors.data && t('authors.count', { count: authors.data.totalCount })}>
        <Link to={`${base}/authors/new`} className="button button-primary"><Plus size={18} aria-hidden />{t('manage.newAuthor')}</Link>
      </PageHeader>
      <div className="filters">
        <SearchBox value={list.get('search')} label={t('authors.search')} onSearch={list.search} />
        <Select label={t('books.sort')} value={list.get('sort') || 'Name'} onChange={(sort) => list.change({ sort })}
          options={[['Name', t('authors.sortName')], ['Books', t('authors.sortBooks')], ['Newest', t('books.sortNewest')]]} />
      </div>

      {authors.isPending ? <SkeletonRows count={6} />
        : authors.isError ? <ErrorState error={authors.error} onRetry={() => authors.refetch()} />
          : authors.data.items.length === 0 ? (
            <EmptyState title={t('authors.emptyTitle')} text={t('authors.emptyText')}>
              {list.query && <Button variant="secondary" onClick={list.clear}>{t('common.clearFilters')}</Button>}
            </EmptyState>
          ) : (
            <>
              <AuthorTable authors={authors.data.items} isStale={authors.isPlaceholderData} onDelete={setRemoved} />
              <Pagination page={authors.data.page} totalPages={authors.data.totalPages} onChange={(page) => list.change({ page: String(page) })} />
            </>
          )}

      {removed && (
        <ConfirmDialog danger title={t('manage.deleteAuthorTitle')} text={t('manage.deleteAuthorText', { name: removed.fullName })}
          action={t('common.delete')} pending={removal.isPending} onConfirm={() => removal.mutate(removed)} onClose={() => setRemoved(null)} />
      )}
    </>
  )
}

interface TableProps { authors: AuthorListItem[]; isStale: boolean; onDelete: (author: AuthorListItem) => void }

function AuthorTable({ authors, isStale, onDelete }: TableProps) {
  const { t, i18n } = useTranslation()
  const base = useStaffBase()
  const year = (value: number | null) => (value === null ? null : formatYear(value, i18n.language))
  return (
    <table className="table" data-stale={isStale}>
      <thead>
        <tr>
          <th>{t('users.name')}</th><th>{t('manage.country')}</th><th>{t('books.title')}</th>
          <th><span className="visually-hidden">{t('users.actions')}</span></th>
        </tr>
      </thead>
      <tbody>
        {authors.map((author) => (
          <tr key={author.id}>
            <td>
              <span className="person">
                <Portrait author={author} size={38} />
                <span>
                  <strong>{author.fullName}</strong>
                  <small>{author.isApproved ? formatRange(year(author.birthYear), year(author.deathYear)) : t('manage.authorWaits')}</small>
                </span>
              </span>
            </td>
            <td data-label={t('manage.country')}>{author.countryCode ? countryName(author.countryCode, i18n.language) : '–'}</td>
            <td data-label={t('books.title')}>{author.bookCount}</td>
            <td>
              <span className="row-actions">
                <Link to={`${base}/authors/${author.id}`} className="button button-quiet" aria-label={`${t('common.edit')}: ${author.fullName}`}>{t('common.edit')}</Link>
                <Button variant="quiet" aria-label={`${t('common.delete')}: ${author.fullName}`} onClick={() => onDelete(author)}>{t('common.delete')}</Button>
              </span>
            </td>
          </tr>
        ))}
      </tbody>
    </table>
  )
}
