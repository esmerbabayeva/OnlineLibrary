import { keepPreviousData, useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { Search } from 'lucide-react'
import { useEffect, useState } from 'react'
import { useTranslation } from 'react-i18next'
import { useSearchParams } from 'react-router'
import { useCurrentUser } from '../../auth/AuthContext'
import { Avatar } from '../../components/Avatar'
import { ConfirmDialog } from '../../components/ConfirmDialog'
import { Pagination } from '../../components/Pagination'
import { EmptyState, ErrorState, SkeletonRows } from '../../components/states'
import { useToast } from '../../components/toast'
import { Button, PageHeader } from '../../components/ui'
import { translateError } from '../../i18n'
import { api, errorCode, type Paged, type Role } from '../../lib/api'
import { formatDate } from '../../lib/format'
import { useDebounced, usePageTitle } from '../../lib/hooks'

interface UserRow {
  id: string
  email: string
  fullName: string
  avatarKey: string | null
  role: Role
  isBlocked: boolean
  createdUtc: string
}

type Change = { user: UserRow; role: Role } | { user: UserRow; isBlocked: boolean }

const ROLES: Role[] = ['User', 'Manager', 'Admin']

export function UsersPage() {
  const { t } = useTranslation()
  const toast = useToast()
  const queryClient = useQueryClient()
  const [params, setParams] = useSearchParams()
  const [search, setSearch] = useState(params.get('search') ?? '')
  const debouncedSearch = useDebounced(search.trim())
  const [change, setChange] = useState<Change | null>(null)
  usePageTitle(t('users.title'))

  function setParam(name: string, value: string) {
    setParams((current) => {
      const next = new URLSearchParams(current)
      if (value) next.set(name, value)
      else next.delete(name)
      if (name !== 'page') next.delete('page')
      return next
    }, { replace: name === 'search' })
  }

  const urlSearch = params.get('search') ?? ''
  useEffect(() => {
    if (debouncedSearch !== urlSearch) setParam('search', debouncedSearch)
    // Only a settled search text updates the address.
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [debouncedSearch])

  const queryString = params.toString()
  const users = useQuery({
    queryKey: ['admin-users', queryString],
    queryFn: ({ signal }) => api<Paged<UserRow>>(`/admin/users?${queryString}`, { signal }),
    placeholderData: keepPreviousData,
  })

  const mutation = useMutation({
    mutationFn: (next: Change) => 'role' in next
      ? api(`/admin/users/${next.user.id}/role`, { method: 'PUT', body: { role: next.role } })
      : api(`/admin/users/${next.user.id}/blocked`, { method: 'PUT', body: { isBlocked: next.isBlocked } }),
    onSuccess: (_, next) => {
      const name = next.user.fullName
      if ('role' in next) toast(t('users.roleChanged', { name, role: t(`role.${next.role}`) }))
      else toast(t(next.isBlocked ? 'users.userBlocked' : 'users.userUnblocked', { name }))
    },
    onError: (error) => toast(translateError(errorCode(error)), 'error'),
    onSettled: () => {
      setChange(null)
      return queryClient.invalidateQueries({ queryKey: ['admin-users'] })
    },
  })

  function clearFilters() {
    setSearch('')
    setParams({})
  }

  return (
    <>
      <PageHeader title={t('users.title')} lead={users.data && t('users.count', { count: users.data.totalCount })} />

      <div className="filters">
        <label className="search-box">
          <Search size={18} aria-hidden />
          <input type="search" value={search} maxLength={100} placeholder={t('users.search')} aria-label={t('users.search')}
            onChange={(event) => setSearch(event.target.value)} />
        </label>
        <Select label={t('users.filterRole')} value={params.get('role') ?? ''} onChange={(value) => setParam('role', value)}
          options={[['', t('users.allRoles')], ...ROLES.map((role): [string, string] => [role, t(`role.${role}`)])]} />
        <Select label={t('users.filterStatus')} value={params.get('isBlocked') ?? ''} onChange={(value) => setParam('isBlocked', value)}
          options={[['', t('users.allStatuses')], ['false', t('users.active')], ['true', t('users.blocked')]]} />
        <Select label={t('users.sort')} value={params.get('sort') ?? 'Newest'} onChange={(value) => setParam('sort', value)}
          options={[['Newest', t('users.sortNewest')], ['Oldest', t('users.sortOldest')], ['Name', t('users.sortName')]]} />
      </div>

      {users.isPending ? <SkeletonRows count={6} />
        : users.isError ? <ErrorState error={users.error} onRetry={() => users.refetch()} />
          : users.data.items.length === 0 ? (
            <EmptyState title={t('users.emptyTitle')} text={t('users.emptyText')}>
              <Button variant="secondary" onClick={clearFilters}>{t('users.clearFilters')}</Button>
            </EmptyState>
          ) : (
            <>
              <UserTable rows={users.data.items} isStale={users.isPlaceholderData}
                onRole={(user, role) => setChange({ user, role })}
                onBlock={(user) => user.isBlocked ? mutation.mutate({ user, isBlocked: false }) : setChange({ user, isBlocked: true })} />
              <Pagination page={users.data.page} totalPages={users.data.totalPages} onChange={(page) => setParam('page', String(page))} />
            </>
          )}

      {change && (
        'role' in change ? (
          <ConfirmDialog title={t('users.roleDialogTitle')} action={t('users.roleDialogAction')}
            text={t('users.roleDialogText', { name: change.user.fullName, role: t(`role.${change.role}`) })}
            pending={mutation.isPending} onConfirm={() => mutation.mutate(change)} onClose={() => setChange(null)} />
        ) : (
          <ConfirmDialog danger title={t('users.blockDialogTitle')} action={t('users.block')}
            text={t('users.blockDialogText', { name: change.user.fullName })}
            pending={mutation.isPending} onConfirm={() => mutation.mutate(change)} onClose={() => setChange(null)} />
        )
      )}
    </>
  )
}

interface TableProps {
  rows: UserRow[]
  isStale: boolean
  onRole: (user: UserRow, role: Role) => void
  onBlock: (user: UserRow) => void
}

function UserTable({ rows, isStale, onRole, onBlock }: TableProps) {
  const { t, i18n } = useTranslation()
  const me = useCurrentUser()
  return (
    <table className="table" data-stale={isStale}>
      <thead>
        <tr>
          <th>{t('users.name')}</th><th>{t('users.role')}</th><th>{t('users.joined')}</th>
          <th>{t('users.status')}</th><th><span className="visually-hidden">{t('users.actions')}</span></th>
        </tr>
      </thead>
      <tbody>
        {rows.map((user) => {
          const isMe = user.id === me.id
          return (
            <tr key={user.id}>
              <td data-label={t('users.name')}>
                <span className="person">
                  <Avatar user={user} />
                  <span><strong>{user.fullName}{isMe && <em> ({t('users.you')})</em>}</strong><small>{user.email}</small></span>
                </span>
              </td>
              <td data-label={t('users.role')}>
                {isMe ? t(`role.${user.role}`) : (
                  <select value={user.role} aria-label={t('users.roleFor', { name: user.fullName })}
                    onChange={(event) => onRole(user, event.target.value as Role)}>
                    {ROLES.map((role) => <option key={role} value={role}>{t(`role.${role}`)}</option>)}
                  </select>
                )}
              </td>
              <td data-label={t('users.joined')}>{formatDate(user.createdUtc, i18n.language)}</td>
              <td data-label={t('users.status')}>
                <span className={`stamp ${user.isBlocked ? 'stamp-bad' : 'stamp-good'}`}>
                  {t(user.isBlocked ? 'users.blocked' : 'users.active')}
                </span>
              </td>
              <td>
                {!isMe && (
                  <Button variant="quiet" onClick={() => onBlock(user)}>{t(user.isBlocked ? 'users.unblock' : 'users.block')}</Button>
                )}
              </td>
            </tr>
          )
        })}
      </tbody>
    </table>
  )
}

interface SelectProps { label: string; value: string; options: [string, string][]; onChange: (value: string) => void }

function Select({ label, value, options, onChange }: SelectProps) {
  return (
    <label className="select">
      <span>{label}</span>
      <select value={value} onChange={(event) => onChange(event.target.value)}>
        {options.map(([option, text]) => <option key={option} value={option}>{text}</option>)}
      </select>
    </label>
  )
}
