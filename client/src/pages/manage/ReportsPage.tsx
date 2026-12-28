import { useState } from 'react'
import { useTranslation } from 'react-i18next'
import { Link } from 'react-router'
import { BookCover } from '../../components/BookCover'
import { SearchBox, Select } from '../../components/filters'
import { HideBookDialog } from '../../components/HideBookDialog'
import { Pagination } from '../../components/Pagination'
import { PdfDialog } from '../../components/PdfDialog'
import { ReasonDialog } from '../../components/ReasonDialog'
import { EmptyState, ErrorState, SkeletonRows } from '../../components/states'
import { useToast } from '../../components/toast'
import { Button, PageHeader, type Option } from '../../components/ui'
import { api } from '../../lib/api'
import { useCatalogPage, useCatalogRefresh, useStaffBase } from '../../lib/catalog'
import { formatDate } from '../../lib/format'
import { usePageTitle } from '../../lib/hooks'
import { REPORT_STATUSES, useUnhideBook, type Report, type ReportStatus } from '../../lib/moderation'
import { REPORT_TYPES } from '../../lib/reader'
import { useListParams } from '../../lib/useListParams'

/** Open reports come first and the longest waiting one leads them. */
export function ReportsPage() {
  const { t } = useTranslation()
  const list = useListParams()
  const reports = useCatalogPage<Report>(`/manage/reports?${list.query}`)
  usePageTitle(t('nav.reports'))

  return (
    <>
      <PageHeader title={t('nav.reports')} lead={reports.data && t('reports.count', { count: reports.data.totalCount })} />
      <div className="filters">
        <SearchBox value={list.get('search')} label={t('reports.search')} onSearch={list.search} />
        <Select label={t('manage.status')} value={list.get('status')} onChange={(status) => list.change({ status })}
          options={[['', t('manage.allStatuses')], ...REPORT_STATUSES.map((status): Option => [status, t(`reportStatus.${status}`)])]} />
        <Select label={t('reports.type')} value={list.get('type')} onChange={(type) => list.change({ type })}
          options={[['', t('reports.allTypes')], ...REPORT_TYPES.map((type): Option => [type, t(`reportType.${type}`)])]} />
      </div>
      {reports.isPending ? <SkeletonRows count={4} />
        : reports.isError ? <ErrorState error={reports.error} onRetry={() => reports.refetch()} />
          : reports.data.items.length === 0 ? (
            <EmptyState title={t(list.query ? 'reports.notFoundTitle' : 'reports.emptyTitle')} text={t(list.query ? 'books.emptyText' : 'reports.emptyText')}>
              {list.query && <Button variant="secondary" onClick={list.clear}>{t('common.clearFilters')}</Button>}
            </EmptyState>
          ) : (
            <>
              <ul className="book-rows" data-stale={reports.isPlaceholderData}>
                {reports.data.items.map((report) => <ReportRow key={report.id} report={report} />)}
              </ul>
              <Pagination page={reports.data.page} totalPages={reports.data.totalPages} onChange={(page) => list.change({ page: String(page) })} />
            </>
          )}
    </>
  )
}

const STAMPS: Record<ReportStatus, string> = { Open: 'stamp-bad', Resolved: 'stamp-good', Dismissed: 'stamp-wait' }

function ReportRow({ report }: { report: Report }) {
  const { t, i18n } = useTranslation()
  return (
    <li className="book-row">
      <BookCover coverKey={report.book.coverKey} />
      <div className="book-row-text">
        <p className="report-stamps">
          <span className={`stamp ${STAMPS[report.status]}`}>{t(`reportStatus.${report.status}`)}</span>
          {report.book.isHidden && <span className="stamp stamp-bad">{t('visibility.bookHidden')}</span>}
        </p>
        <h2>{t(`reportType.${report.type}`)}: {report.book.title}</h2>
        <p className="prose">{report.description}</p>
        <p className="field-hint">{t('review.sentBy', { name: report.reporter, date: formatDate(report.createdUtc, i18n.language) })}</p>
        {report.status === 'Open' ? <ReportActions report={report} /> : <Outcome report={report} />}
      </div>
    </li>
  )
}

function Outcome({ report }: { report: Report }) {
  const { t, i18n } = useTranslation()
  return (
    <div className="report-outcome">
      {report.closedUtc && <p>{t('reports.closedBy', { name: report.closedBy, date: formatDate(report.closedUtc, i18n.language) })}</p>}
      {report.note && <p className="prose">{report.note}</p>}
      {report.book.isHidden && <Unhide book={report.book} />}
    </div>
  )
}

function Unhide({ book }: { book: Report['book'] }) {
  const { t } = useTranslation()
  const unhide = useUnhideBook()
  return <Button variant="secondary" pending={unhide.isPending} onClick={() => unhide.mutate(book)}>{t('visibility.showBook')}</Button>
}

type OpenDialog = 'pdf' | 'hide' | 'Resolved' | 'Dismissed'

function ReportActions({ report }: { report: Report }) {
  const { t } = useTranslation()
  const base = useStaffBase()
  const toast = useToast()
  const refresh = useCatalogRefresh()
  const [dialog, setDialog] = useState<OpenDialog | null>(null)
  const close = () => setDialog(null)

  async function finish(outcome: ReportStatus, note: string) {
    await api(`/manage/reports/${report.id}/close`, { method: 'POST', body: { outcome, note } })
    await refresh()
    toast(t('reports.closed'))
  }

  return (
    <>
      <div className="actions">
        <Button onClick={() => setDialog('Resolved')}>{t('reports.resolve')}</Button>
        <Button variant="secondary" onClick={() => setDialog('Dismissed')}>{t('reports.dismiss')}</Button>
        {report.book.isHidden ? <Unhide book={report.book} /> : <Button variant="danger" onClick={() => setDialog('hide')}>{t('visibility.hideBook')}</Button>}
        <Button variant="quiet" onClick={() => setDialog('pdf')}>{t('uploads.view')}</Button>
        <Link to={`${base}/books/${report.book.id}`} className="button button-quiet">{t('reports.fixBook')}</Link>
      </div>
      {dialog === 'pdf' && <PdfDialog book={report.book} onClose={close} />}
      {dialog === 'hide' && <HideBookDialog book={report.book} onClose={close} />}
      {(dialog === 'Resolved' || dialog === 'Dismissed') && (
        <ReasonDialog optional title={t(`reports.closeAs${dialog}`)} label={t('reports.note')} hint={t('reports.noteHint')} action={t('reports.close')}
          maxLength={1000} onSubmit={(note) => finish(dialog, note)} onClose={close} />
      )}
    </>
  )
}
