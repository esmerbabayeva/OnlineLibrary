import { useTranslation } from 'react-i18next'
import { Dialog } from './Dialog'
import { Button } from './ui'

interface Props {
  title: string
  text: string
  action: string
  danger?: boolean
  pending: boolean
  onConfirm: () => void
  onClose: () => void
}

export function ConfirmDialog({ title, text, action, danger, pending, onConfirm, onClose }: Props) {
  const { t } = useTranslation()
  return (
    <Dialog title={title} isLocked={pending} onClose={onClose}>
      <p>{text}</p>
      <div className="dialog-actions">
        <Button variant="secondary" onClick={onClose} disabled={pending}>{t('common.cancel')}</Button>
        <Button variant={danger ? 'danger' : 'primary'} onClick={onConfirm} pending={pending}>{action}</Button>
      </div>
    </Dialog>
  )
}
