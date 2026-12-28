import { useTranslation } from 'react-i18next'
import { Link } from 'react-router'
import { ApiError } from '../lib/api'
import { EmptyState, ErrorState } from './states'

/** A book that is gone needs another way forward than a failed request. */
export function BookMissing({ error, onRetry }: { error: unknown; onRetry: () => void }) {
  const { t } = useTranslation()
  if (!(error instanceof ApiError && error.status === 404)) return <ErrorState error={error} onRetry={onRetry} />
  return (
    <EmptyState title={t('book.notFoundTitle')} text={t('book.notFoundText')}>
      <Link to="/books" className="button button-primary">{t('home.browse')}</Link>
    </EmptyState>
  )
}
