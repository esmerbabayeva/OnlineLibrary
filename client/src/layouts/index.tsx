import { DoorOpen } from 'lucide-react'
import { useTranslation } from 'react-i18next'
import { Link, Outlet } from 'react-router'
import { LanguageToggle, ThemeToggle } from '../components/Preferences'
import { Shelf } from '../components/Shelf'
import { adminNav, managerNav, readerNav } from './navigation'
import { Shell } from './Shell'

export function ReaderLayout() {
  return <Shell variant="reader" items={readerNav} />
}

export function ManagerLayout() {
  const { t } = useTranslation()
  return <Shell variant="manager" items={managerNav} heading={t('layout.manager')} sidebarFooter={<ReadingRoomLink />} />
}

export function AdminLayout() {
  const { t } = useTranslation()
  return <Shell variant="admin" items={adminNav} heading={t('layout.admin')} sidebarFooter={<ReadingRoomLink />} />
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
