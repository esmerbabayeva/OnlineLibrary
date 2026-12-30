import { useTranslation } from 'react-i18next'
import { BookShelf } from '../../components/BookShelf'
import { useCatalog, type BookListItem } from '../../lib/catalog'

/** Silent when nothing is similar enough or the list could not be loaded. */
export function SimilarBooks({ bookId }: { bookId: string }) {
  const { t } = useTranslation()
  const { data: books } = useCatalog<BookListItem[]>(`/books/${bookId}/similar`)
  if (!books?.length) return null
  return (
    <section className="shelf-section short-shelf">
      <div className="section-head"><h2>{t('book.similar')}</h2></div>
      <BookShelf books={books} />
    </section>
  )
}
