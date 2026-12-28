import { useState, type ChangeEvent, type FormEvent } from 'react'
import { ApiError, errorCode } from './api'

type Errors<T> = Partial<Record<keyof T, string>>

/** Holds error codes, not texts, so messages follow a language change. */
export function useForm<T extends Record<string, string>>(
  initial: T,
  submit: (values: T, reset: () => void) => Promise<void>,
  validate?: (values: T) => Errors<T>,
) {
  const [values, setValues] = useState(initial)
  const [errors, setErrors] = useState<Errors<T>>({})
  const [formError, setFormError] = useState<string | null>(null)
  const [pending, setPending] = useState(false)

  const reset = () => setValues(initial)

  const field = (name: keyof T & string) => ({
    name,
    value: values[name],
    error: errors[name],
    onChange: (event: ChangeEvent<HTMLInputElement>) => {
      const { value } = event.target
      setValues((current) => ({ ...current, [name]: value }))
      setErrors((current) => ({ ...current, [name]: undefined }))
    },
  })

  async function onSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    if (pending) return
    const form = event.currentTarget
    const fail = (next: Errors<T>) => {
      setErrors(next)
      const first = Object.keys(values).find((name) => next[name])
      if (first) form.querySelector<HTMLInputElement>(`[name="${first}"]`)?.focus()
    }

    setFormError(null)
    const invalid = { ...missing(values), ...validate?.(values) }
    if (Object.values(invalid).some(Boolean)) return fail(invalid)

    setPending(true)
    try {
      await submit(values, reset)
    } catch (error) {
      const fields = error instanceof ApiError ? error.fields : {}
      const known = Object.keys(fields).filter((name) => name in values)
      if (known.length > 0) fail(Object.fromEntries(known.map((name) => [name, fields[name][0]])) as Errors<T>)
      else setFormError(errorCode(error))
    } finally {
      setPending(false)
    }
  }

  return { values, field, formError, pending, onSubmit }
}

function missing<T extends Record<string, string>>(values: T): Errors<T> {
  const empty = Object.entries(values).filter(([, value]) => !value.trim())
  return Object.fromEntries(empty.map(([name]) => [name, 'validation.required'])) as Errors<T>
}

export const mismatch = (first: string, second: string) =>
  first === second ? undefined : 'validation.password_mismatch'
