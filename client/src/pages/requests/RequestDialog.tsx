import { useTranslation } from 'react-i18next'
import { Link } from 'react-router'
import { Dialog } from '../../components/Dialog'
import { useToast } from '../../components/toast'
import { Button, Field, FormError, TextAreaField } from '../../components/ui'
import { api } from '../../lib/api'
import { useCatalogPage, useCatalogRefresh, type BookListItem } from '../../lib/catalog'
import { useSettled } from '../../lib/hooks'
import { useForm } from '../../lib/useForm'

export function RequestDialog({ title, onClose }: { title: string; onClose: () => void }) {
  const { t } = useTranslation()
  const toast = useToast()
  const refresh = useCatalogRefresh()
  const form = useForm({ title, authorName: '', note: '' }, async (body) => {
    await api('/me/requests', { method: 'POST', body })
    await refresh()
    toast(t('requests.sent'))
    onClose()
  }, undefined, ['authorName', 'note'])

  return (
    <Dialog title={t('requests.new')} isLocked={form.pending} onClose={onClose}>
      <form onSubmit={form.onSubmit} noValidate>
        <Field label={t('manage.bookTitle')} maxLength={250} {...form.field('title')} />
        <MatchingBooks title={form.values.title} />
        <Field label={t('requests.author')} hint={t('requests.authorHint')} maxLength={150} {...form.field('authorName')} />
        <TextAreaField label={t('requests.note')} hint={t('requests.noteHint')} rows={3} maxLength={1000} {...form.field('note')} />
        <FormError code={form.formError} />
        <div className="dialog-actions">
          <Button variant="secondary" disabled={form.pending} onClick={onClose}>{t('common.cancel')}</Button>
          <Button type="submit" pending={form.pending}>{t('requests.send')}</Button>
        </div>
      </form>
    </Dialog>
  )
}

/** A reader may ask for a book that is already on the shelf under a slightly different name. */
function MatchingBooks({ title }: { title: string }) {
  const { t } = useTranslation()
  const search = useSettled(title.trim(), 400)
  const isLongEnough = search.length > 2
  const books = useCatalogPage<BookListItem>(`/books?${new URLSearchParams({ search, pageSize: '3' })}`, isLongEnough)
  const found = isLongEnough ? (books.data?.items ?? []) : []

  return (
    <div className="matching-books" role="status">
      {found.length > 0 && (
        <>
          <p>{t('requests.maybeHere')}</p>
          <ul>
            {found.map((book) => (
              <li key={book.id}><Link to={`/books/${book.slug}`}>{book.title}</Link>, {book.authors.map((author) => author.name).join(', ')}</li>
            ))}
          </ul>
        </>
      )}
    </div>
  )
}
