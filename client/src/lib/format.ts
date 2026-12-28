// Chrome has no Azerbaijani date data and prints "2026 M12 29", so the month names live here.
const AZ_MONTHS = ['yanvar', 'fevral', 'mart', 'aprel', 'may', 'iyun', 'iyul', 'avqust', 'sentyabr', 'oktyabr', 'noyabr', 'dekabr']

const parts = new Intl.DateTimeFormat('en-GB', { year: 'numeric', month: 'numeric', day: 'numeric', timeZone: 'Asia/Baku' })
const english = new Intl.DateTimeFormat('en-GB', { dateStyle: 'long', timeZone: 'Asia/Baku' })

export function formatDate(utc: string, language: string): string {
  const date = new Date(utc)
  if (language !== 'az') return english.format(date)
  const [day, month, year] = parts.format(date).split('/').map(Number)
  return `${day} ${AZ_MONTHS[month - 1]} ${year}`
}

const EN_MONTHS = Array.from({ length: 12 }, (_, month) => new Date(2000, month, 1).toLocaleString('en-GB', { month: 'long' }))

export const monthNames = (language: string) => (language === 'az' ? AZ_MONTHS : EN_MONTHS)

/** Takes a month written as "2026-12". */
export function formatMonth(month: string, language: string): string {
  const [year, number] = month.split('-').map(Number)
  return `${monthNames(language)[number - 1]} ${year}`
}

export interface PartialDate { year: number | null; month: number | null; day: number | null }

/** Years before our era are stored as negative numbers. */
export function formatYear(year: number, language: string): string {
  if (year > 0) return String(year)
  return language === 'az' ? `e.ə. ${-year}` : `${-year} BC`
}

export function formatPartialDate({ year, month, day }: PartialDate, language: string): string | null {
  if (year === null) return null
  return [day, month && monthNames(language)[month - 1], formatYear(year, language)].filter(Boolean).join(' ')
}

export function formatRange(from: string | null, to: string | null): string | null {
  return from || to ? `${from ?? '?'} – ${to ?? ''}`.trim() : null
}

export const formatNumber = (value: number, language: string) =>
  value.toLocaleString('en').replaceAll(',', language === 'az' ? '\u00a0' : ',')

export const formatRating = (value: number, language: string) => value.toFixed(1).replace('.', language === 'az' ? ',' : '.')

export function formatMegabytes(bytes: number, language: string): string {
  const size = Math.max(0.1, bytes / 1024 / 1024).toFixed(1)
  return `${language === 'az' ? size.replace('.', ',') : size} MB`
}

export function initials(name: string): string {
  const words = name.trim().split(/\s+/)
  const letters = [words[0], words.length > 1 ? words[words.length - 1] : ''].map((word) => [...word][0] ?? '')
  return letters.join('').toLocaleUpperCase('az')
}

/** Undefined marks text that is not a whole number. */
export function parseInteger(text: string): number | null | undefined {
  if (!text.trim()) return null
  return /^-?\d{1,5}$/.test(text.trim()) ? Number(text) : undefined
}
