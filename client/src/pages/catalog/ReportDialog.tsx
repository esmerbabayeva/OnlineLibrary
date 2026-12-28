import { useTranslation } from 'react-i18next'
import { Dialog } from '../../components/Dialog'
import { useToast } from '../../components/toast'
import { Button, FormError, SelectField, TextAreaField, type Option } from '../../components/ui'
import { api } from '../../lib/api'
import { REPORT_TYPES } from '../../lib/reader'
import { useForm } from '../../lib/useForm'

export function ReportDialog({ book, onClose }: { book: { id: string; title: string }; onClose: () => void }) {
  const { t } = useTranslation()
  const toast = useToast()
  const form = useForm({ type: '', description: '' }, async (body) => {
    await api(`/books/${book.id}/reports`, { method: 'POST', body })
    toast(t('reports.sent'))
    onClose()
  })

  return (
    <Dialog title={t('reports.dialogTitle')} isLocked={form.pending} onClose={onClose}>
      <p>{t('reports.dialogText', { name: book.title })}</p>
      <form onSubmit={form.onSubmit} noValidate>
        <SelectField label={t('reports.type')} {...form.field('type')}
          options={[['', t('common.choose')], ...REPORT_TYPES.map((type): Option => [type, t(`reportType.${type}`)])]} />
        <TextAreaField label={t('reports.description')} hint={t('reports.descriptionHint')} rows={5} maxLength={1000} {...form.field('description')} />
        <FormError code={form.formError} />
        <div className="dialog-actions">
          <Button variant="secondary" disabled={form.pending} onClick={onClose}>{t('common.cancel')}</Button>
          <Button type="submit" pending={form.pending}>{t('reports.send')}</Button>
        </div>
      </form>
    </Dialog>
  )
}
