import { useEffect, type RefObject } from 'react'

const ZOOMS = [0.5, 0.75, 1, 1.25, 1.5, 2, 2.5, 3]

export const MIN_ZOOM = ZOOMS[0]
export const MAX_ZOOM = ZOOMS[ZOOMS.length - 1]

/** Zero returns to the size that fits the window. */
export function nextZoom(current: number, direction: -1 | 0 | 1): number {
  if (direction === 0) return 1
  return ZOOMS[Math.min(ZOOMS.length - 1, Math.max(0, ZOOMS.indexOf(current) + direction))]
}

interface Keys {
  page: number
  total: number
  desk: RefObject<HTMLElement | null>
  onOpen: (page: number) => void
  onZoom: (direction: -1 | 1) => void
}

/** Arrows turn pages, unless the page is wider than the window and has to be moved sideways. */
export function useReaderKeys({ page, total, desk, onOpen, onZoom }: Keys) {
  useEffect(() => {
    function onKeyDown(event: KeyboardEvent) {
      if (event.ctrlKey || event.altKey || event.metaKey) return
      if (event.target instanceof Element && event.target.closest('input, textarea, dialog')) return
      if (event.key === '+' || event.key === '=') return onZoom(1)
      if (event.key === '-') return onZoom(-1)

      const isWide = desk.current && desk.current.scrollWidth > desk.current.clientWidth
      const next = isWide ? 0 : event.key === 'ArrowRight' ? page + 1 : event.key === 'ArrowLeft' ? page - 1 : 0
      if (next >= 1 && next <= total) onOpen(next)
    }
    document.addEventListener('keydown', onKeyDown)
    return () => document.removeEventListener('keydown', onKeyDown)
  }, [page, total, desk, onOpen, onZoom])
}
