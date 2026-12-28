import { useTranslation } from 'react-i18next'
import { api } from '../lib/api'
import { useCatalogRefresh } from '../lib/catalog'
import { ReasonDialog } from './ReasonDialog'
import { useToast } from './toast'

export function HideBookDialog({ book, onClose }: { book: { id: string; title: string }; onClose: () => void }) {
  const { t } = useTranslation()
  const toast = useToast()
  const refresh = useCatalogRefresh()

  async function hide(reason: string) {
    await api(`/manage/books/${book.id}/hide`, { method: 'POST', body: { reason } })
    await refresh()
    toast(t('visibility.hidden', { name: book.title }))
  }

  return (
    <ReasonDialog danger title={t('visibility.hideTitle')} label={t('review.reason')} hint={t('visibility.reasonHint')} action={t('visibility.hide')}
      maxLength={500} onSubmit={hide} onClose={onClose} />
  )
}
