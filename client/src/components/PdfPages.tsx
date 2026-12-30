import { ChevronLeft, ChevronRight } from 'lucide-react'
import { useEffect, useRef, useState } from 'react'
import { useTranslation } from 'react-i18next'
import { drawPage, type Pdf } from '../lib/pdf'

interface ControlsProps { page: number; total: number; onOpen: (page: number) => void }

export function PageControls({ page, total, onOpen }: ControlsProps) {
  const { t } = useTranslation()
  return (
    <div className="pdf-toolbar">
      <button type="button" className="icon-button" aria-label={t('pdf.previous')} disabled={page === 1} onClick={() => onOpen(page - 1)}>
        <ChevronLeft size={20} aria-hidden />
      </button>
      <PageInput key={page} page={page} total={total} onOpen={onOpen} />
      <button type="button" className="icon-button" aria-label={t('pdf.next')} disabled={page === total} onClick={() => onOpen(page + 1)}>
        <ChevronRight size={20} aria-hidden />
      </button>
    </div>
  )
}

function PageInput({ page, total, onOpen }: ControlsProps) {
  const { t } = useTranslation()
  const [draft, setDraft] = useState(String(page))

  function apply() {
    const next = Math.min(total, Math.max(1, Number(draft) || page))
    setDraft(String(next))
    if (next !== page) onOpen(next)
  }

  return (
    <label>
      <span>{t('pdf.page')}</span>
      <input inputMode="numeric" value={draft} onChange={(event) => setDraft(event.target.value.replace(/\D/g, '').slice(0, 5))}
        onBlur={apply} onKeyDown={(event) => event.key === 'Enter' && apply()} />
      / {total}
    </label>
  )
}

/** Sharp enough for the largest zoom without filling the memory of a phone. */
const MAX_DRAWN_WIDTH = 3600

/** Fills the width it is given and is drawn again when that width changes. */
export function PageCanvas({ pdf, number }: { pdf: Pdf; number: number }) {
  const { t } = useTranslation()
  const canvas = useRef<HTMLCanvasElement>(null)
  const [width, setWidth] = useState(0)
  const [hasFailed, setHasFailed] = useState(false)

  useEffect(() => {
    if (!canvas.current) return
    const observer = new ResizeObserver(([entry]) => setWidth(Math.round(entry.contentRect.width)))
    observer.observe(canvas.current)
    return () => observer.disconnect()
  }, [])

  useEffect(() => {
    if (width === 0) return
    let isCurrent = true
    let stop = () => {}

    async function draw() {
      const page = await pdf.getPage(number)
      if (!isCurrent) return
      // Drawn aside first, so the page does not turn white while its size changes.
      const sheet = document.createElement('canvas')
      const drawing = drawPage(page, sheet, Math.min(MAX_DRAWN_WIDTH, width * Math.min(devicePixelRatio, 2)))
      stop = () => drawing.cancel()
      await drawing.promise
      if (!isCurrent || !canvas.current) return
      canvas.current.width = sheet.width
      canvas.current.height = sheet.height
      canvas.current.getContext('2d')?.drawImage(sheet, 0, 0)
    }

    draw().catch(() => isCurrent && setHasFailed(true))
    return () => {
      isCurrent = false
      stop()
    }
  }, [pdf, number, width])

  if (hasFailed) return <p className="form-error" role="alert">{t('pdf.pageFailed')}</p>
  return <canvas ref={canvas} role="img" aria-label={t('common.page', { page: number, total: pdf.numPages })} />
}
