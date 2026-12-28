import { useTranslation } from 'react-i18next'
import { useAuth } from '../auth/AuthContext'
import type { Language } from '../i18n'
import { api, type User } from './api'

/** The interface switches at once; a signed-in user's choice is also saved for emails. */
export function useLanguage(): [Language, (language: Language) => void] {
  const { i18n } = useTranslation()
  const { user, updateUser } = useAuth()

  function change(language: Language) {
    void i18n.changeLanguage(language)
    if (!user) return
    api<User>('/me/language', { method: 'PUT', body: { language } }).then(updateUser, () => {})
  }

  return [i18n.language as Language, change]
}
