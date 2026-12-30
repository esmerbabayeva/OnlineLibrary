import { useState } from 'react'
import { useTranslation } from 'react-i18next'
import { Dialog } from '../../components/Dialog'
import { ErrorState, SkeletonRows } from '../../components/states'
import { Button, Field, FormError } from '../../components/ui'
import { api } from '../../lib/api'
import { useCatalog, useCatalogRefresh, type BookDetails } from '../../lib/catalog'
import { choicesPath, useCollectionToggle, type CollectionChoice } from '../../lib/collections'
import { useForm } from '../../lib/useForm'

/** Puts the book into the reader's collections, old and new. */
export function CollectDialog({ book, onClose }: { book: BookDetails; onClose: () => void }) {
  const { t } = useTranslation()
  const [created, setCreated] = useState('')
  const refresh = useCatalogRefresh()
  const choices = useCatalog<CollectionChoice[]>(choicesPath(book.id))
  const toggle = useCollectionToggle(book.id)
  const form = useForm({ title: '' }, async ({ title }, reset) => {
    await api('/me/collections', { method: 'POST', body: { title: title.trim(), bookId: book.id } })
    reset()
    await refresh()
    setCreated(title.trim())
  })

  return (
    <Dialog title={t('collections.collect')} isLocked={form.pending} onClose={onClose}>
      <p lang={book.languageCode}>{book.title}</p>
      {choices.isPending ? <SkeletonRows count={2} />
        : choices.isError ? <ErrorState error={choices.error} onRetry={() => choices.refetch()} />
          : choices.data.length > 0 && (
            <ul className="collect-list">
              {choices.data.map(({ id, title, isPublic, hasBook }) => (
                <li key={id}>
                  <label className="check-box">
                    <input type="checkbox" checked={hasBook} onChange={(event) => toggle.mutate({ id, hasBook: event.target.checked })} />
                    <span>{title}<small>{t(isPublic ? 'collections.public' : 'collections.private')}</small></span>
                  </label>
                </li>
              ))}
            </ul>
          )}
      <form className="collect-new" onSubmit={form.onSubmit} noValidate>
        <FormError code={form.formError} />
        <Field label={t('collections.new')} maxLength={100} {...form.field('title')} />
        <Button type="submit" variant="secondary" pending={form.pending}>{t('collections.createAndAdd')}</Button>
        {/* A toast would stay behind the open dialog. */}
        <p role="status" className="field-hint">{created && t('collections.createdWithBook', { name: created })}</p>
      </form>
      <div className="dialog-actions"><Button disabled={form.pending} onClick={onClose}>{t('common.done')}</Button></div>
    </Dialog>
  )
}
