import { useEffect, useRef } from 'react'
import { useTranslation } from 'react-i18next'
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
  const ref = useRef<HTMLDialogElement>(null)

  useEffect(() => {
    const dialog = ref.current
    dialog?.showModal()
    return () => dialog?.close()
  }, [])

  return (
    <dialog ref={ref} className="dialog" aria-labelledby="dialog-title"
      onCancel={(event) => { event.preventDefault(); if (!pending) onClose() }}>
      <h2 id="dialog-title">{title}</h2>
      <p>{text}</p>
      <div className="dialog-actions">
        <Button variant="secondary" onClick={onClose} disabled={pending}>{t('common.cancel')}</Button>
        <Button variant={danger ? 'danger' : 'primary'} onClick={onConfirm} pending={pending}>{action}</Button>
      </div>
    </dialog>
  )
}
