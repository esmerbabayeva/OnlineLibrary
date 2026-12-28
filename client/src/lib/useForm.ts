import { useState, type ChangeEvent, type FormEvent } from 'react'
import { ApiError, errorCode } from './api'

type Errors<T> = Partial<Record<keyof T, string>>

/** Holds error codes, not texts, so messages follow a language change. */
export function useForm<T extends Record<string, string>>(
  initial: T,
  submit: (values: T, reset: () => void) => Promise<void>,
  validate?: (values: T) => Errors<T>,
  optional: (keyof T)[] = [],
) {
  const [values, setValues] = useState(initial)
  const [errors, setErrors] = useState<Errors<T>>({})
  const [formError, setFormError] = useState<string | null>(null)
  const [pending, setPending] = useState(false)

  const reset = () => setValues(initial)

  const setValue = (name: keyof T & string, value: string) => {
    setValues((current) => ({ ...current, [name]: value }))
    setErrors((current) => ({ ...current, [name]: undefined }))
  }

  const field = (name: keyof T & string) => ({
    name,
    value: values[name],
    error: errors[name],
    onChange: (event: ChangeEvent<HTMLInputElement | HTMLTextAreaElement | HTMLSelectElement>) => setValue(name, event.target.value),
  })

  async function onSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    if (pending) return
    const form = event.currentTarget
    const fail = (next: Errors<T>) => {
      setErrors(next)
      const first = Object.keys(values).find((name) => next[name])
      if (first) form.querySelector<HTMLElement>(`[name="${first}"]`)?.focus()
    }

    setFormError(null)
    const invalid = { ...missing(values, optional), ...validate?.(values) }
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

  return { values, field, setValue, formError, pending, onSubmit }
}

function missing<T extends Record<string, string>>(values: T, optional: (keyof T)[]): Errors<T> {
  const empty = Object.entries(values).filter(([name, value]) => !value.trim() && !optional.includes(name))
  return Object.fromEntries(empty.map(([name]) => [name, 'validation.required'])) as Errors<T>
}

export const mismatch = (first: string, second: string) =>
  first === second ? undefined : 'validation.password_mismatch'
