import { Plus } from 'lucide-react'
import { useState } from 'react'
import { useTranslation } from 'react-i18next'
import { Link } from 'react-router'
import { BookCover } from '../../components/BookCover'
import { ConfirmDialog } from '../../components/ConfirmDialog'
import { SearchBox, Select } from '../../components/filters'
import { Pagination } from '../../components/Pagination'
import { PdfDialog } from '../../components/PdfDialog'
import { EmptyState, ErrorState, SkeletonRows } from '../../components/states'
import { StatusStamp } from '../../components/StatusStamp'
import { Button, PageHeader, type Option } from '../../components/ui'
import { api } from '../../lib/api'
import { authorNames } from '../../lib/bookForm'
import { BOOK_STATUSES, useCatalogAction, useCatalogPage, useNameOf, type UploadListItem } from '../../lib/catalog'
import { formatDate } from '../../lib/format'
import { usePageTitle } from '../../lib/hooks'
import { useListParams } from '../../lib/useListParams'

export function MyUploadsPage() {
  const { t } = useTranslation()
  const list = useListParams()
  const uploads = useCatalogPage<UploadListItem>(`/me/uploads?${list.query}`)
  const [opened, setOpened] = useState<UploadListItem | null>(null)
  const [removed, setRemoved] = useState<UploadListItem | null>(null)
  const removal = useCatalogAction<UploadListItem>(
    (upload) => api(`/me/uploads/${upload.id}`, { method: 'DELETE' }),
    (upload) => t('manage.deleted', { name: upload.title }),
    () => setRemoved(null),
  )
  usePageTitle(t('nav.myUploads'))

  return (
    <>
      <PageHeader title={t('nav.myUploads')} lead={uploads.data && t('books.count', { count: uploads.data.totalCount })}>
        <Link to="/upload" className="button button-primary"><Plus size={18} aria-hidden />{t('nav.upload')}</Link>
      </PageHeader>
      <div className="filters">
        <SearchBox value={list.get('search')} label={t('books.search')} onSearch={list.search} />
        <Select label={t('manage.status')} value={list.get('status')} onChange={(status) => list.change({ status })}
          options={[['', t('manage.allStatuses')], ...BOOK_STATUSES.map((status): Option => [status, t(`bookStatus.${status}`)])]} />
      </div>

      {uploads.isPending ? <SkeletonRows count={4} />
        : uploads.isError ? <ErrorState error={uploads.error} onRetry={() => uploads.refetch()} />
          : uploads.data.items.length === 0 ? (
            <EmptyState title={t(list.query ? 'books.emptyTitle' : 'uploads.emptyTitle')} text={t(list.query ? 'books.emptyText' : 'uploads.emptyText')}>
              {list.query && <Button variant="secondary" onClick={list.clear}>{t('common.clearFilters')}</Button>}
            </EmptyState>
          ) : (
            <>
              <ul className="book-rows" data-stale={uploads.isPlaceholderData}>
                {uploads.data.items.map((upload) => (
                  <UploadRow key={upload.id} upload={upload} onOpen={() => setOpened(upload)} onDelete={() => setRemoved(upload)} />
                ))}
              </ul>
              <Pagination page={uploads.data.page} totalPages={uploads.data.totalPages} onChange={(page) => list.change({ page: String(page) })} />
            </>
          )}

      {opened && <PdfDialog book={opened} onClose={() => setOpened(null)} />}
      {removed && (
        <ConfirmDialog danger title={t('uploads.deleteTitle')} text={t('uploads.deleteText', { name: removed.title })}
          action={t('common.delete')} pending={removal.isPending} onConfirm={() => removal.mutate(removed)} onClose={() => setRemoved(null)} />
      )}
    </>
  )
}

function UploadRow({ upload, onOpen, onDelete }: { upload: UploadListItem; onOpen: () => void; onDelete: () => void }) {
  const { t, i18n } = useTranslation()
  const nameOf = useNameOf()
  const isPublic = upload.status === 'Approved' && !upload.isHidden
  const reason = upload.isHidden ? upload.hiddenReason : upload.rejectionReason

  return (
    <li className="book-row">
      <BookCover coverKey={upload.coverKey} />
      <div className="book-row-text">
        <StatusStamp book={upload} />
        <h2>{upload.title}</h2>
        <p>{authorNames(upload.authors)}</p>
        <p className="field-hint">{nameOf(upload.category)}, {formatDate(upload.createdUtc, i18n.language)}</p>
        {reason && <p className="reason"><strong>{t(upload.isHidden ? 'uploads.hiddenReason' : 'uploads.rejectionReason')}</strong> {reason}</p>}
        <div className="actions">
          {upload.status === 'Rejected' && <Link to={`/my-uploads/${upload.id}`} className="button button-primary">{t('uploads.correct')}</Link>}
          {isPublic && <Link to={`/books/${upload.slug}`} className="button button-secondary">{t('uploads.openPage')}</Link>}
          <Button variant="secondary" aria-label={`${t('uploads.view')}: ${upload.title}`} onClick={onOpen}>{t('uploads.view')}</Button>
          {upload.status === 'Pending' && <Link to={`/my-uploads/${upload.id}`} className="button button-quiet">{t('common.edit')}</Link>}
          {upload.status !== 'Approved' && <Button variant="quiet" aria-label={`${t('common.delete')}: ${upload.title}`} onClick={onDelete}>{t('common.delete')}</Button>}
        </div>
      </div>
    </li>
  )
}
