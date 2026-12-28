import { AnimatePresence, motion } from 'framer-motion'
import { ChevronDown, PanelLeftClose, PanelLeftOpen, X } from 'lucide-react'
import { useEffect, useId, useRef, useState, type ReactNode } from 'react'
import { useTranslation } from 'react-i18next'
import { Link, NavLink, useLocation } from 'react-router'
import { useMediaQuery, useStoredFlag } from '../lib/hooks'
import type { NavItem } from './navigation'

export type SidebarVariant = 'reader' | 'manager' | 'admin'

interface Props {
  variant: SidebarVariant
  items: NavItem[]
  heading?: string
  isOpen: boolean
  onClose: () => void
  footer?: ReactNode
}

export function Sidebar({ variant, items, heading, isOpen, onClose, footer }: Props) {
  const { t } = useTranslation()
  const isMobile = useMediaQuery('(max-width: 899px)')
  const [isStoredCollapsed, setIsCollapsed] = useStoredFlag('liber.sidebar.collapsed')
  const isCollapsed = isStoredCollapsed && !isMobile
  const closeButton = useRef<HTMLButtonElement>(null)

  useEffect(() => {
    if (!isMobile || !isOpen) return
    closeButton.current?.focus()
    const onKeyDown = (event: KeyboardEvent) => event.key === 'Escape' && onClose()
    document.addEventListener('keydown', onKeyDown)
    return () => document.removeEventListener('keydown', onKeyDown)
  }, [isMobile, isOpen, onClose])

  return (
    <>
      {isMobile && isOpen && <div className="scrim" onClick={onClose} aria-hidden />}
      <aside className={`sidebar sidebar-${variant}`} data-collapsed={isCollapsed} data-open={isOpen}
        inert={isMobile && !isOpen}>
        <div className="sidebar-top">
          <Link to="/" className="brand" aria-label={t('app.name')}>
            <img src="/favicon.svg" alt="" width={34} height={34} />
            <span className="sidebar-text">
              <strong>{t('app.name')}</strong>
              {heading && <small>{heading}</small>}
            </span>
          </Link>
          {isMobile && (
            <button ref={closeButton} type="button" className="icon-button" aria-label={t('nav.close')} onClick={onClose}>
              <X size={20} aria-hidden />
            </button>
          )}
        </div>

        <nav aria-label={t('nav.main')}>
          <ul>
            {items.map((item) => (
              <SidebarItem key={item.to} item={item} variant={variant} isCollapsed={isCollapsed}
                onExpand={() => setIsCollapsed(false)} />
            ))}
          </ul>
        </nav>

        <div className="sidebar-bottom">
          {footer}
          {!isMobile && (
            <button type="button" className="nav-item" aria-expanded={!isCollapsed}
              title={isCollapsed ? t('nav.expand') : undefined} onClick={() => setIsCollapsed(!isCollapsed)}>
              {isCollapsed ? <PanelLeftOpen size={20} aria-hidden /> : <PanelLeftClose size={20} aria-hidden />}
              <span className="sidebar-text">{t(isCollapsed ? 'nav.expand' : 'nav.collapse')}</span>
            </button>
          )}
        </div>
      </aside>
    </>
  )
}

interface ItemProps { item: NavItem; variant: SidebarVariant; isCollapsed: boolean; onExpand: () => void }

function SidebarItem({ item, variant, isCollapsed, onExpand }: ItemProps) {
  const { t } = useTranslation()
  const { pathname } = useLocation()
  const submenuId = useId()
  const isActive = item.end ? pathname === item.to : pathname === item.to || pathname.startsWith(`${item.to}/`)
  const [isExpanded, setIsExpanded] = useState(isActive)
  const label = t(item.label)
  const Icon = item.icon

  const content = (
    <>
      {isActive && <motion.span layoutId={`marker-${variant}`} className="nav-marker" transition={{ type: 'spring', stiffness: 420, damping: 36 }} />}
      <Icon size={20} aria-hidden />
      <span className="sidebar-text">{label}</span>
      {!!item.count && <span className="nav-count">{item.count > 99 ? '99+' : item.count}</span>}
    </>
  )

  if (!item.children) {
    return (
      <li>
        <NavLink to={item.to} end={item.end} className="nav-item" title={isCollapsed ? label : undefined}>{content}</NavLink>
      </li>
    )
  }

  const isSubmenuOpen = isExpanded && !isCollapsed
  return (
    <li>
      <button type="button" className={`nav-item ${isActive ? 'active' : ''}`} title={isCollapsed ? label : undefined}
        aria-expanded={isSubmenuOpen} aria-controls={submenuId}
        onClick={() => {
          if (isCollapsed) onExpand()
          setIsExpanded(isCollapsed || !isExpanded)
        }}>
        {content}
        <ChevronDown className="nav-chevron sidebar-text" data-open={isSubmenuOpen} size={16} aria-hidden />
      </button>
      <div id={submenuId}>
        <AnimatePresence initial={false}>
          {isSubmenuOpen && (
            <motion.ul className="submenu" initial={{ opacity: 0, y: -6 }} animate={{ opacity: 1, y: 0 }} exit={{ opacity: 0, y: -6 }}
              transition={{ duration: 0.16 }}>
              {item.children.map((child) => (
                <li key={child.to}><NavLink to={child.to} end className="nav-item submenu-item" style={child.color}>{child.text}</NavLink></li>
              ))}
            </motion.ul>
          )}
        </AnimatePresence>
      </div>
    </li>
  )
}
