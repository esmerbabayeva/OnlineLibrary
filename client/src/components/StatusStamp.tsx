import { useTranslation } from 'react-i18next'
import type { BookStatus } from '../lib/catalog'

const STAMPS: Record<BookStatus, string> = { Pending: 'stamp-wait', Approved: 'stamp-good', Rejected: 'stamp-bad' }

export function StatusStamp({ book }: { book: { status: BookStatus; isHidden?: boolean } }) {
  const { t } = useTranslation()
  if (book.isHidden) return <span className="stamp stamp-bad">{t('bookStatus.hidden')}</span>
  return <span className={`stamp ${STAMPS[book.status]}`}>{t(`bookStatus.${book.status}`)}</span>
}
