import { useTranslation } from 'react-i18next'
import { useAuth, useCurrentUser } from '../../auth/AuthContext'
import { Avatar } from '../../components/Avatar'
import { ImageUploader } from '../../components/ImageUploader'
import { useToast } from '../../components/toast'
import { Button, Field, FormError, PageHeader } from '../../components/ui'
import { api, type AuthResponse, type User } from '../../lib/api'
import { usePageTitle } from '../../lib/hooks'
import { setTheme, useTheme } from '../../lib/theme'
import { mismatch, useForm } from '../../lib/useForm'
import { useLanguage } from '../../lib/useLanguage'
import { InterestsSection } from './InterestsSection'

export function ProfilePage() {
  const { t } = useTranslation()
  usePageTitle(t('profile.title'))
  return (
    <div className="narrow">
      <PageHeader title={t('profile.title')} lead={t('profile.lead')} />
      <PhotoSection />
      <DetailsSection />
      <InterestsSection />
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

  async function onUpload(body: FormData) {
    updateUser(await api<User>('/me/avatar', { method: 'PUT', body }))
    toast(t('profile.photoSaved'))
  }

  async function onRemove() {
    updateUser(await api<User>('/me/avatar', { method: 'DELETE' }))
    toast(t('profile.photoRemoved'))
  }

  return (
    <section className="panel photo-panel">
      <Avatar user={user} size={96} />
      <div>
        <h2>{t('profile.photo')}</h2>
        <ImageUploader label={t('profile.photoUpload')} onUpload={onUpload}
          removeLabel={t('profile.photoRemove')} onRemove={user.avatarKey ? onRemove : undefined} />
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
