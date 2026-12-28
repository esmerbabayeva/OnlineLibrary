import { Star } from 'lucide-react'
import { useTranslation } from 'react-i18next'
import { translateError } from '../i18n'
import { formatRating } from '../lib/format'

const RATINGS = [1, 2, 3, 4, 5]

const StarRow = ({ size }: { size: number }) => RATINGS.map((rating) => <Star key={rating} size={size} aria-hidden />)

export function Stars({ value, size = 18 }: { value: number; size?: number }) {
  const { t, i18n } = useTranslation()
  return (
    <span className="stars" role="img" aria-label={t('reviews.ratingOf', { rating: formatRating(value, i18n.language) })}>
      <StarRow size={size} />
      <span style={{ width: `${(value / 5) * 100}%` }}><StarRow size={size} /></span>
    </span>
  )
}

interface InputProps { label: string; name: string; value: string; error?: string; onChange: (value: string) => void }

export function RatingInput({ label, name, value, error, onChange }: InputProps) {
  const { t } = useTranslation()
  return (
    <fieldset className="rating-input">
      <legend>{label}</legend>
      <div>
        {RATINGS.map((rating) => (
          <label key={rating}>
            <input type="radio" name={name} value={rating} checked={value === String(rating)} aria-label={t('reviews.stars', { count: rating })}
              onChange={(event) => onChange(event.target.value)} />
            <Star size={32} aria-hidden />
          </label>
        ))}
      </div>
      {error && <p className="field-error" role="alert">{translateError(error)}</p>}
    </fieldset>
  )
}
