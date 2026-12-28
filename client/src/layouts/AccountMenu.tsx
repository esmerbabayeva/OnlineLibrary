import { LogOut } from 'lucide-react'
import { useEffect, useRef, useState } from 'react'
import { useTranslation } from 'react-i18next'
import { Link, useNavigate } from 'react-router'
import { useAuth } from '../auth/AuthContext'
import { Avatar } from '../components/Avatar'
import { useToast } from '../components/toast'
import { translateError } from '../i18n'
import { errorCode } from '../lib/api'

export function AccountMenu() {
  const { t } = useTranslation()
  const { user, isLoading, logout } = useAuth()
  const navigate = useNavigate()
  const toast = useToast()
  const [isOpen, setIsOpen] = useState(false)
  const root = useRef<HTMLDivElement>(null)
  const trigger = useRef<HTMLButtonElement>(null)

  useEffect(() => {
    if (!isOpen) return
    const onPointerDown = (event: PointerEvent) => {
      if (!root.current?.contains(event.target as Node)) setIsOpen(false)
    }
    const onKeyDown = (event: KeyboardEvent) => {
      if (event.key !== 'Escape') return
      setIsOpen(false)
      trigger.current?.focus()
    }
    document.addEventListener('pointerdown', onPointerDown)
    document.addEventListener('keydown', onKeyDown)
    return () => {
      document.removeEventListener('pointerdown', onPointerDown)
      document.removeEventListener('keydown', onKeyDown)
    }
  }, [isOpen])

  if (isLoading) return <span className="avatar skeleton" style={{ width: 36, height: 36 }} />
  if (!user) {
    return (
      <div className="guest-actions">
        <Link to="/login" className="button button-quiet">{t('auth.login')}</Link>
        <Link to="/register" className="button button-primary">{t('auth.register')}</Link>
      </div>
    )
  }

  async function onLogout() {
    try {
      await logout()
      await navigate('/')
    } catch (error) {
      toast(translateError(errorCode(error)), 'error')
    }
  }

  return (
    <div className="account-menu" ref={root}>
      <button ref={trigger} type="button" className="account-trigger" aria-expanded={isOpen} aria-label={t('nav.account')}
        onClick={() => setIsOpen(!isOpen)}>
        <Avatar user={user} />
      </button>
      {isOpen && (
        <div className="popover" onClick={() => setIsOpen(false)}>
          <p className="popover-user"><strong>{user.fullName}</strong><span>{t(`role.${user.role}`)}</span></p>
          <Link to="/profile">{t('nav.profile')}</Link>
          {user.role === 'Manager' && <Link to="/manager">{t('nav.managerPanel')}</Link>}
          {user.role === 'Admin' && <Link to="/admin">{t('nav.adminPanel')}</Link>}
          <button type="button" onClick={onLogout}><LogOut size={16} aria-hidden />{t('auth.logout')}</button>
        </div>
      )}
    </div>
  )
}
