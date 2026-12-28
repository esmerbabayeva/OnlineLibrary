import { Moon, Sun } from 'lucide-react'
import { useTranslation } from 'react-i18next'
import { useLanguage } from '../lib/useLanguage'
import { setTheme, useTheme } from '../lib/theme'

export function ThemeToggle() {
  const { t } = useTranslation()
  const isDark = useTheme() === 'dark'
  const label = t(isDark ? 'theme.toLight' : 'theme.toDark')
  return (
    <button type="button" className="icon-button" aria-label={label} title={label}
      onClick={() => setTheme(isDark ? 'light' : 'dark')}>
      {isDark ? <Sun size={20} aria-hidden /> : <Moon size={20} aria-hidden />}
    </button>
  )
}

export function LanguageToggle() {
  const { t } = useTranslation()
  const [language, setLanguage] = useLanguage()
  return (
    <button type="button" className="icon-button language-toggle" aria-label={t('language.switch')} title={t('language.switch')}
      onClick={() => setLanguage(language === 'az' ? 'en' : 'az')}>
      {language === 'az' ? 'AZ' : 'EN'}
    </button>
  )
}
