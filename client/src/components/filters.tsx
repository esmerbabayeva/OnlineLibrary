import { Search } from 'lucide-react'
import { useEffect, useState } from 'react'
import { useTranslation } from 'react-i18next'
import { Options, type Option } from './ui'

interface SearchBoxProps { value: string; label: string; name?: string; onSearch: (value: string) => void }

/** Reports the text once typing pauses, and follows the address when it changes elsewhere. */
export function SearchBox({ value, label, name, onSearch }: SearchBoxProps) {
  const [draft, setDraft] = useState(value)
  const [sent, setSent] = useState(value)
  const [lastValue, setLastValue] = useState(value)

  if (value !== lastValue) {
    setLastValue(value)
    if (value !== sent) {
      setSent(value)
      setDraft(value)
    }
  }

  useEffect(() => {
    const next = draft.trim()
    if (next === sent) return
    const timer = setTimeout(() => {
      setSent(next)
      onSearch(next)
    }, 300)
    return () => clearTimeout(timer)
  }, [draft, sent, onSearch])

  return (
    <label className="search-box">
      <Search size={18} aria-hidden />
      <input type="search" name={name} value={draft} maxLength={100} placeholder={label} aria-label={label}
        onChange={(event) => setDraft(event.target.value)} />
    </label>
  )
}

interface SelectProps { label: string; value: string; options: Option[]; onChange: (value: string) => void }

export function Select({ label, value, options, onChange }: SelectProps) {
  return (
    <label className="select">
      <span>{label}</span>
      <select value={value} onChange={(event) => onChange(event.target.value)}><Options options={options} /></select>
    </label>
  )
}

interface YearRangeProps { from: string; to: string; onChange: (from: string, to: string) => void }

export function YearRange({ from, to, onChange }: YearRangeProps) {
  const { t } = useTranslation()
  const apply = (nextFrom: string, nextTo: string) => {
    if (nextFrom === from && nextTo === to) return
    const isReversed = nextFrom && nextTo && Number(nextFrom) > Number(nextTo)
    onChange(isReversed ? nextTo : nextFrom, isReversed ? nextFrom : nextTo)
  }

  return (
    <fieldset className="year-range">
      <legend>{t('books.year')}</legend>
      <YearInput value={from} label={t('books.yearFrom')} onApply={(year) => apply(year, to)} />
      <span aria-hidden>–</span>
      <YearInput value={to} label={t('books.yearTo')} onApply={(year) => apply(from, year)} />
    </fieldset>
  )
}

function YearInput({ value, label, onApply }: { value: string; label: string; onApply: (year: string) => void }) {
  const [draft, setDraft] = useState(value)
  const [lastValue, setLastValue] = useState(value)

  if (value !== lastValue) {
    setLastValue(value)
    setDraft(value)
  }

  return (
    <input inputMode="numeric" value={draft} placeholder={label} aria-label={label}
      onChange={(event) => setDraft(event.target.value.replace(/\D/g, '').slice(0, 4))}
      onBlur={() => onApply(draft)} onKeyDown={(event) => event.key === 'Enter' && onApply(draft)} />
  )
}
