import data from './countries.json'
import type { Option } from '../components/ui'

const names = data as unknown as Record<string, [az: string, en: string]>
const pick = (language: string) => (language === 'en' ? 1 : 0)

export const countryName = (code: string, language: string) => names[code]?.[pick(language)] ?? code

/** The file is already in Azerbaijani alphabetical order, which browsers cannot produce themselves. */
export function countryOptions(language: string): Option[] {
  const options = Object.entries(names).map(([code, name]): Option => [code, name[pick(language)]])
  return language === 'en' ? options.sort((a, b) => a[1].localeCompare(b[1], 'en')) : options
}
