import type { ParseKeys } from 'i18next'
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

/** Holds the address of a section until its stage is built. */
export function ComingSoonPage({ section }: { section: ParseKeys }) {
  const { t } = useTranslation()
  const name = t(section)
  usePageTitle(String(name))
  return <EmptyState title={t('soon.title')} text={t('soon.text', { section: name })} />
}
