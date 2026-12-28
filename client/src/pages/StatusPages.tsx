import { useTranslation } from 'react-i18next'
import { Link } from 'react-router'
import { EmptyState } from '../components/states'
import { Button } from '../components/ui'
import { usePageTitle } from '../lib/hooks'

export function NotFoundPage() {
  const { t } = useTranslation()
  usePageTitle(t('notFound.title'))
  return (
    <EmptyState title={t('notFound.title')} text={t('notFound.text')}>
      <Link to="/" className="button button-primary">{t('notFound.action')}</Link>
    </EmptyState>
  )
}

export function ForbiddenPage() {
  const { t } = useTranslation()
  usePageTitle(t('forbidden.title'))
  return (
    <EmptyState title={t('forbidden.title')} text={t('forbidden.text')}>
      <Link to="/" className="button button-primary">{t('forbidden.action')}</Link>
    </EmptyState>
  )
}

export function CrashPage() {
  const { t } = useTranslation()
  return (
    <EmptyState title={t('crash.title')} text={t('crash.text')}>
      <Button onClick={() => location.reload()}>{t('crash.action')}</Button>
    </EmptyState>
  )
}
