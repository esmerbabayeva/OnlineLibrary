import { useTranslation } from 'react-i18next'
import { Dialog } from './Dialog'
import { PdfPreview } from './PdfPreview'
import { Button } from './ui'

export function PdfDialog({ book, onClose }: { book: { id: string; title: string }; onClose: () => void }) {
  const { t } = useTranslation()
  return (
    <Dialog title={book.title} isLocked={false} onClose={onClose}>
      <PdfPreview bookId={book.id} />
      <div className="dialog-actions"><Button variant="secondary" onClick={onClose}>{t('common.close')}</Button></div>
    </Dialog>
  )
}
