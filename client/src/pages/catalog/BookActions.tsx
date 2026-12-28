import { motion } from 'framer-motion'
import { BookOpenText, Download, Flag, Heart } from 'lucide-react'
import { useState } from 'react'
import { useTranslation } from 'react-i18next'
import { Link } from 'react-router'
import { Button } from '../../components/ui'
import type { BookDetails } from '../../lib/catalog'
import { useBookDownload, useFavoriteToggle, useReaderBook, useSignedIn } from '../../lib/reader'
import { ReportDialog } from './ReportDialog'

export function BookActions({ book }: { book: BookDetails }) {
  const { t } = useTranslation()
  const signedIn = useSignedIn()
  const download = useBookDownload(book)
  const favorite = useFavoriteToggle(book.id)
  const isFavorite = useReaderBook(book.id).data?.isFavorite ?? false
  const [isReporting, setIsReporting] = useState(false)

  return (
    <div className="actions book-actions">
      <Link to={`/books/${book.slug}/read`} className="button button-primary"><BookOpenText size={20} aria-hidden />{t('book.read')}</Link>
      <Button variant="secondary" pending={download.isPending} onClick={signedIn(download.mutate)}>
        {!download.isPending && <Download size={18} aria-hidden />}{t('book.download')}
      </Button>
      <button type="button" className="icon-button favorite-button" aria-pressed={isFavorite} title={t(isFavorite ? 'book.unfavorite' : 'book.favorite')}
        aria-label={t('book.favorite')} onClick={signedIn(() => favorite.mutate(!isFavorite))}>
        <motion.span key={String(isFavorite)} initial={{ scale: 0.6 }} animate={{ scale: 1 }} transition={{ type: 'spring', stiffness: 500, damping: 16 }}>
          <Heart size={22} aria-hidden />
        </motion.span>
      </button>
      <Button variant="quiet" onClick={signedIn(() => setIsReporting(true))}><Flag size={18} aria-hidden />{t('book.report')}</Button>
      {isReporting && <ReportDialog book={book} onClose={() => setIsReporting(false)} />}
    </div>
  )
}
