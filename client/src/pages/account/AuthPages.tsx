import type { ReactNode } from 'react'
import { useState } from 'react'
import { useTranslation } from 'react-i18next'
import { Link, useLocation, useNavigate, useSearchParams } from 'react-router'
import { useAuth } from '../../auth/AuthContext'
import { useToast } from '../../components/toast'
import { Button, Field, FormError } from '../../components/ui'
import { currentLanguage } from '../../i18n'
import { api, type AuthResponse } from '../../lib/api'
import { usePageTitle } from '../../lib/hooks'
import { mismatch, useForm } from '../../lib/useForm'

function Card({ title, lead, children, footer }: { title: string; lead?: string; children: ReactNode; footer?: ReactNode }) {
  usePageTitle(title)
  return (
    <section className="reader-card">
      <h1>{title}</h1>
      {lead && <p className="reader-card-lead">{lead}</p>}
      {children}
      {footer && <p className="reader-card-footer">{footer}</p>}
    </section>
  )
}

export function LoginPage() {
  const { t } = useTranslation()
  const { startSession } = useAuth()
  const toast = useToast()
  const { state } = useLocation()
  const form = useForm({ email: '', password: '' }, async (values) => {
    const session = await api<AuthResponse>('/auth/login', { method: 'POST', body: values })
    startSession(session)
    toast(t('auth.welcome', { name: session.user.fullName }))
  })

  return (
    <Card title={t('auth.loginTitle')} lead={t('auth.loginLead')}
      footer={<>{t('auth.noAccount')} <Link to="/register" state={state}>{t('auth.registerAction')}</Link></>}>
      <form onSubmit={form.onSubmit} noValidate>
        <FormError code={form.formError} />
        <Field label={t('auth.email')} type="email" autoComplete="email" {...form.field('email')} />
        <Field label={t('auth.password')} type="password" autoComplete="current-password" {...form.field('password')} />
        <Link to="/forgot-password" className="forgot-link">{t('auth.forgotLink')}</Link>
        <Button type="submit" pending={form.pending}>{t('auth.loginAction')}</Button>
      </form>
    </Card>
  )
}

export function RegisterPage() {
  const { t } = useTranslation()
  const { startSession } = useAuth()
  const toast = useToast()
  const { state } = useLocation()
  const form = useForm({ fullName: '', email: '', password: '' }, async (values) => {
    const session = await api<AuthResponse>('/auth/register', {
      method: 'POST',
      body: { ...values, preferredLanguage: currentLanguage() },
    })
    startSession(session)
    toast(t('auth.welcome', { name: session.user.fullName }))
  })

  return (
    <Card title={t('auth.registerTitle')} lead={t('auth.registerLead')}
      footer={<>{t('auth.hasAccount')} <Link to="/login" state={state}>{t('auth.loginAction')}</Link></>}>
      <form onSubmit={form.onSubmit} noValidate>
        <FormError code={form.formError} />
        <Field label={t('auth.fullName')} autoComplete="name" {...form.field('fullName')} />
        <Field label={t('auth.email')} type="email" autoComplete="email" {...form.field('email')} />
        <Field label={t('auth.password')} type="password" autoComplete="new-password" hint={t('auth.passwordHint')}
          {...form.field('password')} />
        <Button type="submit" pending={form.pending}>{t('auth.registerAction')}</Button>
      </form>
    </Card>
  )
}

export function ForgotPasswordPage() {
  const { t } = useTranslation()
  const [isSent, setIsSent] = useState(false)
  const form = useForm({ email: '' }, async (values) => {
    await api('/auth/forgot-password', { method: 'POST', body: values })
    setIsSent(true)
  })
  const back = <Link to="/login">{t('auth.backToLogin')}</Link>

  if (isSent) {
    return <Card title={t('auth.forgotSentTitle')} footer={back}><p role="status">{t('auth.forgotSentText')}</p></Card>
  }
  return (
    <Card title={t('auth.forgotTitle')} lead={t('auth.forgotLead')} footer={back}>
      <form onSubmit={form.onSubmit} noValidate>
        <FormError code={form.formError} />
        <Field label={t('auth.email')} type="email" autoComplete="email" {...form.field('email')} />
        <Button type="submit" pending={form.pending}>{t('auth.forgotAction')}</Button>
      </form>
    </Card>
  )
}

export function ResetPasswordPage() {
  const { t } = useTranslation()
  const toast = useToast()
  const navigate = useNavigate()
  const [params] = useSearchParams()
  const userId = params.get('user')
  const token = params.get('token')
  const form = useForm(
    { newPassword: '', repeat: '' },
    async ({ newPassword }) => {
      await api('/auth/reset-password', { method: 'POST', body: { userId, token, newPassword } })
      toast(t('auth.resetDone'))
      await navigate('/login', { replace: true })
    },
    ({ newPassword, repeat }) => (repeat ? { repeat: mismatch(newPassword, repeat) } : {}),
  )
  const requestNew = <Link to="/forgot-password">{t('auth.requestNewLink')}</Link>

  if (!userId || !token) {
    return <Card title={t('auth.resetTitle')} footer={requestNew}><p role="alert">{t('auth.resetLinkBroken')}</p></Card>
  }
  return (
    <Card title={t('auth.resetTitle')} footer={requestNew}>
      <form onSubmit={form.onSubmit} noValidate>
        <FormError code={form.formError} />
        <Field label={t('auth.newPassword')} type="password" autoComplete="new-password" hint={t('auth.passwordHint')}
          {...form.field('newPassword')} />
        <Field label={t('auth.repeatPassword')} type="password" autoComplete="new-password" {...form.field('repeat')} />
        <Button type="submit" pending={form.pending}>{t('auth.resetAction')}</Button>
      </form>
    </Card>
  )
}
