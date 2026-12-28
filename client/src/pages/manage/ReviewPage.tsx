import { useMutation } from '@tanstack/react-query'
import { useState, type ReactNode } from 'react'
import { useTranslation } from 'react-i18next'
import { Link, useNavigate, useParams } from 'react-router'
import { BookCover } from '../../components/BookCover'
import { Dialog } from '../../components/Dialog'
import { PdfPreview } from '../../components/PdfPreview'
import { ErrorState, PageLoader } from '../../components/states'
import { StatusStamp } from '../../components/StatusStamp'
import { useToast } from '../../components/toast'
import { Button, FormError, PageHeader, TextAreaField } from '../../components/ui'
import { translateError } from '../../i18n'
import { api, errorCode } from '../../lib/api'
import { useCatalogRefresh, useEditable, useNameOf, useStaffBase, type ReviewedBook } from '../../lib/catalog'
import { formatDate, formatMegabytes, formatNumber } from '../../lib/format'
import { usePageTitle } from '../../lib/hooks'
import { useForm } from '../../lib/useForm'

export function ReviewPage() {
  const { t } = useTranslation()
  const { id = '' } = useParams()
  const book = useEditable<ReviewedBook>(`/manage/books/${id}`)
  usePageTitle(book.data?.title ?? t('nav.pending'))

  if (book.isPending) return <PageLoader />
  if (book.isError) return <ErrorState error={book.error} onRetry={() => book.refetch()} />
  return (
    <>
      <PageHeader title={book.data.title} lead={book.data.authors.map((author) => author.name).join(', ')} />
      <div className="review-layout">
        <section className="panel"><PdfPreview key={book.data.rowVersion} bookId={id} /></section>
        <aside className="review-side">
          <Decision key={book.data.rowVersion} book={book.data} onOutdated={() => void book.refetch()} />
          <Facts book={book.data} />
          <History book={book.data} />
        </aside>
      </div>
    </>
  )
}

function Decision({ book, onOutdated }: { book: ReviewedBook; onOutdated: () => void }) {
  const { t } = useTranslation()
  const base = useStaffBase()
  const navigate = useNavigate()
  const toast = useToast()
  const refresh = useCatalogRefresh()
  const [isRejecting, setIsRejecting] = useState(false)

  async function finish(text: string) {
    toast(text)
    await navigate(`${base}/pending`)
    void refresh()
  }

  /** The uploader changed the book meanwhile, so the decision must be made again on the new version. */
  function showNewVersion() {
    setIsRejecting(false)
    toast(t('review.outdated'), 'error')
    onOutdated()
  }

  const approval = useMutation({
    mutationFn: () => api(`/manage/books/${book.id}/approve`, { method: 'POST', body: { rowVersion: book.rowVersion } }),
    onSuccess: () => finish(t('review.approved', { name: book.title })),
    onError: (error) => (errorCode(error) === 'entity.changed' ? showNewVersion() : toast(translateError(errorCode(error)), 'error')),
  })

  if (book.status !== 'Pending') {
    return <section className="panel decision"><StatusStamp book={book} /><p>{t('review.decided')}</p></section>
  }
  return (
    <section className="panel decision">
      <div className="actions">
        <Button pending={approval.isPending} onClick={() => approval.mutate()}>{t('review.approve')}</Button>
        <Button variant="danger" disabled={approval.isPending} onClick={() => setIsRejecting(true)}>{t('review.reject')}</Button>
      </div>
      <Link to={`${base}/books/${book.id}`}>{t('review.editFirst')}</Link>
      {isRejecting && (
        <RejectDialog book={book} onClose={() => setIsRejecting(false)} onOutdated={showNewVersion}
          onDone={() => finish(t('review.rejected', { name: book.title }))} />
      )}
    </section>
  )
}

interface RejectProps { book: ReviewedBook; onClose: () => void; onOutdated: () => void; onDone: () => Promise<void> }

function RejectDialog({ book, onClose, onOutdated, onDone }: RejectProps) {
  const { t } = useTranslation()
  const form = useForm({ reason: '' }, async ({ reason }) => {
    try {
      await api(`/manage/books/${book.id}/reject`, { method: 'POST', body: { reason, rowVersion: book.rowVersion } })
    } catch (error) {
      if (errorCode(error) !== 'entity.changed') throw error
      return onOutdated()
    }
    await onDone()
  })

  return (
    <Dialog title={t('review.rejectTitle')} isLocked={form.pending} onClose={onClose}>
      <form onSubmit={form.onSubmit} noValidate>
        <TextAreaField label={t('review.reason')} hint={t('review.reasonHint')} rows={5} maxLength={1000} {...form.field('reason')} />
        <FormError code={form.formError} />
        <div className="dialog-actions">
          <Button variant="secondary" disabled={form.pending} onClick={onClose}>{t('common.cancel')}</Button>
          <Button type="submit" variant="danger" pending={form.pending}>{t('review.reject')}</Button>
        </div>
      </form>
    </Dialog>
  )
}

function Facts({ book }: { book: ReviewedBook }) {
  const { t, i18n } = useTranslation()
  const nameOf = useNameOf()
  const newAuthors = book.authors.filter((author) => author.isApproved === false).map((author) => author.name)
  return (
    <section className="panel review-facts">
      <BookCover coverKey={book.coverKey} />
      <p className="prose">{book.description}</p>
      <dl>
        <Fact label={t('books.category')}>{nameOf(book.category)}</Fact>
        <Fact label={t('books.language')}>{t(`bookLanguage.${book.languageCode}`)}</Fact>
        {book.publishedYear && <Fact label={t('book.published')}>{book.publishedYear}</Fact>}
        <Fact label={t('book.pages')}>{formatNumber(book.pageCount, i18n.language)}</Fact>
        <Fact label={t('book.size')}>{`PDF, ${formatMegabytes(book.pdfSizeBytes, i18n.language)}`}</Fact>
        {newAuthors.length > 0 && <Fact label={t('review.newAuthors')}>{newAuthors.join(', ')}</Fact>}
        <Fact label={t('book.uploadedBy')}>{book.uploadedBy}</Fact>
        <Fact label={t('review.rightsConfirmed')}>{formatDate(book.rightsConfirmedUtc, i18n.language)}</Fact>
      </dl>
    </section>
  )
}

const Fact = ({ label, children }: { label: string; children: ReactNode }) => <div><dt>{label}</dt><dd>{children}</dd></div>

function History({ book }: { book: ReviewedBook }) {
  const { t, i18n } = useTranslation()
  if (book.history.length === 0) return null
  return (
    <section className="panel">
      <h2>{t('review.history')}</h2>
      <ol className="history">
        {book.history.map((entry) => (
          <li key={entry.createdUtc}>
            <strong>{t(`moderation.${entry.action}`)}</strong>
            <span>{entry.actor}, {formatDate(entry.createdUtc, i18n.language)}</span>
            {entry.reason && <p>{entry.reason}</p>}
          </li>
        ))}
      </ol>
    </section>
  )
}
