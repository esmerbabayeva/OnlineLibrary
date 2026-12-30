import { useState } from 'react'
import { useTranslation } from 'react-i18next'
import { SearchBox, Select } from '../../components/filters'
import { Pagination } from '../../components/Pagination'
import { ReasonDialog } from '../../components/ReasonDialog'
import { RequestRow } from '../../components/RequestRow'
import { EmptyState, ErrorState, SkeletonRows } from '../../components/states'
import { useToast } from '../../components/toast'
import { Button, PageHeader, type Option } from '../../components/ui'
import { api } from '../../lib/api'
import { useCatalogPage, useCatalogRefresh } from '../../lib/catalog'
import { REQUEST_STATUSES, type BookRequest } from '../../lib/community'
import { usePageTitle } from '../../lib/hooks'
import { useListParams } from '../../lib/useListParams'
import { FulfillDialog } from './FulfillDialog'

export function ManageRequestsPage() {
  const { t } = useTranslation()
  const list = useListParams()
  const requests = useCatalogPage<BookRequest>(`/manage/requests?${list.query}`)
  usePageTitle(t('nav.requests'))

  return (
    <>
      <PageHeader title={t('nav.requests')} lead={requests.data && t('requests.count', { count: requests.data.totalCount })} />
      <div className="filters">
        <SearchBox value={list.get('search')} label={t('books.search')} onSearch={list.search} />
        <Select label={t('manage.status')} value={list.get('status')} onChange={(status) => list.change({ status })}
          options={[['', t('manage.allStatuses')], ...REQUEST_STATUSES.map((status): Option => [status, t(`requestStatus.${status}`)])]} />
      </div>
      {requests.isPending ? <SkeletonRows count={4} />
        : requests.isError ? <ErrorState error={requests.error} onRetry={() => requests.refetch()} />
          : requests.data.items.length === 0 ? (
            <EmptyState title={t(list.query ? 'requests.notFoundTitle' : 'requests.emptyTitle')} text={t(list.query ? 'books.emptyText' : 'requests.emptyText')}>
              {list.query && <Button variant="secondary" onClick={list.clear}>{t('common.clearFilters')}</Button>}
            </EmptyState>
          ) : (
            <>
              <ul className="book-rows" data-stale={requests.isPlaceholderData}>
                {requests.data.items.map((request) => (
                  <RequestRow key={request.id} request={request}>{request.status === 'Open' && <RequestActions request={request} />}</RequestRow>
                ))}
              </ul>
              <Pagination page={requests.data.page} totalPages={requests.data.totalPages} onChange={(page) => list.change({ page: String(page) })} />
            </>
          )}
    </>
  )
}

function RequestActions({ request }: { request: BookRequest }) {
  const { t } = useTranslation()
  const toast = useToast()
  const refresh = useCatalogRefresh()
  const [dialog, setDialog] = useState<'fulfill' | 'decline' | null>(null)
  const close = () => setDialog(null)

  async function decline(reason: string) {
    await api(`/manage/requests/${request.id}/decline`, { method: 'POST', body: { reason } })
    await refresh()
    toast(t('requests.answered'))
  }

  return (
    <>
      <div className="actions">
        <Button onClick={() => setDialog('fulfill')}>{t('requests.found')}</Button>
        <Button variant="danger" onClick={() => setDialog('decline')}>{t('review.reject')}</Button>
      </div>
      {dialog === 'fulfill' && <FulfillDialog request={request} onClose={close} />}
      {dialog === 'decline' && (
        <ReasonDialog danger title={t('requests.declineTitle')} label={t('review.reason')} hint={t('requests.declineHint')} action={t('review.reject')}
          maxLength={1000} onSubmit={decline} onClose={close} />
      )}
    </>
  )
}
