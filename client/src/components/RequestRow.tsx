import type { ReactNode } from 'react'
import { useTranslation } from 'react-i18next'
import { Link } from 'react-router'
import type { BookRequest, RequestStatus } from '../lib/community'
import { formatDate } from '../lib/format'
import { BookCover } from './BookCover'

const STAMPS: Record<RequestStatus, string> = { Open: 'stamp-wait', Fulfilled: 'stamp-good', Declined: 'stamp-bad' }

/** One request with its answer, for the reader and for the staff. */
export function RequestRow({ request, children }: { request: BookRequest; children?: ReactNode }) {
  const { t, i18n } = useTranslation()
  const { title, authorName, note, status, requester, createdUtc } = request
  const date = formatDate(createdUtc, i18n.language)
  return (
    <li className="request-row">
      <span className={`stamp ${STAMPS[status]}`}>{t(`requestStatus.${status}`)}</span>
      <h2>{title}</h2>
      {authorName && <p>{authorName}</p>}
      {note && <p className="prose">{note}</p>}
      <p className="field-hint">{requester ? t('review.sentBy', { name: requester, date }) : date}</p>
      {status !== 'Open' && <Answer request={request} />}
      {children}
    </li>
  )
}

function Answer({ request: { status, book, reason, answeredBy, answeredUtc } }: { request: BookRequest }) {
  const { t, i18n } = useTranslation()
  return (
    <div className="report-outcome">
      {answeredBy && answeredUtc && <p>{t('requests.answeredBy', { name: answeredBy, date: formatDate(answeredUtc, i18n.language) })}</p>}
      {reason && <p className="prose">{t('notifications.reason', { reason })}</p>}
      {book && <Link to={`/books/${book.slug}`} className="request-book"><BookCover coverKey={book.coverKey} /><strong>{book.title}</strong></Link>}
      {status === 'Fulfilled' && !book && <p>{t('requests.bookGone')}</p>}
    </div>
  )
}
