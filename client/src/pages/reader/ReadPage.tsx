import { motion } from 'framer-motion'
import { useCallback, useEffect, useRef, useState, type CSSProperties } from 'react'
import { flushSync } from 'react-dom'
import { useTranslation } from 'react-i18next'
import { Link, useParams } from 'react-router'
import { BookMissing } from '../../components/BookMissing'
import { PageCanvas } from '../../components/PdfPages'
import { ErrorState, PageLoader } from '../../components/states'
import { Button } from '../../components/ui'
import { useCatalog, type BookDetails } from '../../lib/catalog'
import { useMediaQuery, usePageTitle } from '../../lib/hooks'
import type { Pdf } from '../../lib/pdf'
import { useReaderBook } from '../../lib/reader'
import { startPage, useBookmarkToggle, useMarks, useSavedPage, useShelfChange } from '../../lib/reading'
import { useStoredPdf } from '../../lib/useStoredPdf'
import { MarksPanel } from './MarksPanel'
import { BackLink, ReaderBar } from './ReaderBar'
import { nextZoom, useReaderKeys } from './useReaderKeys'

export function ReadPage() {
  const { t } = useTranslation()
  const { slug = '' } = useParams()
  const book = useCatalog<BookDetails>(`/books/${encodeURIComponent(slug)}`)
  usePageTitle(book.data?.title ?? t('book.read'))

  if (book.isPending) return <PageLoader />
  if (book.isError) return <main className="standalone"><BookMissing error={book.error} onRetry={() => book.refetch()} /></main>
  return <OpenBook key={book.data.id} book={book.data} />
}

/** Waits for the saved page as well, otherwise an old one could be written over it. */
function OpenBook({ book }: { book: BookDetails }) {
  const mine = useReaderBook(book.id, 'always')
  const { pdf, error, retry } = useStoredPdf(book.id)
  if (pdf && mine.data && mine.isFetchedAfterMount) {
    return <Reader book={book} pdf={pdf} start={startPage(mine.data.reading, pdf.numPages)} />
  }

  function onRetry() {
    if (error) retry()
    if (mine.isError) void mine.refetch()
  }

  return (
    <div className="reader">
      <header className="reader-bar"><BackLink book={book} /></header>
      <main className="reader-desk">
        {error || mine.isError ? <ErrorState error={error ?? mine.error} onRetry={onRetry} /> : <PageLoader />}
      </main>
    </div>
  )
}

function Reader({ book, pdf, start: firstPage }: { book: BookDetails; pdf: Pdf; start: number }) {
  const [start] = useState(firstPage)
  const [page, setPage] = useState(start)
  const [zoom, setZoom] = useState(1)
  const [isPanelOpen, setIsPanelOpen] = useState(false)
  const isNarrow = useMediaQuery('(max-width: 760px)')
  const desk = useRef<HTMLElement>(null)
  const marks = useMarks(book.id)
  const bookmark = useBookmarkToggle(book.id, page)
  const isMarked = marks.data?.bookmarks.includes(page) ?? false
  const total = pdf.numPages
  useSavedPage(book.id, page, start)

  /** Keeps the middle of the view in its place. */
  const changeZoom = useCallback((direction: -1 | 0 | 1) => {
    const view = desk.current
    if (!view) return
    const x = (view.scrollLeft + view.clientWidth / 2) / view.scrollWidth
    const y = (view.scrollTop + view.clientHeight / 2) / view.scrollHeight
    flushSync(() => setZoom((current) => nextZoom(current, direction)))
    view.scrollTo(x * view.scrollWidth - view.clientWidth / 2, y * view.scrollHeight - view.clientHeight / 2)
  }, [])
  useReaderKeys({ page, total, desk, onOpen: setPage, onZoom: changeZoom })

  useEffect(() => {
    desk.current?.scrollTo(0, 0)
  }, [page])

  useEffect(() => {
    desk.current?.focus({ preventScroll: true })
  }, [])

  function openMark(number: number) {
    setPage(number)
    if (isNarrow) setIsPanelOpen(false)
  }

  return (
    <div className="reader">
      <ReaderBar book={book} page={page} total={total} zoom={zoom} isMarked={isMarked} isPanelOpen={isPanelOpen}
        noteCount={marks.data?.notes.filter((note) => note.page === page).length ?? 0} onOpen={setPage} onZoom={changeZoom}
        onMark={() => bookmark.mutate(!isMarked)} onPanel={() => setIsPanelOpen(!isPanelOpen)} />
      <div className="reader-body">
        <main className="reader-desk" ref={desk} tabIndex={0} aria-label={book.title}>
          <div className="reader-sheet" style={{ '--zoom': zoom } as CSSProperties}>
            <PageCanvas key={page} pdf={pdf} number={page} />
            {isMarked && <motion.span className="ribbon" aria-hidden initial={{ scaleY: 0 }} animate={{ scaleY: 1 }} transition={{ type: 'spring', stiffness: 320, damping: 20 }} />}
          </div>
          {page === total && <LastPage book={book} />}
        </main>
        {isPanelOpen && <MarksPanel bookId={book.id} page={page} marks={marks} onOpen={openMark} onClose={() => setIsPanelOpen(false)} />}
      </div>
    </div>
  )
}

function LastPage({ book }: { book: BookDetails }) {
  const { t } = useTranslation()
  const mine = useReaderBook(book.id).data
  const move = useShelfChange(book)
  if (mine?.reading?.shelf !== 'Finished') {
    return (
      <section className="reader-end">
        <p>{t('reader.lastPage')}</p>
        <Button pending={move.isPending} onClick={() => move.mutate('Finished')}>{t('reader.finish')}</Button>
      </section>
    )
  }
  return (
    <section className="reader-end">
      <p>{t('reader.finished')}</p>
      {!mine.review && <Link to={`/books/${book.slug}#reviews-title`} className="button button-secondary">{t('reader.writeReview')}</Link>}
    </section>
  )
}
