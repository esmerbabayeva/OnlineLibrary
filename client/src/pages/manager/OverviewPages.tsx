import { useTranslation } from 'react-i18next'
import { Link } from 'react-router'
import { PageHeader } from '../../components/ui'
import { adminNav, managerNav, type NavItem } from '../../layouts/navigation'
import { usePageTitle } from '../../lib/hooks'

export function ManagerOverviewPage() {
  const { t } = useTranslation()
  usePageTitle(t('manager.title'))
  return (
    <>
      <PageHeader title={t('manager.title')} lead={t('manager.lead')} />
      <SectionIndex items={managerNav.slice(1)} />
    </>
  )
}

export function AdminOverviewPage() {
  const { t } = useTranslation()
  usePageTitle(t('admin.title'))
  return (
    <>
      <PageHeader title={t('admin.title')} lead={t('admin.lead')} />
      <SectionIndex items={adminNav.slice(1)} />
      <p className="field-hint">{t('admin.statsSoon')}</p>
    </>
  )
}

function SectionIndex({ items }: { items: NavItem[] }) {
  const { t } = useTranslation()
  return (
    <nav className="section-index" aria-label={t('manager.sections')}>
      {items.map(({ to, label, icon: Icon }) => (
        <Link key={to} to={to}><Icon size={22} aria-hidden /><span>{t(label)}</span></Link>
      ))}
    </nav>
  )
}
