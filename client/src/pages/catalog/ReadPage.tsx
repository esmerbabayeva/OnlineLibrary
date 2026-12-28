import { ArrowLeft } from 'lucide-react'
import { useEffect, useState } from 'react'
import { useTranslation } from 'react-i18next'
import { Link, useParams } from 'react-router'
import { BookMissing } from '../../components/BookMissing'
import { PageCanvas, PageControls } from '../../components/PdfPages'
import { ErrorState, PageLoader } from '../../components/states'
import { useCatalog, type BookDetails } from '../../lib/catalog'
import { usePageTitle } from '../../lib/hooks'
import type { Pdf } from '../../lib/pdf'
import { useStoredPdf } from '../../lib/useStoredPdf'

export function ReadPage() {
  const { t } = useTranslation()
  const { slug = '' } = useParams()
  const book = useCatalog<BookDetails>(`/books/${encodeURIComponent(slug)}`)
  usePageTitle(book.data?.title ?? t('book.read'))

  if (book.isPending) return <PageLoader />
  if (book.isError) return <main className="standalone"><BookMissing error={book.error} onRetry={() => book.refetch()} /></main>
  return <Reader book={book.data} />
}

function Reader({ book }: { book: BookDetails }) {
  const { pdf, error, retry } = useStoredPdf(book.id)
  const [page, setPage] = useState(1)
  const total = pdf?.numPages ?? 0
  usePageKeys(page, total, setPage)

  useEffect(() => {
    window.scrollTo(0, 0)
  }, [page])

  return (
    <div className="reader">
      <header className="reader-bar">
        <BackLink book={book} />
        {pdf && <PageControls page={page} total={total} onOpen={setPage} />}
        <span className="reader-progress" style={{ width: `${total && (page / total) * 100}%` }} aria-hidden />
      </header>
      <main className="reader-desk">
        {error ? <ErrorState error={error} onRetry={retry} /> : pdf ? <Sheet pdf={pdf} page={page} /> : <PageLoader />}
      </main>
    </div>
  )
}

function BackLink({ book }: { book: BookDetails }) {
  const { t } = useTranslation()
  return (
    <div className="reader-title">
      <Link to={`/books/${book.slug}`} className="icon-button" aria-label={t('book.backToBook')} title={t('book.backToBook')}>
        <ArrowLeft size={20} aria-hidden />
      </Link>
      <h1 lang={book.languageCode}>{book.title}</h1>
    </div>
  )
}

const Sheet = ({ pdf, page }: { pdf: Pdf; page: number }) => <div className="reader-sheet"><PageCanvas key={page} pdf={pdf} number={page} /></div>

/** Arrow keys turn pages unless the reader is typing a page number. */
function usePageKeys(page: number, total: number, onOpen: (page: number) => void) {
  useEffect(() => {
    function onKeyDown(event: KeyboardEvent) {
      if (event.target instanceof HTMLInputElement || event.ctrlKey || event.altKey || event.metaKey) return
      const next = event.key === 'ArrowRight' ? page + 1 : event.key === 'ArrowLeft' ? page - 1 : 0
      if (next >= 1 && next <= total) onOpen(next)
    }
    document.addEventListener('keydown', onKeyDown)
    return () => document.removeEventListener('keydown', onKeyDown)
  }, [page, total, onOpen])
}
