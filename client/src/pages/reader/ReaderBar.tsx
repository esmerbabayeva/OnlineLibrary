import { ArrowLeft, Bookmark, Maximize, Minimize, NotebookPen, ZoomIn, ZoomOut, type LucideIcon } from 'lucide-react'
import { useEffect, useState } from 'react'
import { useTranslation } from 'react-i18next'
import { Link } from 'react-router'
import { PageControls } from '../../components/PdfPages'
import type { BookDetails } from '../../lib/catalog'
import { MAX_ZOOM, MIN_ZOOM } from './useReaderKeys'

export function BackLink({ book }: { book: BookDetails }) {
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

interface BarProps {
  book: BookDetails
  page: number
  total: number
  zoom: number
  isMarked: boolean
  isPanelOpen: boolean
  noteCount: number
  onOpen: (page: number) => void
  onZoom: (direction: -1 | 0 | 1) => void
  onMark: () => void
  onPanel: () => void
}

export function ReaderBar({ book, page, total, zoom, isMarked, isPanelOpen, noteCount, onOpen, onZoom, onMark, onPanel }: BarProps) {
  const { t } = useTranslation()
  const percent = `${Math.round(zoom * 100)}%`
  return (
    <header className="reader-bar">
      <BackLink book={book} />
      <PageControls page={page} total={total} onOpen={onOpen} />
      <div className="reader-tools" role="group" aria-label={t('reader.tools')}>
        <Tool icon={ZoomOut} label={t('reader.zoomOut')} disabled={zoom === MIN_ZOOM} onClick={() => onZoom(-1)} />
        <button type="button" className="zoom-level" aria-label={t('reader.zoomReset', { percent })} title={t('reader.zoomReset', { percent })}
          onClick={() => onZoom(0)}>{percent}</button>
        <Tool icon={ZoomIn} label={t('reader.zoomIn')} disabled={zoom === MAX_ZOOM} onClick={() => onZoom(1)} />
        <Tool icon={Bookmark} label={t(isMarked ? 'reader.removeBookmark' : 'reader.addBookmark')} isOn={isMarked} onClick={onMark} />
        <Tool icon={NotebookPen} label={t('reader.marks')} count={noteCount} isExpanded={isPanelOpen} onClick={onPanel} />
        {document.fullscreenEnabled && <FullscreenTool />}
      </div>
      <span className="reader-progress" style={{ width: `${(page / total) * 100}%` }} aria-hidden />
    </header>
  )
}

interface ToolProps {
  icon: LucideIcon
  label: string
  isOn?: boolean
  isExpanded?: boolean
  count?: number
  disabled?: boolean
  onClick: () => void
}

function Tool({ icon: Icon, label, isOn = false, isExpanded, count = 0, disabled, onClick }: ToolProps) {
  return (
    <button type="button" className="icon-button" aria-label={label} title={label} data-on={isOn || isExpanded} aria-expanded={isExpanded}
      disabled={disabled} onClick={onClick}>
      <Icon size={20} aria-hidden />
      {count > 0 && <span className="tool-count" aria-hidden>{count}</span>}
    </button>
  )
}

/** The whole document goes full screen, so messages and dialogs stay visible. */
function FullscreenTool() {
  const { t } = useTranslation()
  const [isFull, setIsFull] = useState(() => !!document.fullscreenElement)

  useEffect(() => {
    const update = () => setIsFull(!!document.fullscreenElement)
    document.addEventListener('fullscreenchange', update)
    return () => {
      document.removeEventListener('fullscreenchange', update)
      if (document.fullscreenElement) void document.exitFullscreen()
    }
  }, [])

  const toggle = () => (isFull ? document.exitFullscreen() : document.documentElement.requestFullscreen()).catch(() => {})
  return <Tool icon={isFull ? Minimize : Maximize} label={t(isFull ? 'reader.exitFullscreen' : 'reader.fullscreen')} onClick={() => void toggle()} />
}
