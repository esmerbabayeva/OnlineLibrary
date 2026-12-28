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
