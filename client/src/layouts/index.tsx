import { DoorOpen } from 'lucide-react'
import { useTranslation } from 'react-i18next'
import { Link, Outlet } from 'react-router'
import { LanguageToggle, ThemeToggle } from '../components/Preferences'
import { Shelf } from '../components/Shelf'
import { useCategories, useNameOf } from '../lib/catalog'
import { pastel } from '../lib/colors'
import { useStaffSummary } from '../lib/moderation'
import { adminNav, managerNav, readerNav, withCounts } from './navigation'
import { Shell } from './Shell'

const CATEGORIES_PATH = '/categories'

export function ReaderLayout() {
  const { t } = useTranslation()
  const nameOf = useNameOf()
  const { data: categories = [] } = useCategories()
  const submenu = [
    { to: CATEGORIES_PATH, text: t('nav.allCategories') },
    ...categories.map((category, index) => ({ to: `${CATEGORIES_PATH}/${category.slug}`, text: nameOf(category), color: pastel(index) })),
  ]
  const items = readerNav.map((item) => (item.to === CATEGORIES_PATH ? { ...item, children: submenu } : item))
  return <Shell variant="reader" items={items} />
}

export function ManagerLayout() {
  const { t } = useTranslation()
  return <Shell variant="manager" items={withCounts(managerNav, useStaffSummary())} heading={t('layout.manager')} sidebarFooter={<ReadingRoomLink />} />
}

export function AdminLayout() {
  const { t } = useTranslation()
  return <Shell variant="admin" items={withCounts(adminNav, useStaffSummary())} heading={t('layout.admin')} sidebarFooter={<ReadingRoomLink />} />
}

export function AuthLayout() {
  const { t } = useTranslation()
  return (
    <div className="auth-layout">
      <header className="auth-top">
        <Link to="/" className="brand">
          <img src="/favicon.svg" alt="" width={34} height={34} /><strong>{t('app.name')}</strong>
        </Link>
        <div className="topbar-actions"><LanguageToggle /><ThemeToggle /></div>
      </header>
      <main className="auth-main">
        <Outlet />
        <Shelf />
      </main>
    </div>
  )
}

function ReadingRoomLink() {
  const { t } = useTranslation()
  return (
    <Link to="/" className="nav-item" title={t('nav.readingRoom')}>
      <DoorOpen size={20} aria-hidden /><span className="sidebar-text">{t('nav.readingRoom')}</span>
    </Link>
  )
}
