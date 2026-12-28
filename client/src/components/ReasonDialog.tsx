import { useTranslation } from 'react-i18next'
import { useForm } from '../lib/useForm'
import { Dialog } from './Dialog'
import { Button, FormError, TextAreaField } from './ui'

interface Props {
  title: string
  label: string
  hint: string
  action: string
  maxLength: number
  danger?: boolean
  optional?: boolean
  onSubmit: (reason: string) => Promise<void>
  onClose: () => void
}

/** Asks why before a decision about a book or a report. */
export function ReasonDialog({ title, label, hint, action, maxLength, danger, optional, onSubmit, onClose }: Props) {
  const { t } = useTranslation()
  const form = useForm({ reason: '' }, async ({ reason }) => {
    await onSubmit(reason)
    onClose()
  }, undefined, optional ? ['reason'] : [])

  return (
    <Dialog title={title} isLocked={form.pending} onClose={onClose}>
      <form onSubmit={form.onSubmit} noValidate>
        <TextAreaField label={label} hint={hint} rows={4} maxLength={maxLength} {...form.field('reason')} />
        <FormError code={form.formError} />
        <div className="dialog-actions">
          <Button variant="secondary" disabled={form.pending} onClick={onClose}>{t('common.cancel')}</Button>
          <Button type="submit" variant={danger ? 'danger' : 'primary'} pending={form.pending}>{action}</Button>
        </div>
      </form>
    </Dialog>
  )
}
