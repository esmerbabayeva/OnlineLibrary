import { useTranslation } from 'react-i18next'
import { Link } from 'react-router'
import { useCatalogPage } from '../lib/catalog'
import type { ReadingItem } from '../lib/reading'
import { BookCover } from './BookCover'
import { ReadingProgress } from './ReadingProgress'

/** The books the reader is in the middle of. Silent when there are none or they could not be loaded. */
export function ContinueReading() {
  const { t } = useTranslation()
  const books = useCatalogPage<ReadingItem>('/me/reading?shelf=Reading&pageSize=3')
  if (!books.data?.items.length) return null

  return (
    <section className="shelf-section">
      <div className="section-head">
        <h2>{t('home.continue')}</h2>
        <Link to="/reading" aria-label={`${t('home.continue')}: ${t('home.seeAll')}`}>{t('home.seeAll')}</Link>
      </div>
      <ul className="continue-list">
        {books.data.items.map(({ book, lastPage, pageCount }) => (
          <li key={book.id}>
            <Link to={`/books/${book.slug}/read`}>
              <BookCover coverKey={book.coverKey} />
              <span className="continue-text">
                <strong lang={book.languageCode}>{book.title}</strong>
                <span>{book.authors.map((author) => author.name).join(', ')}</span>
                <ReadingProgress page={lastPage ?? 1} total={pageCount} />
              </span>
            </Link>
          </li>
        ))}
      </ul>
    </section>
  )
}
