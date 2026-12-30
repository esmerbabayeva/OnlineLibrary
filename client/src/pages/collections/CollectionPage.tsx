import { useMutation } from '@tanstack/react-query'
import { motion } from 'framer-motion'
import { ArrowDown, ArrowUp, Link2, X } from 'lucide-react'
import { useState } from 'react'
import { useTranslation } from 'react-i18next'
import { Link, useNavigate, useParams } from 'react-router'
import { useAuth } from '../../auth/AuthContext'
import { BookShelf } from '../../components/BookShelf'
import { CollectionDialog } from '../../components/CollectionDialog'
import { ConfirmDialog } from '../../components/ConfirmDialog'
import { EmptyState, ErrorState, PageLoader } from '../../components/states'
import { useToast } from '../../components/toast'
import { Button } from '../../components/ui'
import { translateError } from '../../i18n'
import { api, ApiError, errorCode, imageUrl } from '../../lib/api'
import { useCatalog, useCatalogRefresh } from '../../lib/catalog'
import { collectionPath, useCollectionBooks, type CollectionDetails } from '../../lib/collections'
import { formatDate } from '../../lib/format'
import { usePageTitle } from '../../lib/hooks'

export function CollectionPage() {
  const { slug = '' } = useParams()
  const { isLoading } = useAuth()
  // The answer depends on who asks, so the question waits until the reader is known.
  return isLoading ? <PageLoader /> : <LoadedCollection slug={slug} />
}

function LoadedCollection({ slug }: { slug: string }) {
  const { t } = useTranslation()
  const collection = useCatalog<CollectionDetails>(collectionPath(slug))
  usePageTitle(collection.data?.title ?? t('nav.collections'))

  if (collection.isPending) return <PageLoader />
  if (collection.isError) {
    if (!(collection.error instanceof ApiError && collection.error.status === 404)) {
      return <ErrorState error={collection.error} onRetry={() => collection.refetch()} />
    }
    return (
      <EmptyState title={t('collections.notFoundTitle')} text={t('collections.notFoundText')}>
        <Link to="/collections" className="button button-primary">{t('collections.all')}</Link>
      </EmptyState>
    )
  }
  return <CollectionView key={collection.data.id} collection={collection.data} />
}

function CollectionView({ collection }: { collection: CollectionDetails }) {
  const { t, i18n } = useTranslation()
  const [isArranging, setIsArranging] = useState(false)
  const { title, description, owner, isPublic, isMine, updatedUtc, books } = collection

  return (
    <>
      <header className="collection-header">
        <h1>{title}</h1>
        {description && <p className="prose">{description}</p>}
        <p className="collection-facts">
          {t('collections.by', { name: owner })}, {t('books.count', { count: books.length })}, {t('collections.updated', { date: formatDate(updatedUtc, i18n.language) })}
          {isMine && <span className={`stamp ${isPublic ? 'stamp-good' : 'stamp-wait'}`}>{t(isPublic ? 'collections.public' : 'collections.private')}</span>}
        </p>
        <div className="actions">
          {isPublic && <CopyLink />}
          {isMine && <OwnerActions collection={collection} isArranging={isArranging} onArrange={() => setIsArranging(!isArranging)} />}
        </div>
      </header>
      {books.length === 0 ? (
        <EmptyState title={t('collections.emptyTitle')} text={t(isMine ? 'collections.emptyMine' : 'collections.emptyText')}>
          <Link to="/books" className="button button-primary">{t('home.browse')}</Link>
        </EmptyState>
      ) : isMine && isArranging ? <ArrangeList collection={collection} /> : <BookShelf books={books} />}
    </>
  )
}

function CopyLink() {
  const { t } = useTranslation()
  const toast = useToast()

  async function copy() {
    try {
      await navigator.clipboard.writeText(window.location.origin + window.location.pathname)
      toast(t('collections.linkCopied'))
    } catch {
      toast(t('collections.linkNotCopied'), 'error')
    }
  }

  return <Button variant="secondary" onClick={() => void copy()}><Link2 size={18} aria-hidden />{t('collections.copyLink')}</Button>
}

interface OwnerProps { collection: CollectionDetails; isArranging: boolean; onArrange: () => void }

function OwnerActions({ collection, isArranging, onArrange }: OwnerProps) {
  const { t } = useTranslation()
  const navigate = useNavigate()
  const toast = useToast()
  const refresh = useCatalogRefresh()
  const [open, setOpen] = useState<'edit' | 'delete' | null>(null)
  const remove = useMutation({
    mutationFn: () => api(`/me/collections/${collection.id}`, { method: 'DELETE' }),
    onSuccess: async () => {
      toast(t('collections.deleted', { name: collection.title }))
      await navigate('/collections?view=mine')
      await refresh()
    },
    onError: (error) => {
      setOpen(null)
      toast(translateError(errorCode(error)), 'error')
    },
  })

  return (
    <>
      <Button variant="secondary" onClick={() => setOpen('edit')}>{t('common.edit')}</Button>
      {collection.books.length > 0 && (
        <Button variant={isArranging ? 'primary' : 'secondary'} onClick={onArrange}>{t(isArranging ? 'common.done' : 'collections.arrange')}</Button>
      )}
      <Button variant="quiet" onClick={() => setOpen('delete')}>{t('common.delete')}</Button>
      {open === 'edit' && <CollectionDialog collection={collection} onClose={() => setOpen(null)} />}
      {open === 'delete' && (
        <ConfirmDialog title={t('collections.deleteTitle')} text={t('collections.deleteText', { name: collection.title })} action={t('common.delete')} danger
          pending={remove.isPending} onConfirm={() => remove.mutate()} onClose={() => setOpen(null)} />
      )}
    </>
  )
}

function ArrangeList({ collection }: { collection: CollectionDetails }) {
  const { t } = useTranslation()
  const change = useCollectionBooks(collection)
  const last = collection.books.length - 1
  return (
    <ol className="arrange-list">
      {collection.books.map((book, index) => (
        <motion.li key={book.id} layout="position" transition={{ duration: 0.18 }}>
          <img className="thumb" src={imageUrl('covers', book.coverKey)} alt="" />
          <span>
            <strong lang={book.languageCode}>{book.title}</strong>
            <span>{book.authors.map((author) => author.name).join(', ')}</span>
          </span>
          <span className="row-actions">
            {/* The buttons stay focusable at the ends, so the keyboard does not lose its place. */}
            <button type="button" className="icon-button" aria-disabled={index === 0} aria-label={t('collections.moveUp', { name: book.title })}
              onClick={() => index > 0 && change.mutate({ move: book.id, by: -1 })}><ArrowUp size={20} aria-hidden /></button>
            <button type="button" className="icon-button" aria-disabled={index === last} aria-label={t('collections.moveDown', { name: book.title })}
              onClick={() => index < last && change.mutate({ move: book.id, by: 1 })}><ArrowDown size={20} aria-hidden /></button>
            <button type="button" className="icon-button" aria-label={t('collections.takeOut', { name: book.title })}
              onClick={() => change.mutate({ remove: book.id })}><X size={20} aria-hidden /></button>
          </span>
        </motion.li>
      ))}
    </ol>
  )
}
