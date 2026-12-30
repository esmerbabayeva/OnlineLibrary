import { useState, type CSSProperties, type KeyboardEvent, type ReactNode } from 'react'
import { useTranslation } from 'react-i18next'
import { Link } from 'react-router'
import { formatMonth, formatNumber } from '../lib/format'

export interface MonthValue { month: string; value: number }

/** One measure over the months. The heading names the month under the pointer, or the one chosen to be shown first. */
export function MonthColumns({ title, data, shown: first = data.length - 1 }: { title: string; data: MonthValue[]; shown?: number }) {
  const { i18n } = useTranslation()
  const [picked, setPicked] = useState<number | null>(null)
  const last = data.length - 1
  const shown = data[picked ?? first]
  const top = Math.max(...data.map((item) => item.value))
  const month = (item: MonthValue) => formatMonth(item.month, i18n.language)

  function onKeyDown(event: KeyboardEvent) {
    const step = event.key === 'ArrowRight' ? 1 : event.key === 'ArrowLeft' ? -1 : 0
    if (step === 0) return
    event.preventDefault()
    setPicked(Math.min(last, Math.max(0, (picked ?? first) + step)))
  }

  return (
    <figure className="month-chart">
      <figcaption>
        <h3>{title}</h3>
        <strong>{formatNumber(shown.value, i18n.language)}</strong>
        <span>{month(shown)}</span>
      </figcaption>
      <div className="columns" tabIndex={0} role="slider" aria-label={title} aria-valuemin={0} aria-valuemax={last} aria-valuenow={picked ?? first}
        aria-valuetext={`${month(shown)}: ${shown.value}`} onKeyDown={onKeyDown} onPointerLeave={() => setPicked(null)} onBlur={() => setPicked(null)}>
        {top > 0 && <span className="columns-top" aria-hidden>{formatNumber(top, i18n.language)}</span>}
        {data.map((item, index) => (
          <span key={item.month} className="column" data-active={index === picked} data-dim={picked !== null && index !== picked} onPointerEnter={() => setPicked(index)}
            onPointerDown={() => setPicked(index)}>
            <i style={{ '--share': top ? item.value / top : 0 } as CSSProperties} data-empty={item.value === 0} />
          </span>
        ))}
      </div>
      <p className="columns-axis" aria-hidden><span>{month(data[0])}</span><span>{month(data[last])}</span></p>
    </figure>
  )
}

export interface RankedItem { key: string; name: string; value: number; to: string }

/** Every bar carries its number, so nothing is hidden behind a pointer. */
export function RankedBars({ items }: { items: RankedItem[] }) {
  const { i18n } = useTranslation()
  const top = Math.max(1, ...items.map((item) => item.value))
  return (
    <ol className="ranked-bars">
      {items.map((item) => (
        <li key={item.key}>
          <Link to={item.to}>{item.name}</Link>
          <span className="ranked-bar" aria-hidden><i style={{ '--share': item.value / top } as CSSProperties} /></span>
          <strong>{formatNumber(item.value, i18n.language)}</strong>
        </li>
      ))}
    </ol>
  )
}

/** The same numbers for those who prefer to read them. */
export function TableView({ head, rows }: { head: string[]; rows: (string | number)[][] }) {
  const { t } = useTranslation()
  return (
    <details className="table-view">
      <summary>{t('statistics.asTable')}</summary>
      <div>
        <table>
          <thead><tr>{head.map((name) => <th key={name} scope="col">{name}</th>)}</tr></thead>
          <tbody>{rows.map(([name, ...values]) => <tr key={name}><th scope="row">{name}</th>{values.map(cell)}</tr>)}</tbody>
        </table>
      </div>
    </details>
  )
}

const cell = (value: string | number, index: number): ReactNode => <td key={index}>{value}</td>
