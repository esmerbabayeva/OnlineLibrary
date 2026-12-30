import type { CSSProperties } from 'react'
import { useTranslation } from 'react-i18next'

export function ReadingProgress({ page, total }: { page: number; total: number }) {
  const { t } = useTranslation()
  return (
    <span className="reading-progress">
      <span aria-hidden><i style={{ '--share': Math.min(1, page / total) } as CSSProperties} /></span>
      {t('common.page', { page, total })}
    </span>
  )
}
