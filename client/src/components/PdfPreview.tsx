import { ChevronLeft, ChevronRight } from 'lucide-react'
import { useEffect, useRef, useState } from 'react'
import { useTranslation } from 'react-i18next'
import { ApiError, download } from '../lib/api'
import { closePdf, drawPage, openPdf, pdfErrorCode, type Pdf } from '../lib/pdf'
import { ErrorState, PageLoader } from './states'

/** Shows a stored PDF one page at a time. Give it a key that changes with the file. */
export function PdfPreview({ bookId }: { bookId: string }) {
  const [pdf, setPdf] = useState<Pdf | null>(null)
  const [error, setError] = useState<unknown>(null)
  const [attempt, setAttempt] = useState(0)

  useEffect(() => {
    const abort = new AbortController()
    let opened: Pdf | undefined

    async function load() {
      try {
        opened = await openPdf(await download(`/books/${bookId}/pdf`, abort.signal))
        if (abort.signal.aborted) await closePdf(opened)
        else setPdf(opened)
      } catch (cause) {
        if (!abort.signal.aborted) setError(cause instanceof ApiError ? cause : new ApiError(0, pdfErrorCode(cause)))
      }
    }

    void load()
    return () => {
      abort.abort()
      if (opened) void closePdf(opened)
    }
  }, [bookId, attempt])

  function retry() {
    setError(null)
    setAttempt(attempt + 1)
  }

  if (error) return <ErrorState error={error} onRetry={retry} />
  return <div className="pdf-preview">{pdf ? <Pages pdf={pdf} /> : <PageLoader />}</div>
}

function Pages({ pdf }: { pdf: Pdf }) {
  const { t } = useTranslation()
  const [page, setPage] = useState(1)
  const [draft, setDraft] = useState('1')

  function open(next: number) {
    const valid = Math.min(pdf.numPages, Math.max(1, next || page))
    setPage(valid)
    setDraft(String(valid))
  }

  return (
    <>
      <div className="pdf-toolbar">
        <button type="button" className="icon-button" aria-label={t('pdf.previous')} disabled={page === 1} onClick={() => open(page - 1)}>
          <ChevronLeft size={20} aria-hidden />
        </button>
        <label>
          {t('pdf.page')}
          <input inputMode="numeric" value={draft} onChange={(event) => setDraft(event.target.value.replace(/\D/g, '').slice(0, 5))}
            onBlur={() => open(Number(draft))} onKeyDown={(event) => event.key === 'Enter' && open(Number(draft))} />
          / {pdf.numPages}
        </label>
        <button type="button" className="icon-button" aria-label={t('pdf.next')} disabled={page === pdf.numPages} onClick={() => open(page + 1)}>
          <ChevronRight size={20} aria-hidden />
        </button>
      </div>
      <PageCanvas key={page} pdf={pdf} number={page} />
    </>
  )
}

function PageCanvas({ pdf, number }: { pdf: Pdf; number: number }) {
  const { t } = useTranslation()
  const canvas = useRef<HTMLCanvasElement>(null)
  const [hasFailed, setHasFailed] = useState(false)

  useEffect(() => {
    let isCurrent = true
    let stop = () => {}

    async function draw() {
      const page = await pdf.getPage(number)
      if (!isCurrent || !canvas.current) return
      const drawing = drawPage(page, canvas.current, canvas.current.clientWidth * Math.min(devicePixelRatio, 2))
      stop = () => drawing.cancel()
      await drawing.promise
    }

    draw().catch(() => isCurrent && setHasFailed(true))
    return () => {
      isCurrent = false
      stop()
    }
  }, [pdf, number])

  if (hasFailed) return <p className="form-error" role="alert">{t('pdf.pageFailed')}</p>
  return <canvas ref={canvas} role="img" aria-label={t('common.page', { page: number, total: pdf.numPages })} />
}
