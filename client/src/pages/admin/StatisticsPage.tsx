import type { ReactNode } from 'react'
import { useTranslation } from 'react-i18next'
import { Link } from 'react-router'
import { MonthColumns, RankedBars, TableView } from '../../components/charts'
import { ErrorState, PageLoader } from '../../components/states'
import { PageHeader } from '../../components/ui'
import { useCatalog, useNameOf } from '../../lib/catalog'
import { formatMegabytes, formatMonth, formatNumber } from '../../lib/format'
import { usePageTitle } from '../../lib/hooks'
import type { Statistics } from '../../lib/moderation'

export function StatisticsPage() {
  const { t } = useTranslation()
  const statistics = useCatalog<Statistics>('/admin/statistics')
  usePageTitle(t('admin.title'))

  return (
    <>
      <PageHeader title={t('admin.title')} lead={t('admin.lead')} />
      {statistics.isPending ? <PageLoader />
        : statistics.isError ? <ErrorState error={statistics.error} onRetry={() => statistics.refetch()} />
          : (
            <div className="statistics">
              <Totals totals={statistics.data.totals} />
              <Activity months={statistics.data.months} />
              <div className="statistics-pair">
                <Categories categories={statistics.data.categories} />
                <PopularBooks books={statistics.data.popularBooks} />
              </div>
            </div>
          )}
    </>
  )
}

function Totals({ totals }: { totals: Statistics['totals'] }) {
  const { t, i18n } = useTranslation()
  const number = (value: number) => formatNumber(value, i18n.language)
  return (
    <section aria-label={t('statistics.totals')}>
      <dl className="totals">
        <Total label={t('statistics.books')} to="/admin/books">{number(totals.books)}</Total>
        <Total label={t('statistics.users')} to="/admin/users">{number(totals.users)}</Total>
        <Total label={t('statistics.downloads')}>{number(totals.downloads)}</Total>
        <Total label={t('statistics.reviews')} to="/admin/reviews">{number(totals.reviews)}</Total>
        <Total label={t('nav.pending')} to="/admin/pending" isUrgent={totals.pendingBooks > 0}>{number(totals.pendingBooks)}</Total>
        <Total label={t('statistics.openReports')} to="/admin/reports?status=Open" isUrgent={totals.openReports > 0}>{number(totals.openReports)}</Total>
      </dl>
      <dl className="totals totals-small">
        <Total label={t('statistics.authors')}>{number(totals.authors)}</Total>
        <Total label={t('statistics.favorites')}>{number(totals.favorites)}</Total>
        <Total label={t('statistics.hiddenBooks')} to="/admin/books?isHidden=true">{number(totals.hiddenBooks)}</Total>
        <Total label={t('statistics.blockedUsers')}>{number(totals.blockedUsers)}</Total>
        <Total label={t('statistics.storage')}>{formatMegabytes(totals.storageBytes, i18n.language)}</Total>
      </dl>
    </section>
  )
}

interface TotalProps { label: string; to?: string; isUrgent?: boolean; children: ReactNode }

function Total({ label, to, isUrgent, children }: TotalProps) {
  return (
    <div data-urgent={isUrgent}>
      <dt>{to ? <Link to={to}>{label}</Link> : label}</dt>
      <dd>{children}</dd>
    </div>
  )
}

function Activity({ months }: { months: Statistics['months'] }) {
  const { t, i18n } = useTranslation()
  const names = { newUsers: t('statistics.newUsers'), newBooks: t('statistics.newBooks'), downloads: t('statistics.firstDownloads') }
  const measures = ['newUsers', 'newBooks', 'downloads'] as const
  return (
    <section className="panel">
      <h2>{t('statistics.activity')}</h2>
      <p className="field-hint">{t('statistics.activityHint')}</p>
      <div className="month-charts">
        {measures.map((name) => (
          <MonthColumns key={name} title={names[name]} data={months.map((item) => ({ month: item.month, value: item[name] }))} />
        ))}
      </div>
      <TableView head={[t('manage.month'), ...measures.map((name) => names[name])]}
        rows={months.map((item) => [formatMonth(item.month, i18n.language), ...measures.map((name) => item[name])])} />
    </section>
  )
}

function Categories({ categories }: { categories: Statistics['categories'] }) {
  const { t } = useTranslation()
  const nameOf = useNameOf()
  const ranked = categories.toSorted((first, second) => second.books - first.books)
  return (
    <section className="panel">
      <h2>{t('statistics.byCategory')}</h2>
      <RankedBars items={ranked.map(({ category, books }) => ({ key: category.slug, name: nameOf(category), value: books, to: `/categories/${category.slug}` }))} />
      <TableView head={[t('books.category'), t('statistics.books'), t('statistics.downloads')]}
        rows={ranked.map((item) => [nameOf(item.category), item.books, item.downloads])} />
    </section>
  )
}

function PopularBooks({ books }: { books: Statistics['popularBooks'] }) {
  const { t } = useTranslation()
  return (
    <section className="panel">
      <h2>{t('home.popular')}</h2>
      {books.length === 0 ? <p>{t('statistics.noDownloads')}</p>
        : <RankedBars items={books.map((book) => ({ key: book.slug, name: book.title, value: book.downloads, to: `/books/${book.slug}` }))} />}
    </section>
  )
}
