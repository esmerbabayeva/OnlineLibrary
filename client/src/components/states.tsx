import type { ReactNode } from 'react'
import { useTranslation } from 'react-i18next'
import { translateError } from '../i18n'
import { errorCode } from '../lib/api'
import { Shelf } from './Shelf'
import { Button } from './ui'

export function PageLoader() {
  const { t } = useTranslation()
  return (
    <div className="page-loader" role="status">
      <span className="loader-books" aria-hidden><i /><i /><i /></span>
      <span className="visually-hidden">{t('common.loading')}</span>
    </div>
  )
}

export function EmptyState({ title, text, children }: { title: string; text: string; children?: ReactNode }) {
  return (
    <section className="state">
      <Shelf size="small" />
      <h2>{title}</h2>
      <p>{text}</p>
      {children}
    </section>
  )
}

export function ErrorState({ error, onRetry }: { error: unknown; onRetry: () => void }) {
  const { t } = useTranslation()
  return (
    <section className="state" role="alert">
      <h2>{t('errors.title')}</h2>
      <p>{translateError(errorCode(error))}</p>
      <Button variant="secondary" onClick={onRetry}>{t('common.retry')}</Button>
    </section>
  )
}

export function SkeletonRows({ count }: { count: number }) {
  const { t } = useTranslation()
  return (
    <div className="skeleton-rows" role="status">
      <span className="visually-hidden">{t('common.loading')}</span>
      {Array.from({ length: count }, (_, index) => <div key={index} className="skeleton" />)}
    </div>
  )
}
