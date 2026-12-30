import { ChevronLeft, ChevronRight, type LucideIcon } from 'lucide-react'
import { useTranslation } from 'react-i18next'
import { Link } from 'react-router'
import { MonthColumns, RankedBars, TableView } from '../../components/charts'
import { ErrorState, PageLoader } from '../../components/states'
import { PageHeader } from '../../components/ui'
import { useCatalog, useNameOf } from '../../lib/catalog'
import { formatMonth, formatNumber } from '../../lib/format'
import { usePageTitle } from '../../lib/hooks'
import type { ReadingStatistics } from '../../lib/reading'
import { useListParams } from '../../lib/useListParams'
import { GoalPanel } from './GoalPanel'

export function ReadingStatisticsPage() {
  const { t } = useTranslation()
  const year = useListParams().get('year')
  const statistics = useCatalog<ReadingStatistics>(`/me/reading/statistics${year && `?${new URLSearchParams({ year })}`}`)
  usePageTitle(t('nav.readingStatistics'))

  return (
    <>
      <PageHeader title={t('nav.readingStatistics')} lead={t('readingStats.lead')} />
      {statistics.isPending ? <PageLoader />
        : statistics.isError ? <ErrorState error={statistics.error} onRetry={() => statistics.refetch()} />
          : <Year data={statistics.data} />}
    </>
  )
}

function Year({ data }: { data: ReadingStatistics }) {
  const { t, i18n } = useTranslation()
  const books = data.months.reduce((sum, month) => sum + month.books, 0)
  const pages = data.months.reduce((sum, month) => sum + month.pages, 0)
  const number = (value: number) => formatNumber(value, i18n.language)
  const isCurrent = data.year === data.currentYear
  return (
    <div className="statistics">
      <nav className="year-switch" aria-label={t('manage.year')}>
        <h2>{data.year}</h2>
        <YearLink icon={ChevronLeft} year={data.year - 1} isOff={data.year <= data.firstYear} />
        <YearLink icon={ChevronRight} year={data.year + 1} isOff={data.year >= data.currentYear} />
      </nav>
      <GoalPanel key={data.year} finished={books} target={data.targetBooks} isCurrent={isCurrent} />
      <dl className="totals reader-totals">
        <div><dt>{t('readingStats.books')}</dt><dd>{number(books)}</dd></div>
        <div><dt>{t('readingStats.pages')}</dt><dd>{number(pages)}</dd></div>
        {isCurrent && (
          <>
            <div><dt><Link to="/reading?shelf=Reading">{t('readingStats.readingNow')}</Link></dt><dd>{number(data.reading)}</dd></div>
            <div><dt><Link to="/reading?shelf=WantToRead">{t('readingStats.wantToRead')}</Link></dt><dd>{number(data.wantToRead)}</dd></div>
          </>
        )}
      </dl>
      {books > 0 && <Finished data={data} />}
    </div>
  )
}

function YearLink({ icon: Icon, year, isOff }: { icon: LucideIcon; year: number; isOff: boolean }) {
  if (isOff) return <span className="icon-button" aria-hidden />
  return <Link to={`?year=${year}`} className="icon-button" aria-label={String(year)} title={String(year)}><Icon size={22} aria-hidden /></Link>
}

function Finished({ data }: { data: ReadingStatistics }) {
  const { t, i18n } = useTranslation()
  const nameOf = useNameOf()
  const months = data.months.map((item) => ({ ...item, key: `${data.year}-${item.month}` }))
  const latest = data.months.findLastIndex((item) => item.books > 0)
  return (
    <>
      <section className="panel">
        <h2>{t('readingStats.byMonth')}</h2>
        <p className="field-hint">{t('readingStats.byMonthHint')}</p>
        <div className="month-charts month-charts-pair">
          <MonthColumns title={t('readingStats.books')} data={months.map(({ key, books }) => ({ month: key, value: books }))} shown={latest} />
          <MonthColumns title={t('readingStats.pages')} data={months.map(({ key, pages }) => ({ month: key, value: pages }))} shown={latest} />
        </div>
        <TableView head={[t('manage.month'), t('readingStats.books'), t('readingStats.pages')]}
          rows={months.map(({ key, books, pages }) => [formatMonth(key, i18n.language), books, pages])} />
      </section>
      <section className="panel">
        <h2>{t('readingStats.byCategory')}</h2>
        <RankedBars items={data.categories.map(({ category, books }) => ({ key: category.slug, name: nameOf(category), value: books, to: `/categories/${category.slug}` }))} />
      </section>
    </>
  )
}
