import { useTranslation } from 'react-i18next'
import { Link } from 'react-router'
import { useCatalog, type BookListItem } from '../lib/catalog'
import { BookShelf } from './BookShelf'

interface RecommendedBooks { knowsReader: boolean; books: BookListItem[] }

const INTERESTS = '/profile#interests'

/** Books chosen for the reader, or an invitation to choose interests while nothing is known about them. */
export function ForYou() {
  const { t } = useTranslation()
  const { data } = useCatalog<RecommendedBooks>('/me/recommendations')
  if (!data || (data.knowsReader && data.books.length === 0)) return null

  return (
    <section className="shelf-section short-shelf">
      <div className="section-head">
        <h2>{t('forYou.title')}</h2>
        {data.knowsReader && <Link to={INTERESTS}>{t('forYou.change')}</Link>}
      </div>
      {data.knowsReader ? <BookShelf books={data.books} /> : (
        <div className="panel invitation">
          <p>{t('forYou.invitation')}</p>
          <Link to={INTERESTS} className="button button-primary">{t('forYou.choose')}</Link>
        </div>
      )}
    </section>
  )
}
