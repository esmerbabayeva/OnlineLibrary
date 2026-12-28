import i18n from 'i18next'
import { initReactI18next } from 'react-i18next'
import azMessages from './az.json'
import enMessages from './en.json'

// Typing each file as the other makes a missing key a compile error in either language.
const az: typeof enMessages = azMessages
const en: typeof azMessages = enMessages

export type Language = 'az' | 'en'

const STORAGE_KEY = 'liber.language'

function readLanguage(): Language {
  return localStorage.getItem(STORAGE_KEY) === 'en' ? 'en' : 'az'
}

void i18n.use(initReactI18next).init({
  resources: { az: { translation: az }, en: { translation: en } },
  lng: readLanguage(),
  fallbackLng: 'az',
  interpolation: { escapeValue: false },
})

document.documentElement.lang = i18n.language
i18n.on('languageChanged', (language) => {
  document.documentElement.lang = language
  localStorage.setItem(STORAGE_KEY, language)
})

export const currentLanguage = () => i18n.language as Language

/** API codes such as "auth.email_taken" map to errors.auth_email_taken. */
export function translateError(code: string): string {
  const key = `errors.${code.replaceAll('.', '_')}`
  return i18n.exists(key) ? String(i18n.t(key as 'errors.unknown')) : i18n.t('errors.unknown')
}

export default i18n
