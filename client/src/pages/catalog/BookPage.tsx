import type { ReactNode } from 'react'
import { useTranslation } from 'react-i18next'
import { Link, useParams } from 'react-router'
import { useAuth } from '../../auth/AuthContext'
import { BookCover } from '../../components/BookCover'
import { EmptyState, ErrorState, PageLoader } from '../../components/states'
import { ApiError } from '../../lib/api'
import { useCatalog, useNameOf, type BookDetails } from '../../lib/catalog'
import { formatDate, formatMegabytes, formatNumber } from '../../lib/format'
import { usePageTitle } from '../../lib/hooks'

export function BookPage() {
  const { t } = useTranslation()
  const { slug = '' } = useParams()
  const book = useCatalog<BookDetails>(`/books/${encodeURIComponent(slug)}`)
  usePageTitle(book.data?.title ?? t('books.title'))

  if (book.isPending) return <PageLoader />
  if (book.isError) {
    if (!(book.error instanceof ApiError && book.error.status === 404)) return <ErrorState error={book.error} onRetry={() => book.refetch()} />
    return (
      <EmptyState title={t('book.notFoundTitle')} text={t('book.notFoundText')}>
        <Link to="/books" className="button button-primary">{t('home.browse')}</Link>
      </EmptyState>
    )
  }
  return <BookView book={book.data} />
}

function BookView({ book }: { book: BookDetails }) {
  const { t, i18n } = useTranslation()
  const { user } = useAuth()
  const nameOf = useNameOf()
  const isStaff = user && user.role !== 'User'

  return (
    <article className="book-detail">
      <div className="book-detail-stand"><BookCover coverKey={book.coverKey} /></div>
      <div className="book-detail-text">
        <h1 lang={book.languageCode}>{book.title}</h1>
        <p className="book-authors">
          {book.authors.map((author, index) => (
            <span key={author.id}>{index > 0 && ', '}<Link to={`/authors/${author.slug}`}>{author.name}</Link></span>
          ))}
        </p>
        <p className="prose" lang={book.languageCode}>{book.description}</p>
        <dl className="facts">
          <Fact label={t('books.category')}><Link to={`/categories/${book.category.slug}`}>{nameOf(book.category)}</Link></Fact>
          <Fact label={t('books.language')}>{t(`bookLanguage.${book.languageCode}`)}</Fact>
          {book.publishedYear && <Fact label={t('book.published')}>{book.publishedYear}</Fact>}
          <Fact label={t('book.pages')}>{formatNumber(book.pageCount, i18n.language)}</Fact>
          <Fact label={t('book.size')}>{`PDF, ${formatMegabytes(book.pdfSizeBytes, i18n.language)}`}</Fact>
          <Fact label={t('book.downloads')}>{formatNumber(book.downloadCount, i18n.language)}</Fact>
          <Fact label={t('book.uploadedBy')}>{book.uploadedBy}</Fact>
          <Fact label={t('book.added')}>{formatDate(book.approvedUtc, i18n.language)}</Fact>
        </dl>
        {isStaff && (
          <Link to={`${user.role === 'Admin' ? '/admin' : '/manager'}/books/${book.id}`} className="button button-secondary">{t('common.edit')}</Link>
        )}
      </div>
    </article>
  )
}

function Fact({ label, children }: { label: string; children: ReactNode }) {
  return <div><dt>{label}</dt><dd>{children}</dd></div>
}
