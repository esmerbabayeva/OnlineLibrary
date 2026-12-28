import { useRef, useState, type ChangeEvent } from 'react'
import { useTranslation } from 'react-i18next'
import { useAuth, useCurrentUser } from '../../auth/AuthContext'
import { Avatar } from '../../components/Avatar'
import { useToast } from '../../components/toast'
import { Button, Field, FormError, PageHeader } from '../../components/ui'
import { translateError } from '../../i18n'
import { api, errorCode, type AuthResponse, type User } from '../../lib/api'
import { usePageTitle } from '../../lib/hooks'
import { setTheme, useTheme } from '../../lib/theme'
import { mismatch, useForm } from '../../lib/useForm'
import { useLanguage } from '../../lib/useLanguage'

const MAX_AVATAR_BYTES = 5 * 1024 * 1024

export function ProfilePage() {
  const { t } = useTranslation()
  usePageTitle(t('profile.title'))
  return (
    <div className="narrow">
      <PageHeader title={t('profile.title')} lead={t('profile.lead')} />
      <PhotoSection />
      <DetailsSection />
      <PreferencesSection />
      <PasswordSection />
    </div>
  )
}

function PhotoSection() {
  const { t } = useTranslation()
  const { updateUser } = useAuth()
  const user = useCurrentUser()
  const toast = useToast()
  const input = useRef<HTMLInputElement>(null)
  const [pending, setPending] = useState<'upload' | 'remove' | null>(null)

  async function run(kind: 'upload' | 'remove', request: () => Promise<User>) {
    setPending(kind)
    try {
      updateUser(await request())
      toast(t(kind === 'upload' ? 'profile.photoSaved' : 'profile.photoRemoved'))
    } catch (error) {
      toast(translateError(errorCode(error)), 'error')
    } finally {
      setPending(null)
    }
  }

  function onFile(event: ChangeEvent<HTMLInputElement>) {
    const file = event.target.files?.[0]
    event.target.value = ''
    if (!file) return
    if (file.size > MAX_AVATAR_BYTES) return toast(translateError('file.image_too_large'), 'error')
    const body = new FormData()
    body.append('file', file)
    void run('upload', () => api<User>('/me/avatar', { method: 'PUT', body }))
  }

  return (
    <section className="panel photo-panel">
      <Avatar user={user} size={96} />
      <div>
        <h2>{t('profile.photo')}</h2>
        <p className="field-hint">{t('profile.photoHint')}</p>
        <div className="actions">
          <input ref={input} type="file" accept="image/jpeg,image/png,image/webp" hidden onChange={onFile} />
          <Button variant="secondary" pending={pending === 'upload'} disabled={pending !== null} onClick={() => input.current?.click()}>
            {t(pending === 'upload' ? 'profile.photoUploading' : 'profile.photoUpload')}
          </Button>
          {user.avatarKey && (
            <Button variant="quiet" pending={pending === 'remove'} disabled={pending !== null}
              onClick={() => run('remove', () => api<User>('/me/avatar', { method: 'DELETE' }))}>
              {t('profile.photoRemove')}
            </Button>
          )}
        </div>
      </div>
    </section>
  )
}

function DetailsSection() {
  const { t } = useTranslation()
  const { updateUser } = useAuth()
  const user = useCurrentUser()
  const toast = useToast()
  const form = useForm({ fullName: user.fullName }, async (body) => {
    updateUser(await api<User>('/me', { method: 'PUT', body }))
    toast(t('profile.saved'))
  })

  return (
    <section className="panel">
      <h2>{t('profile.details')}</h2>
      <form onSubmit={form.onSubmit} noValidate>
        <FormError code={form.formError} />
        <Field label={t('auth.fullName')} autoComplete="name" {...form.field('fullName')} />
        <Field label={t('auth.email')} value={user.email} readOnly hint={t('profile.emailHint')} />
        <Button type="submit" pending={form.pending} disabled={form.values.fullName.trim() === user.fullName}>
          {t(form.pending ? 'common.saving' : 'common.save')}
        </Button>
      </form>
    </section>
  )
}

function PreferencesSection() {
  const { t } = useTranslation()
  const theme = useTheme()
  const [language, setLanguage] = useLanguage()
  return (
    <section className="panel">
      <h2>{t('profile.preferences')}</h2>
      <div className="preferences">
        <Choice legend={t('theme.label')} name="theme" value={theme} onChange={setTheme}
          options={[['light', t('theme.light')], ['dark', t('theme.dark')]]} />
        <Choice legend={t('language.label')} name="language" value={language} onChange={setLanguage}
          options={[['az', 'Azərbaycanca'], ['en', 'English']]} />
      </div>
    </section>
  )
}

interface ChoiceProps<T extends string> {
  legend: string
  name: string
  value: T
  options: [T, string][]
  onChange: (value: T) => void
}

function Choice<T extends string>({ legend, name, value, options, onChange }: ChoiceProps<T>) {
  return (
    <fieldset className="choice">
      <legend>{legend}</legend>
      <div>
        {options.map(([option, label]) => (
          <label key={option}>
            <input type="radio" name={name} checked={option === value} onChange={() => onChange(option)} />
            <span>{label}</span>
          </label>
        ))}
      </div>
    </fieldset>
  )
}

function PasswordSection() {
  const { t } = useTranslation()
  const { startSession } = useAuth()
  const toast = useToast()
  const form = useForm(
    { currentPassword: '', newPassword: '', repeat: '' },
    async ({ currentPassword, newPassword }, reset) => {
      startSession(await api<AuthResponse>('/me/password', { method: 'PUT', body: { currentPassword, newPassword } }))
      reset()
      toast(t('profile.passwordSaved'))
    },
    ({ newPassword, repeat }) => (repeat ? { repeat: mismatch(newPassword, repeat) } : {}),
  )

  return (
    <section className="panel">
      <h2>{t('profile.passwordTitle')}</h2>
      <p className="field-hint">{t('profile.passwordHint')}</p>
      <form onSubmit={form.onSubmit} noValidate>
        <FormError code={form.formError} />
        <Field label={t('auth.currentPassword')} type="password" autoComplete="current-password" {...form.field('currentPassword')} />
        <Field label={t('auth.newPassword')} type="password" autoComplete="new-password" hint={t('auth.passwordHint')}
          {...form.field('newPassword')} />
        <Field label={t('auth.repeatPassword')} type="password" autoComplete="new-password" {...form.field('repeat')} />
        <Button type="submit" pending={form.pending}>{t('profile.passwordAction')}</Button>
      </form>
    </section>
  )
}
