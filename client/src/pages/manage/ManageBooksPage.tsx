import { useState } from 'react'
import { useTranslation } from 'react-i18next'
import { Link } from 'react-router'
import { ConfirmDialog } from '../../components/ConfirmDialog'
import { HideBookDialog } from '../../components/HideBookDialog'
import { SearchBox, Select } from '../../components/filters'
import { Pagination } from '../../components/Pagination'
import { EmptyState, ErrorState, SkeletonRows } from '../../components/states'
import { StatusStamp } from '../../components/StatusStamp'
import { Button, PageHeader, type Option } from '../../components/ui'
import { api, imageUrl } from '../../lib/api'
import {
  BOOK_STATUSES, useCatalogAction, useCatalogPage, useCategories, useNameOf, useStaffBase, type ManagedBookListItem,
} from '../../lib/catalog'
import { formatDate } from '../../lib/format'
import { usePageTitle } from '../../lib/hooks'
import { useUnhideBook } from '../../lib/moderation'
import { useListParams } from '../../lib/useListParams'

const HIDDEN = 'hidden'

export function ManageBooksPage() {
  const { t } = useTranslation()
  const nameOf = useNameOf()
  const list = useListParams()
  const { data: categories = [] } = useCategories()
  const books = useCatalogPage<ManagedBookListItem>(`/manage/books?${list.query}`)
  const [removed, setRemoved] = useState<ManagedBookListItem | null>(null)
  const [hidden, setHidden] = useState<ManagedBookListItem | null>(null)
  const removal = useCatalogAction<ManagedBookListItem>(
    (book) => api(`/manage/books/${book.id}`, { method: 'DELETE' }),
    (book) => t('manage.deleted', { name: book.title }),
    () => setRemoved(null),
  )
  usePageTitle(t('books.title'))

  return (
    <>
      <PageHeader title={t('books.title')} lead={books.data && t('books.count', { count: books.data.totalCount })} />
      <div className="filters">
        <SearchBox value={list.get('search')} label={t('books.search')} onSearch={list.search} />
        <Select label={t('books.category')} value={list.get('category')} onChange={(category) => list.change({ category })}
          options={[['', t('nav.allCategories')], ...categories.map((item): Option => [item.slug, nameOf(item)])]} />
        <Select label={t('manage.status')} value={list.get('isHidden') ? HIDDEN : list.get('status')}
          onChange={(status) => list.change(status === HIDDEN ? { status: '', isHidden: 'true' } : { status, isHidden: '' })}
          options={[['', t('manage.allStatuses')], ...BOOK_STATUSES.map((status): Option => [status, t(`bookStatus.${status}`)]), [HIDDEN, t('bookStatus.hidden')]]} />
      </div>

      {books.isPending ? <SkeletonRows count={6} />
        : books.isError ? <ErrorState error={books.error} onRetry={() => books.refetch()} />
          : books.data.items.length === 0 ? (
            <EmptyState title={t(list.query ? 'books.emptyTitle' : 'books.noneTitle')} text={t(list.query ? 'books.emptyText' : 'books.noneText')}>
              {list.query && <Button variant="secondary" onClick={list.clear}>{t('common.clearFilters')}</Button>}
            </EmptyState>
          ) : (
            <>
              <BookTable books={books.data.items} isStale={books.isPlaceholderData} onDelete={setRemoved} onHide={setHidden} />
              <Pagination page={books.data.page} totalPages={books.data.totalPages} onChange={(page) => list.change({ page: String(page) })} />
            </>
          )}

      {hidden && <HideBookDialog book={hidden} onClose={() => setHidden(null)} />}
      {removed && (
        <ConfirmDialog danger title={t('manage.deleteBookTitle')} text={t('manage.deleteBookText', { name: removed.title })}
          action={t('common.delete')} pending={removal.isPending} onConfirm={() => removal.mutate(removed)} onClose={() => setRemoved(null)} />
      )}
    </>
  )
}

type BookHandler = (book: ManagedBookListItem) => void

interface TableProps { books: ManagedBookListItem[]; isStale: boolean; onDelete: BookHandler; onHide: BookHandler }

function BookTable({ books, isStale, onDelete, onHide }: TableProps) {
  const { t, i18n } = useTranslation()
  const nameOf = useNameOf()
  const base = useStaffBase()
  const unhide = useUnhideBook()
  return (
    <table className="table" data-stale={isStale}>
      <thead>
        <tr>
          <th>{t('manage.book')}</th><th>{t('books.category')}</th><th>{t('manage.status')}</th><th>{t('book.added')}</th>
          <th><span className="visually-hidden">{t('users.actions')}</span></th>
        </tr>
      </thead>
      <tbody>
        {books.map((book) => (
          <tr key={book.id}>
            <td>
              <span className="person">
                <img className="thumb" src={imageUrl('covers', book.coverKey)} alt="" loading="lazy" width={40} height={60} />
                <span><strong>{book.title}</strong><small>{book.authors.map((author) => author.name).join(', ')}</small></span>
              </span>
            </td>
            <td data-label={t('books.category')}>{nameOf(book.category)}</td>
            <td data-label={t('manage.status')}><StatusStamp book={book} /></td>
            <td data-label={t('book.added')}>{formatDate(book.createdUtc, i18n.language)}</td>
            <td>
              <span className="row-actions">
                <Link to={`${base}/books/${book.id}`} className="button button-quiet" aria-label={`${t('common.edit')}: ${book.title}`}>{t('common.edit')}</Link>
                {book.isHidden && <Button variant="quiet" aria-label={`${t('visibility.show')}: ${book.title}`} onClick={() => unhide.mutate(book)}>{t('visibility.show')}</Button>}
                {!book.isHidden && book.status === 'Approved' && (
                  <Button variant="quiet" aria-label={`${t('visibility.hide')}: ${book.title}`} onClick={() => onHide(book)}>{t('visibility.hide')}</Button>
                )}
                <Button variant="quiet" aria-label={`${t('common.delete')}: ${book.title}`} onClick={() => onDelete(book)}>{t('common.delete')}</Button>
              </span>
            </td>
          </tr>
        ))}
      </tbody>
    </table>
  )
}
