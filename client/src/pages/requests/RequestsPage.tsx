import { useState } from 'react'
import { useTranslation } from 'react-i18next'
import { Link } from 'react-router'
import { ConfirmDialog } from '../../components/ConfirmDialog'
import { SearchBox } from '../../components/filters'
import { Pagination } from '../../components/Pagination'
import { RequestRow } from '../../components/RequestRow'
import { EmptyState, ErrorState, SkeletonRows } from '../../components/states'
import { Button, PageHeader } from '../../components/ui'
import { api } from '../../lib/api'
import { useCatalogAction, useCatalogPage } from '../../lib/catalog'
import type { BookRequest } from '../../lib/community'
import { usePageTitle } from '../../lib/hooks'
import { useListParams } from '../../lib/useListParams'
import { RequestDialog } from './RequestDialog'

export function RequestsPage() {
  const { t } = useTranslation()
  const list = useListParams()
  const isOpenList = list.get('view') === 'open'
  // A search without results brings its text here.
  const wanted = list.get('title')
  const [isAsking, setIsAsking] = useState(!!wanted)
  usePageTitle(t('nav.requests'))

  function stopAsking() {
    setIsAsking(false)
    if (wanted) list.change({ title: '' }, true)
  }

  return (
    <>
      <PageHeader title={t('nav.requests')} lead={t('requests.lead')}>
        <Button onClick={() => setIsAsking(true)}>{t('requests.new')}</Button>
      </PageHeader>
      <nav className="tabs" aria-label={t('nav.requests')}>
        <Link to="?" aria-current={isOpenList ? undefined : 'page'}>{t('requests.mine')}</Link>
        <Link to="?view=open" aria-current={isOpenList ? 'page' : undefined}>{t('requests.open')}</Link>
      </nav>
      <RequestList key={String(isOpenList)} isOpenList={isOpenList} />
      {isAsking && <RequestDialog title={wanted} onClose={stopAsking} />}
    </>
  )
}

function RequestList({ isOpenList }: { isOpenList: boolean }) {
  const { t } = useTranslation()
  const list = useListParams()
  const [search, page] = [list.get('search'), list.get('page') || '1']
  const requests = useCatalogPage<BookRequest>(`${isOpenList ? '' : '/me'}/requests?${new URLSearchParams({ search, page })}`)
  const [removed, setRemoved] = useState<BookRequest | null>(null)
  const removal = useCatalogAction<BookRequest>(
    (request) => api(`/me/requests/${request.id}`, { method: 'DELETE' }),
    (request) => t('requests.withdrawn', { name: request.title }),
    () => setRemoved(null),
  )

  return (
    <>
      {(search || !!requests.data?.totalCount) && (
        <div className="filters"><SearchBox value={search} label={t('books.search')} onSearch={list.search} /></div>
      )}
      {requests.isPending ? <SkeletonRows count={3} />
        : requests.isError ? <ErrorState error={requests.error} onRetry={() => requests.refetch()} />
          : requests.data.items.length > 0 ? (
            <>
              {isOpenList && <p className="request-hint">{t('requests.openHint')} <Link to="/upload">{t('nav.upload')}</Link></p>}
              <ul className="book-rows" data-stale={requests.isPlaceholderData}>
                {requests.data.items.map((request) => (
                  <RequestRow key={request.id} request={request}>
                    {!isOpenList && request.status === 'Open' && <Button variant="quiet" onClick={() => setRemoved(request)}>{t('requests.withdraw')}</Button>}
                  </RequestRow>
                ))}
              </ul>
              <Pagination page={requests.data.page} totalPages={requests.data.totalPages} onChange={(next) => list.change({ page: String(next) })} />
            </>
          ) : search ? (
            <EmptyState title={t('requests.notFoundTitle')} text={t('books.emptyText')}>
              <Button variant="secondary" onClick={() => list.search('')}>{t('common.clearFilters')}</Button>
            </EmptyState>
          ) : <EmptyState title={t(isOpenList ? 'requests.noneOpen' : 'requests.noneMine')} text={t(isOpenList ? 'requests.noneOpenText' : 'requests.noneMineText')} />}
      {removed && (
        <ConfirmDialog danger title={t('requests.withdrawTitle')} text={t('requests.withdrawText', { name: removed.title })}
          action={t('requests.withdraw')} pending={removal.isPending} onConfirm={() => removal.mutate(removed)} onClose={() => setRemoved(null)} />
      )}
    </>
  )
}
