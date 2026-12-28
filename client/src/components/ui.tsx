import { Eye, EyeOff, LoaderCircle } from 'lucide-react'
import {
  useId, useState, type ButtonHTMLAttributes, type InputHTMLAttributes, type ReactNode, type SelectHTMLAttributes,
  type TextareaHTMLAttributes,
} from 'react'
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

interface FrameProps { label: string; error?: string; hint?: string }

function FieldFrame({ id, label, error, hint, children }: FrameProps & { id: string; children: ReactNode }) {
  const note = error ? translateError(error) : hint
  return (
    <div className="field">
      <label htmlFor={id}>{label}</label>
      {children}
      {note && <p id={`${id}-note`} className={error ? 'field-error' : 'field-hint'}>{note}</p>}
    </div>
  )
}

const describe = (id: string, { error, hint }: Omit<FrameProps, 'label'>) => ({
  id,
  'aria-invalid': error ? true : undefined,
  'aria-describedby': error || hint ? `${id}-note` : undefined,
})

export function Field({ label, error, hint, type, ...props }: FrameProps & InputHTMLAttributes<HTMLInputElement>) {
  const { t } = useTranslation()
  const id = useId()
  const [isVisible, setIsVisible] = useState(false)
  const isPassword = type === 'password'

  return (
    <FieldFrame id={id} label={label} error={error} hint={hint}>
      <div className="field-control">
        <input type={isPassword && isVisible ? 'text' : type} {...describe(id, { error, hint })} {...props} />
        {isPassword && (
          <button type="button" className="field-toggle" aria-label={t(isVisible ? 'common.hidePassword' : 'common.showPassword')}
            onClick={() => setIsVisible(!isVisible)}>
            {isVisible ? <EyeOff size={18} aria-hidden /> : <Eye size={18} aria-hidden />}
          </button>
        )}
      </div>
    </FieldFrame>
  )
}

export function TextAreaField({ label, error, hint, ...props }: FrameProps & TextareaHTMLAttributes<HTMLTextAreaElement>) {
  const id = useId()
  return (
    <FieldFrame id={id} label={label} error={error} hint={hint}>
      <textarea {...describe(id, { error, hint })} {...props} />
    </FieldFrame>
  )
}

export type Option = [value: string, text: string]

export function SelectField({ label, error, hint, options, ...props }: FrameProps & SelectHTMLAttributes<HTMLSelectElement> & { options: Option[] }) {
  const id = useId()
  return (
    <FieldFrame id={id} label={label} error={error} hint={hint}>
      <select {...describe(id, { error, hint })} {...props}><Options options={options} /></select>
    </FieldFrame>
  )
}

export function Options({ options }: { options: Option[] }) {
  return options.map(([value, text]) => <option key={value} value={value}>{text}</option>)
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
