import { motion } from 'framer-motion'
import { Menu } from 'lucide-react'
import { useCallback, useEffect, useState, type ReactNode } from 'react'
import { useTranslation } from 'react-i18next'
import { Outlet, useLocation } from 'react-router'
import { LanguageToggle, ThemeToggle } from '../components/Preferences'
import { AccountMenu } from './AccountMenu'
import type { NavItem } from './navigation'
import { NotificationBell } from './NotificationBell'
import { Sidebar, type SidebarVariant } from './Sidebar'

interface Props { variant: SidebarVariant; items: NavItem[]; heading?: string; sidebarFooter?: ReactNode }

export function Shell({ variant, items, heading, sidebarFooter }: Props) {
  const { t } = useTranslation()
  const { pathname, hash } = useLocation()
  // Remembering where the menu was opened closes it by itself after navigation.
  const [menuOpenedAt, setMenuOpenedAt] = useState<string | null>(null)
  const isMenuOpen = menuOpenedAt === pathname
  const closeMenu = useCallback(() => setMenuOpenedAt(null), [])

  useEffect(() => {
    window.scrollTo(0, 0)
    if (!hash) return
    const showTarget = () => {
      const target = document.getElementById(hash.slice(1))
      target?.scrollIntoView()
      return !!target
    }
    if (showTarget()) return
    // The section may appear only after its page has loaded.
    const observer = new MutationObserver(() => showTarget() && observer.disconnect())
    observer.observe(document.body, { childList: true, subtree: true })
    const giveUp = setTimeout(() => observer.disconnect(), 5000)
    return () => {
      clearTimeout(giveUp)
      observer.disconnect()
    }
  }, [pathname, hash])

  return (
    <div className={`shell shell-${variant}`}>
      <a href="#content" className="skip-link">{t('app.skip')}</a>
      <Sidebar variant={variant} items={items} heading={heading} isOpen={isMenuOpen} onClose={closeMenu} footer={sidebarFooter} />
      <div className="shell-main">
        <div className="topbar">
          <button type="button" className="icon-button menu-button" aria-label={t('nav.open')} aria-expanded={isMenuOpen}
            onClick={() => setMenuOpenedAt(pathname)}>
            <Menu size={22} aria-hidden />
          </button>
          <div className="topbar-actions">
            <LanguageToggle />
            <ThemeToggle />
            <NotificationBell />
            <AccountMenu />
          </div>
        </div>
        <motion.main id="content" key={pathname} tabIndex={-1} initial={{ opacity: 0, y: 10 }} animate={{ opacity: 1, y: 0 }}
          transition={{ duration: 0.22, ease: 'easeOut' }}>
          <Outlet />
        </motion.main>
      </div>
    </div>
  )
}
