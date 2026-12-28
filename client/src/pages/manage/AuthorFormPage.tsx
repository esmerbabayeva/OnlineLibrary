import { useId } from 'react'
import { useTranslation } from 'react-i18next'
import { Link, useNavigate, useParams } from 'react-router'
import { ImageUploader } from '../../components/ImageUploader'
import { Portrait } from '../../components/Portrait'
import { ErrorState, PageLoader } from '../../components/states'
import { useToast } from '../../components/toast'
import { Button, Field, FormError, Options, PageHeader, SelectField, TextAreaField, type Option } from '../../components/ui'
import { translateError } from '../../i18n'
import { api } from '../../lib/api'
import { useCatalogRefresh, useEditable, useStaffBase, type Author } from '../../lib/catalog'
import { countryOptions } from '../../lib/countries'
import { monthNames, parseInteger } from '../../lib/format'
import { usePageTitle } from '../../lib/hooks'
import { useForm } from '../../lib/useForm'

export function NewAuthorPage() {
  const { t } = useTranslation()
  usePageTitle(t('manage.newAuthor'))
  return (
    <>
      <PageHeader title={t('manage.newAuthor')} lead={t('manage.newAuthorLead')} />
      <AuthorForm />
    </>
  )
}

export function AuthorFormPage() {
  const { t } = useTranslation()
  const { id = '' } = useParams()
  const author = useEditable<Author>(`/manage/authors/${id}`)
  usePageTitle(t('manage.editAuthor'))

  if (author.isPending) return <PageLoader />
  if (author.isError) return <ErrorState error={author.error} onRetry={() => author.refetch()} />
  return (
    <>
      <PageHeader title={t('manage.editAuthor')} />
      <div className="edit-layout">
        <PhotoPanel author={author.data} />
        <AuthorForm key={id} author={author.data} />
      </div>
    </>
  )
}

function PhotoPanel({ author }: { author: Author }) {
  const { t } = useTranslation()
  const toast = useToast()
  const refresh = useCatalogRefresh()
  const path = `/manage/authors/${author.id}/photo`

  async function onUpload(body: FormData) {
    await api(path, { method: 'PUT', body })
    await refresh()
    toast(t('manage.photoSaved'))
  }

  async function onRemove() {
    await api(path, { method: 'DELETE' })
    await refresh()
    toast(t('manage.photoRemoved'))
  }

  return (
    <section className="panel edit-image">
      <h2>{t('manage.photo')}</h2>
      <Portrait author={author} size={150} />
      <ImageUploader label={t('profile.photoUpload')} onUpload={onUpload}
        removeLabel={t('profile.photoRemove')} onRemove={author.photoKey ? onRemove : undefined} />
    </section>
  )
}

const DATE_FIELDS = ['birthYear', 'birthMonth', 'birthDay', 'deathYear', 'deathMonth', 'deathDay'] as const
type DateField = (typeof DATE_FIELDS)[number]

const text = (value: string | number | null | undefined) => String(value ?? '')

const initialValues = (author?: Author) => ({
  fullName: text(author?.fullName),
  countryCode: text(author?.countryCode),
  birthYear: text(author?.birthYear),
  birthMonth: text(author?.birthMonth),
  birthDay: text(author?.birthDay),
  deathYear: text(author?.deathYear),
  deathMonth: text(author?.deathMonth),
  deathDay: text(author?.deathDay),
  bioAz: text(author?.bioAz),
  bioEn: text(author?.bioEn),
})

type Values = ReturnType<typeof initialValues>

function validateDates(values: Values): Partial<Record<keyof Values, string>> {
  const isBroken = (prefix: string) => DATE_FIELDS.some((name) => name.startsWith(prefix) && parseInteger(values[name]) === undefined)
  return {
    birthYear: isBroken('birth') ? 'validation.date' : undefined,
    deathYear: isBroken('death') ? 'validation.date' : undefined,
  }
}

function AuthorForm({ author }: { author?: Author }) {
  const { t, i18n } = useTranslation()
  const base = useStaffBase()
  const navigate = useNavigate()
  const toast = useToast()
  const refresh = useCatalogRefresh()

  const form = useForm(
    initialValues(author),
    async (values) => {
      const dates = Object.fromEntries(DATE_FIELDS.map((name) => [name, parseInteger(values[name])]))
      const body = { ...values, ...dates, rowVersion: author?.rowVersion }
      if (author) await api(`/manage/authors/${author.id}`, { method: 'PUT', body })
      const newId = author ? null : await api<string>('/manage/authors', { method: 'POST', body })
      void refresh()
      toast(t(author ? 'manage.saved' : 'manage.authorAdded', { name: values.fullName.trim() }))
      await navigate(newId ? `${base}/authors/${newId}` : `${base}/authors`, { replace: newId !== null })
    },
    validateDates,
    ['countryCode', 'bioAz', 'bioEn', ...DATE_FIELDS],
  )

  return (
    <section className="panel">
      <form onSubmit={form.onSubmit} noValidate>
        <FormError code={form.formError} />
        <Field label={t('auth.fullName')} maxLength={150} {...form.field('fullName')} />
        <SelectField label={t('manage.country')} options={[['', t('manage.countryUnknown')], ...countryOptions(i18n.language)]} {...form.field('countryCode')} />
        <DateFields legend={t('manage.birthDate')} prefix="birth" field={form.field} />
        <DateFields legend={t('manage.deathDate')} prefix="death" field={form.field} />
        <TextAreaField label={t('manage.bioAz')} rows={6} maxLength={6000} lang="az" {...form.field('bioAz')} />
        <TextAreaField label={t('manage.bioEn')} rows={6} maxLength={6000} lang="en" {...form.field('bioEn')} />
        <div className="actions">
          <Button type="submit" pending={form.pending}>{t(form.pending ? 'common.saving' : 'common.save')}</Button>
          <Link to={`${base}/authors`} className="button button-secondary">{t('common.cancel')}</Link>
        </div>
      </form>
    </section>
  )
}

interface DateFieldsProps {
  legend: string
  prefix: 'birth' | 'death'
  field: ReturnType<typeof useForm<Values>>['field']
}

function DateFields({ legend, prefix, field }: DateFieldsProps) {
  const { t, i18n } = useTranslation()
  const noteId = useId()
  const part = (name: 'Year' | 'Month' | 'Day') => {
    const { error, ...control } = field(`${prefix}${name}` satisfies DateField)
    return { ...control, 'aria-invalid': error ? true : undefined, 'aria-describedby': noteId }
  }
  const { error } = field(`${prefix}Year`)
  const months = monthNames(i18n.language).map((month, index): Option => [String(index + 1), month])

  return (
    <fieldset className="field date-fields">
      <legend>{legend}</legend>
      <div>
        <input inputMode="numeric" maxLength={2} aria-label={t('manage.day')} placeholder={t('manage.day')} {...part('Day')} />
        <select aria-label={t('manage.month')} {...part('Month')}><Options options={[['', t('manage.month')], ...months]} /></select>
        <input inputMode="text" maxLength={5} aria-label={t('manage.year')} placeholder={t('manage.year')} {...part('Year')} />
      </div>
      <p id={noteId} className={error ? 'field-error' : 'field-hint'}>{error ? translateError(error) : t('manage.dateHint')}</p>
    </fieldset>
  )
}
