import { useTranslation } from 'react-i18next'
import { useNavigate } from 'react-router'
import { api } from '../lib/api'
import { useCatalogRefresh } from '../lib/catalog'
import type { CollectionChoice, CollectionDetails } from '../lib/collections'
import { useForm } from '../lib/useForm'
import { Dialog } from './Dialog'
import { useToast } from './toast'
import { Button, Field, FormError, TextAreaField } from './ui'

/** Makes a new collection and opens it, or edits the given one. */
export function CollectionDialog({ collection, onClose }: { collection?: CollectionDetails; onClose: () => void }) {
  const { t } = useTranslation()
  const navigate = useNavigate()
  const toast = useToast()
  const refresh = useCatalogRefresh()
  const form = useForm(
    { title: collection?.title ?? '', description: collection?.description ?? '', isPublic: collection?.isPublic ? 'true' : '' },
    async ({ title, description, isPublic }) => {
      const body = { title: title.trim(), description: description.trim() || null, isPublic: isPublic !== '' }
      if (!collection) {
        const { slug } = await api<CollectionChoice>('/me/collections', { method: 'POST', body })
        void refresh()
        return navigate(`/collections/${slug}`)
      }
      await api(`/me/collections/${collection.id}`, { method: 'PUT', body })
      await refresh()
      toast(t('collections.saved'))
      onClose()
    },
    undefined,
    ['description', 'isPublic'],
  )

  return (
    <Dialog title={t(collection ? 'collections.edit' : 'collections.new')} isLocked={form.pending} onClose={onClose}>
      <form onSubmit={form.onSubmit} noValidate>
        <FormError code={form.formError} />
        <Field label={t('collections.name')} maxLength={100} autoFocus {...form.field('title')} />
        <TextAreaField label={t('collections.description')} maxLength={1000} {...form.field('description')} />
        <div className="field">
          <label className="check-box">
            <input type="checkbox" name="isPublic" checked={form.values.isPublic !== ''} aria-describedby="public-hint"
              onChange={(event) => form.setValue('isPublic', event.target.checked ? 'true' : '')} />
            <span>{t('collections.makePublic')}</span>
          </label>
          <p id="public-hint" className="field-hint">{t('collections.publicHint')}</p>
        </div>
        <div className="dialog-actions">
          <Button variant="secondary" disabled={form.pending} onClick={onClose}>{t('common.cancel')}</Button>
          <Button type="submit" pending={form.pending}>{t(collection ? 'common.save' : 'collections.create')}</Button>
        </div>
      </form>
    </Dialog>
  )
}
