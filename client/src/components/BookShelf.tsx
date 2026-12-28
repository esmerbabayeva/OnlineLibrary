import { motion } from 'framer-motion'
import { Star } from 'lucide-react'
import { useTranslation } from 'react-i18next'
import { Link } from 'react-router'
import type { BookListItem } from '../lib/catalog'
import { formatRating } from '../lib/format'
import { BookCover } from './BookCover'

/** Books stand on one continuous board and the one under the pointer steps forward. */
export function BookShelf({ books, isStale = false }: { books: BookListItem[]; isStale?: boolean }) {
  const { i18n } = useTranslation()
  return (
    <ul className="bookshelf" data-stale={isStale}>
      {books.map((book, index) => (
        <li key={book.id}>
          <Link to={`/books/${book.slug}`} className="book">
            <span className="book-stand">
              <motion.span className="book-place" initial={{ opacity: 0, y: -14 }} animate={{ opacity: 1, y: 0 }}
                transition={{ delay: Math.min(index, 11) * 0.03, duration: 0.28, ease: 'easeOut' }}>
                <BookCover coverKey={book.coverKey} />
              </motion.span>
            </span>
            <span className="book-caption">
              <strong lang={book.languageCode}>{book.title}</strong>
              <span>{book.authors.map((author) => author.name).join(', ')}</span>
              {book.ratingCount > 0 && <span className="book-rating"><Star size={15} aria-hidden />{formatRating(book.ratingAverage, i18n.language)}</span>}
            </span>
          </Link>
        </li>
      ))}
    </ul>
  )
}

export function BookShelfSkeleton({ count }: { count: number }) {
  const { t } = useTranslation()
  return (
    <div role="status">
      <span className="visually-hidden">{t('common.loading')}</span>
      <ul className="bookshelf" aria-hidden>
        {Array.from({ length: count }, (_, index) => (
          <li key={index}>
            <span className="book-stand"><span className="cover skeleton" /></span>
            <span className="book-caption"><span className="skeleton skeleton-line" /></span>
          </li>
        ))}
      </ul>
    </div>
  )
}
