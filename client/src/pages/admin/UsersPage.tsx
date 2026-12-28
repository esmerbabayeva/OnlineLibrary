import { keepPreviousData, useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { useState } from 'react'
import { useTranslation } from 'react-i18next'
import { useCurrentUser } from '../../auth/AuthContext'
import { Avatar } from '../../components/Avatar'
import { ConfirmDialog } from '../../components/ConfirmDialog'
import { SearchBox, Select } from '../../components/filters'
import { Pagination } from '../../components/Pagination'
import { EmptyState, ErrorState, SkeletonRows } from '../../components/states'
import { useToast } from '../../components/toast'
import { Button, PageHeader, type Option } from '../../components/ui'
import { translateError } from '../../i18n'
import { api, errorCode, type Paged, type Role } from '../../lib/api'
import { formatDate } from '../../lib/format'
import { usePageTitle } from '../../lib/hooks'
import { useListParams } from '../../lib/useListParams'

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
  const list = useListParams()
  const [change, setChange] = useState<Change | null>(null)
  usePageTitle(t('users.title'))

  const users = useQuery({
    queryKey: ['admin-users', list.query],
    queryFn: ({ signal }) => api<Paged<UserRow>>(`/admin/users?${list.query}`, { signal }),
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

  return (
    <>
      <PageHeader title={t('users.title')} lead={users.data && t('users.count', { count: users.data.totalCount })} />

      <div className="filters">
        <SearchBox value={list.get('search')} label={t('users.search')} onSearch={list.search} />
        <Select label={t('users.filterRole')} value={list.get('role')} onChange={(role) => list.change({ role })}
          options={[['', t('users.allRoles')], ...ROLES.map((role): Option => [role, t(`role.${role}`)])]} />
        <Select label={t('users.filterStatus')} value={list.get('isBlocked')} onChange={(isBlocked) => list.change({ isBlocked })}
          options={[['', t('users.allStatuses')], ['false', t('users.active')], ['true', t('users.blocked')]]} />
        <Select label={t('users.sort')} value={list.get('sort') || 'Newest'} onChange={(sort) => list.change({ sort })}
          options={[['Newest', t('users.sortNewest')], ['Oldest', t('users.sortOldest')], ['Name', t('users.sortName')]]} />
      </div>

      {users.isPending ? <SkeletonRows count={6} />
        : users.isError ? <ErrorState error={users.error} onRetry={() => users.refetch()} />
          : users.data.items.length === 0 ? (
            <EmptyState title={t('users.emptyTitle')} text={t('users.emptyText')}>
              <Button variant="secondary" onClick={list.clear}>{t('common.clearFilters')}</Button>
            </EmptyState>
          ) : (
            <>
              <UserTable rows={users.data.items} isStale={users.isPlaceholderData}
                onRole={(user, role) => setChange({ user, role })}
                onBlock={(user) => user.isBlocked ? mutation.mutate({ user, isBlocked: false }) : setChange({ user, isBlocked: true })} />
              <Pagination page={users.data.page} totalPages={users.data.totalPages} onChange={(page) => list.change({ page: String(page) })} />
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
