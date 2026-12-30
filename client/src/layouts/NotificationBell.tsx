import { Bell } from 'lucide-react'
import { useTranslation } from 'react-i18next'
import { Link } from 'react-router'
import { useAuth } from '../auth/AuthContext'
import { useUnreadCount } from '../lib/community'

export function NotificationBell() {
  const { t } = useTranslation()
  const { user } = useAuth()
  const count = useUnreadCount()
  if (!user) return null

  const label = count > 0 ? t('notifications.unreadCount', { count }) : t('notifications.title')
  return (
    <Link to="/notifications" className="icon-button bell" aria-label={label} title={label}>
      <Bell size={20} aria-hidden />
      {count > 0 && <span className="nav-count" aria-hidden>{count > 99 ? '99+' : count}</span>}
    </Link>
  )
}
