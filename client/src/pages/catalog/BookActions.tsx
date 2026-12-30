import { motion } from 'framer-motion'
import { BookOpenText, Download, Flag, Heart, Library, ListPlus } from 'lucide-react'
import { useState } from 'react'
import { useTranslation } from 'react-i18next'
import { Link } from 'react-router'
import { useAuth } from '../../auth/AuthContext'
import { ReadingProgress } from '../../components/ReadingProgress'
import { ShelfSelect } from '../../components/ShelfSelect'
import { Button } from '../../components/ui'
import type { BookDetails } from '../../lib/catalog'
import { useBookDownload, useFavoriteToggle, useReaderBook, useSignedIn } from '../../lib/reader'
import { CollectDialog } from './CollectDialog'
import { ReportDialog } from './ReportDialog'

export function BookActions({ book }: { book: BookDetails }) {
  const { t } = useTranslation()
  const signedIn = useSignedIn()
  const download = useBookDownload(book)
  const favorite = useFavoriteToggle(book.id)
  const { user } = useAuth()
  const mine = useReaderBook(book.id).data
  const isFavorite = mine?.isFavorite ?? false
  const { shelf = null, lastPage = null } = mine?.reading ?? {}
  const [open, setOpen] = useState<'collect' | 'report' | null>(null)

  return (
    <div className="actions book-actions">
      <Link to={`/books/${book.slug}/read`} className="button button-primary">
        <BookOpenText size={20} aria-hidden />{t(shelf === 'Finished' ? 'book.readAgain' : lastPage ? 'book.continue' : 'book.read')}
      </Link>
      <Button variant="secondary" pending={download.isPending} onClick={signedIn(download.mutate)}>
        {!download.isPending && <Download size={18} aria-hidden />}{t('book.download')}
      </Button>
      <button type="button" className="icon-button favorite-button" aria-pressed={isFavorite} title={t(isFavorite ? 'book.unfavorite' : 'book.favorite')}
        aria-label={t('book.favorite')} onClick={signedIn(() => favorite.mutate(!isFavorite))}>
        <motion.span key={String(isFavorite)} initial={{ scale: 0.6 }} animate={{ scale: 1 }} transition={{ type: 'spring', stiffness: 500, damping: 16 }}>
          <Heart size={22} aria-hidden />
        </motion.span>
      </button>
      {user ? <ShelfSelect book={book} shelf={shelf} />
        : <Button variant="secondary" onClick={signedIn(() => {})}><ListPlus size={18} aria-hidden />{t('reading.add')}</Button>}
      <Button variant="quiet" onClick={signedIn(() => setOpen('collect'))}><Library size={18} aria-hidden />{t('book.collect')}</Button>
      <Button variant="quiet" onClick={signedIn(() => setOpen('report'))}><Flag size={18} aria-hidden />{t('book.report')}</Button>
      {shelf === 'Reading' && lastPage && <ReadingProgress page={lastPage} total={book.pageCount} />}
      {open === 'collect' && <CollectDialog book={book} onClose={() => setOpen(null)} />}
      {open === 'report' && <ReportDialog book={book} onClose={() => setOpen(null)} />}
    </div>
  )
}
