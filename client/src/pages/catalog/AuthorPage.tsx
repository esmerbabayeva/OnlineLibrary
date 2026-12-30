import { useTranslation } from 'react-i18next'
import { Link, useParams } from 'react-router'
import { BookShelf, BookShelfSkeleton } from '../../components/BookShelf'
import { Pagination } from '../../components/Pagination'
import { Portrait } from '../../components/Portrait'
import { EmptyState, ErrorState, PageLoader } from '../../components/states'
import { ApiError } from '../../lib/api'
import { useCatalog, useCatalogPage, type Author, type BookListItem } from '../../lib/catalog'
import { countryName } from '../../lib/countries'
import { formatPartialDate, formatRange } from '../../lib/format'
import { usePageTitle } from '../../lib/hooks'
import { useListParams } from '../../lib/useListParams'
import { FollowButton } from './FollowButton'

export function AuthorPage() {
  const { t } = useTranslation()
  const { slug = '' } = useParams()
  const author = useCatalog<Author>(`/authors/${encodeURIComponent(slug)}`)
  usePageTitle(author.data?.fullName ?? t('authors.title'))

  if (author.isPending) return <PageLoader />
  if (author.isError) {
    if (!(author.error instanceof ApiError && author.error.status === 404)) return <ErrorState error={author.error} onRetry={() => author.refetch()} />
    return (
      <EmptyState title={t('authors.notFoundTitle')} text={t('authors.notFoundText')}>
        <Link to="/authors" className="button button-primary">{t('authors.all')}</Link>
      </EmptyState>
    )
  }
  return <AuthorView author={author.data} />
}

function AuthorView({ author }: { author: Author }) {
  const { t, i18n } = useTranslation()
  const { language } = i18n

  const life = formatRange(
    formatPartialDate({ year: author.birthYear, month: author.birthMonth, day: author.birthDay }, language),
    formatPartialDate({ year: author.deathYear, month: author.deathMonth, day: author.deathDay }, language),
  )
  const details = [life, author.countryCode && countryName(author.countryCode, language)].filter(Boolean)
  const own = language === 'en' ? author.bioEn : author.bioAz
  const bio = own ?? author.bioAz ?? author.bioEn

  return (
    <>
      <header className="author-header">
        <Portrait author={author} size={180} />
        <div>
          <h1>{author.fullName}</h1>
          {details.length > 0 && <p className="lead">{details.join(', ')}</p>}
          <p className="prose">{bio ?? t('authors.noBio')}</p>
          <FollowButton author={author} />
        </div>
      </header>
      <AuthorBooks slug={author.slug} />
    </>
  )
}

function AuthorBooks({ slug }: { slug: string }) {
  const { t } = useTranslation()
  const list = useListParams()
  const page = list.get('page') || '1'
  const books = useCatalogPage<BookListItem>(`/books?${new URLSearchParams({ author: slug, page })}`)

  return (
    <section className="shelf-section">
      <div className="section-head"><h2>{t('authors.books')}</h2></div>
      {books.isPending ? <BookShelfSkeleton count={4} />
        : books.isError ? <ErrorState error={books.error} onRetry={() => books.refetch()} />
          : books.data.items.length === 0 ? <p className="field-hint">{t('authors.noBooks')}</p>
            : (
              <>
                <BookShelf books={books.data.items} isStale={books.isPlaceholderData} />
                <Pagination page={books.data.page} totalPages={books.data.totalPages} onChange={(next) => list.change({ page: String(next) })} />
              </>
            )}
    </section>
  )
}
