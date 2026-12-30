import { useState } from 'react'
import { useTranslation } from 'react-i18next'
import { Link } from 'react-router'
import { useAuth } from '../../auth/AuthContext'
import { BookCover } from '../../components/BookCover'
import { CollectionDialog } from '../../components/CollectionDialog'
import { SearchBox } from '../../components/filters'
import { Pagination } from '../../components/Pagination'
import { EmptyState, ErrorState, SkeletonRows } from '../../components/states'
import { Button, PageHeader } from '../../components/ui'
import { useCatalogPage } from '../../lib/catalog'
import type { CollectionListItem } from '../../lib/collections'
import { usePageTitle } from '../../lib/hooks'
import { useSignedIn } from '../../lib/reader'
import { useListParams } from '../../lib/useListParams'

export function CollectionsPage() {
  const { t } = useTranslation()
  const { user, isLoading } = useAuth()
  const signedIn = useSignedIn()
  const list = useListParams()
  const [isCreating, setIsCreating] = useState(false)
  const isMine = !!user && list.get('view') === 'mine'
  usePageTitle(t('nav.collections'))

  return (
    <>
      <PageHeader title={t('nav.collections')} lead={t('collections.lead')}>
        <Button onClick={signedIn(() => setIsCreating(true))}>{t('collections.new')}</Button>
      </PageHeader>
      {user && (
        <nav className="tabs" aria-label={t('nav.collections')}>
          <Link to="?" aria-current={isMine ? undefined : 'page'}>{t('collections.shared')}</Link>
          <Link to="?view=mine" aria-current={isMine ? 'page' : undefined}>{t('collections.mine')}</Link>
        </nav>
      )}
      {isLoading ? <SkeletonRows count={4} /> : <CollectionList key={String(isMine)} isMine={isMine} />}
      {isCreating && <CollectionDialog onClose={() => setIsCreating(false)} />}
    </>
  )
}

function CollectionList({ isMine }: { isMine: boolean }) {
  const { t } = useTranslation()
  const list = useListParams()
  const [search, page] = [list.get('search'), list.get('page') || '1']
  const collections = useCatalogPage<CollectionListItem>(
    `${isMine ? '/me' : ''}/collections?${new URLSearchParams({ search, page, pageSize: '12' })}`)

  return (
    <>
      {(search || !!collections.data?.totalCount) && (
        <div className="filters"><SearchBox value={search} label={t('collections.search')} onSearch={list.search} /></div>
      )}
      {collections.isPending ? <SkeletonRows count={4} />
        : collections.isError ? <ErrorState error={collections.error} onRetry={() => collections.refetch()} />
          : collections.data.items.length > 0 ? (
            <>
              <ul className="collections" data-stale={collections.isPlaceholderData}>
                {collections.data.items.map((collection) => <CollectionCard key={collection.id} collection={collection} isMine={isMine} />)}
              </ul>
              <Pagination page={collections.data.page} totalPages={collections.data.totalPages} onChange={(next) => list.change({ page: String(next) })} />
            </>
          ) : search ? (
            <EmptyState title={t('collections.notFoundTitle')} text={t('books.emptyText')}>
              <Button variant="secondary" onClick={() => list.search('')}>{t('common.clearFilters')}</Button>
            </EmptyState>
          ) : <EmptyState title={t(isMine ? 'collections.noneMine' : 'collections.noneShared')} text={t('collections.noneText')} />}
    </>
  )
}

function CollectionCard({ collection, isMine }: { collection: CollectionListItem; isMine: boolean }) {
  const { t } = useTranslation()
  const { slug, title, description, owner, isPublic, bookCount, coverKeys } = collection
  return (
    <li>
      <Link to={`/collections/${slug}`} className="collection-card">
        <span className="collection-shelf">{coverKeys.map((key) => <BookCover key={key} coverKey={key} />)}</span>
        <strong>{title}</strong>
        {description && <span className="collection-about">{description}</span>}
        <span>{t('books.count', { count: bookCount })}{!isMine && `, ${owner}`}</span>
        {isMine && <span className={`stamp ${isPublic ? 'stamp-good' : 'stamp-wait'}`}>{t(isPublic ? 'collections.public' : 'collections.private')}</span>}
      </Link>
    </li>
  )
}
