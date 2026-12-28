import { ChevronLeft, ChevronRight } from 'lucide-react'
import { useTranslation } from 'react-i18next'
import { Button } from './ui'

interface Props { page: number; totalPages: number; onChange: (page: number) => void }

export function Pagination({ page, totalPages, onChange }: Props) {
  const { t } = useTranslation()
  if (totalPages <= 1) return null

  function open(next: number) {
    onChange(next)
    window.scrollTo(0, 0)
  }

  return (
    <nav className="pagination" aria-label={t('common.page', { page, total: totalPages })}>
      <Button variant="secondary" disabled={page <= 1} onClick={() => open(page - 1)}>
        <ChevronLeft size={18} aria-hidden />{t('common.previous')}
      </Button>
      <span>{t('common.page', { page, total: totalPages })}</span>
      <Button variant="secondary" disabled={page >= totalPages} onClick={() => open(page + 1)}>
        {t('common.next')}<ChevronRight size={18} aria-hidden />
      </Button>
    </nav>
  )
}
