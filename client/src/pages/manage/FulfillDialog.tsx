import { useState } from 'react'
import { useTranslation } from 'react-i18next'
import { Link } from 'react-router'
import { BookCover } from '../../components/BookCover'
import { Dialog } from '../../components/Dialog'
import { SearchBox } from '../../components/filters'
import { useToast } from '../../components/toast'
import { Button, FormError } from '../../components/ui'
import { api, errorCode } from '../../lib/api'
import { useCatalogPage, useCatalogRefresh, type BookListItem } from '../../lib/catalog'
import type { BookRequest } from '../../lib/community'
import { useForm } from '../../lib/useForm'

/** Answers a request with a book that readers can already open. */
export function FulfillDialog({ request, onClose }: { request: BookRequest; onClose: () => void }) {
  const { t } = useTranslation()
  const toast = useToast()
  const refresh = useCatalogRefresh()
  const [search, setSearch] = useState(request.title)
  const books = useCatalogPage<BookListItem>(`/books?${new URLSearchParams({ search, pageSize: '5' })}`)
  const form = useForm({ bookId: '' }, async (body) => {
    await api(`/manage/requests/${request.id}/fulfill`, { method: 'POST', body })
    await refresh()
    toast(t('requests.answered'))
    onClose()
  })

  const { error, ...choice } = form.field('bookId')

  return (
    <Dialog title={t('requests.foundTitle')} isLocked={form.pending} onClose={onClose}>
      <p>{t('requests.foundText', { name: request.title })}</p>
      <form onSubmit={form.onSubmit} noValidate>
        <SearchBox value={search} label={t('books.search')} onSearch={setSearch} />
        <fieldset className="book-choice" data-stale={books.isPlaceholderData}>
          <legend className="visually-hidden">{t('requests.choose')}</legend>
          {books.data?.items.map((book) => (
            <label key={book.id}>
              <input type="radio" {...choice} value={book.id} checked={choice.value === book.id} />
              <BookCover coverKey={book.coverKey} />
              <span><strong>{book.title}</strong><span>{book.authors.map((author) => author.name).join(', ')}</span></span>
            </label>
          ))}
          {books.data?.items.length === 0 && <p>{t('requests.noBook')} <Link to="/upload" target="_blank">{t('nav.upload')}</Link></p>}
          {books.isError && <FormError code={errorCode(books.error)} />}
        </fieldset>
        <FormError code={error ? 'request.book_required' : form.formError} />
        <div className="dialog-actions">
          <Button variant="secondary" disabled={form.pending} onClick={onClose}>{t('common.cancel')}</Button>
          <Button type="submit" pending={form.pending}>{t('requests.answer')}</Button>
        </div>
      </form>
    </Dialog>
  )
}
