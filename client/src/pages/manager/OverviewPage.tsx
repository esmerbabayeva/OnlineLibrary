import { useTranslation } from 'react-i18next'
import { Link } from 'react-router'
import { PageHeader } from '../../components/ui'
import { managerNav, withCounts } from '../../layouts/navigation'
import { usePageTitle } from '../../lib/hooks'
import { useStaffSummary } from '../../lib/moderation'

export function OverviewPage() {
  const { t } = useTranslation()
  const sections = withCounts(managerNav.slice(1), useStaffSummary())
  usePageTitle(t('manager.title'))
  return (
    <>
      <PageHeader title={t('manager.title')} lead={t('manager.lead')} />
      <nav className="section-index" aria-label={t('manager.sections')}>
        {sections.map(({ to, label, icon: Icon, count }) => (
          <Link key={to} to={to}><Icon size={22} aria-hidden /><span>{t(label)}</span>{!!count && <span className="nav-count">{count}</span>}</Link>
        ))}
      </nav>
    </>
  )
}
