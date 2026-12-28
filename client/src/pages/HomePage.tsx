import { useTranslation } from 'react-i18next'
import { Link } from 'react-router'
import { useAuth } from '../auth/AuthContext'
import { Shelf } from '../components/Shelf'
import { usePageTitle } from '../lib/hooks'

export function HomePage() {
  const { t } = useTranslation()
  const { user, isLoading } = useAuth()
  usePageTitle(t('nav.home'))

  return (
    <section className="hero">
      <div className="hero-text">
        <h1>{t('home.title')}</h1>
        <p className="lead">{t('home.lead')}</p>
        <div className="actions">
          <Link to="/books" className="button button-primary">{t('home.browse')}</Link>
          {!user && !isLoading && <Link to="/register" className="button button-secondary">{t('home.join')}</Link>}
        </div>
      </div>
      <Shelf />
    </section>
  )
}
