import { Eye, EyeOff, LoaderCircle } from 'lucide-react'
import { useId, useState, type ButtonHTMLAttributes, type InputHTMLAttributes, type ReactNode } from 'react'
import { useTranslation } from 'react-i18next'
import { translateError } from '../i18n'

type Variant = 'primary' | 'secondary' | 'quiet' | 'danger'

interface ButtonProps extends ButtonHTMLAttributes<HTMLButtonElement> {
  variant?: Variant
  pending?: boolean
}

export function Button({ variant = 'primary', pending = false, children, className = '', ...props }: ButtonProps) {
  return (
    <button type="button" className={`button button-${variant} ${className}`} aria-busy={pending} {...props}
      disabled={props.disabled || pending}>
      {pending && <LoaderCircle className="spin" aria-hidden size={18} />}
      {children}
    </button>
  )
}

interface FieldProps extends InputHTMLAttributes<HTMLInputElement> {
  label: string
  error?: string
  hint?: string
}

export function Field({ label, error, hint, type, ...props }: FieldProps) {
  const { t } = useTranslation()
  const id = useId()
  const [isVisible, setIsVisible] = useState(false)
  const isPassword = type === 'password'
  const note = error ? translateError(error) : hint

  return (
    <div className="field">
      <label htmlFor={id}>{label}</label>
      <div className="field-control">
        <input id={id} type={isPassword && isVisible ? 'text' : type} aria-invalid={error ? true : undefined}
          aria-describedby={note ? `${id}-note` : undefined} {...props} />
        {isPassword && (
          <button type="button" className="field-toggle" aria-label={t(isVisible ? 'common.hidePassword' : 'common.showPassword')}
            onClick={() => setIsVisible(!isVisible)}>
            {isVisible ? <EyeOff size={18} aria-hidden /> : <Eye size={18} aria-hidden />}
          </button>
        )}
      </div>
      {note && <p id={`${id}-note`} className={error ? 'field-error' : 'field-hint'}>{note}</p>}
    </div>
  )
}

export function FormError({ code }: { code: string | null }) {
  return code ? <p className="form-error" role="alert">{translateError(code)}</p> : null
}

export function PageHeader({ title, lead, children }: { title: string; lead?: string; children?: ReactNode }) {
  return (
    <header className="page-header">
      <div>
        <h1>{title}</h1>
        {lead && <p className="lead">{lead}</p>}
      </div>
      {children}
    </header>
  )
}
