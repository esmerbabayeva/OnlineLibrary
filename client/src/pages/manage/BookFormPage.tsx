import { useState } from 'react'
import { useTranslation } from 'react-i18next'
import { Link, useNavigate, useParams } from 'react-router'
import { BookCover } from '../../components/BookCover'
import { BookFields } from '../../components/BookFields'
import { ImageUploader } from '../../components/ImageUploader'
import { ErrorState, PageLoader } from '../../components/states'
import { useToast } from '../../components/toast'
import { Button, FormError, PageHeader } from '../../components/ui'
import { api } from '../../lib/api'
import { bookErrors, bookValues } from '../../lib/bookForm'
import { useCatalogRefresh, useEditable, useStaffBase, type ManagedBook, type ReviewedBook } from '../../lib/catalog'
import { parseInteger } from '../../lib/format'
import { usePageTitle } from '../../lib/hooks'
import { useForm } from '../../lib/useForm'

export function BookFormPage() {
  const { t } = useTranslation()
  const { id = '' } = useParams()
  const book = useEditable<ReviewedBook>(`/manage/books/${id}`)
  usePageTitle(t('manage.editBook'))

  if (book.isPending) return <PageLoader />
  if (book.isError) return <ErrorState error={book.error} onRetry={() => book.refetch()} />
  return (
    <>
      <PageHeader title={t('manage.editBook')} />
      {book.data.hiddenReason && <section className="reason"><h2>{t('uploads.hiddenReason')}</h2>{book.data.hiddenReason}</section>}
      <div className="edit-layout">
        <CoverPanel book={book.data} />
        <BookForm key={id} book={book.data} />
      </div>
    </>
  )
}

function CoverPanel({ book }: { book: ManagedBook }) {
  const { t } = useTranslation()
  const toast = useToast()
  const refresh = useCatalogRefresh()

  async function onUpload(body: FormData) {
    await api(`/manage/books/${book.id}/cover`, { method: 'PUT', body })
    await refresh()
    toast(t('manage.coverSaved'))
  }

  return (
    <section className="panel edit-image">
      <h2>{t('manage.cover')}</h2>
      <BookCover coverKey={book.coverKey} />
      <ImageUploader label={t('manage.chooseCover')} onUpload={onUpload} />
    </section>
  )
}

function BookForm({ book }: { book: ManagedBook }) {
  const { t } = useTranslation()
  const base = useStaffBase()
  const navigate = useNavigate()
  const toast = useToast()
  const refresh = useCatalogRefresh()
  const [authors, setAuthors] = useState(book.authors)
  const back = book.status === 'Pending' ? `${base}/pending/${book.id}` : `${base}/books`

  const form = useForm(
    bookValues(book),
    async ({ title, description, categoryId, languageCode, publishedYear }) => {
      const body = {
        title,
        description,
        categoryId,
        languageCode,
        authorIds: authors.map((author) => author.id),
        publishedYear: parseInteger(publishedYear),
        rowVersion: book.rowVersion,
      }
      await api(`/manage/books/${book.id}`, { method: 'PUT', body })
      void refresh()
      toast(t('manage.saved', { name: title.trim() }))
      await navigate(back)
    },
    (values) => bookErrors(values, authors),
    ['publishedYear'],
  )

  return (
    <section className="panel">
      <form onSubmit={form.onSubmit} noValidate>
        <BookFields form={form} authors={authors} onAuthors={setAuthors} />
        <FormError code={form.formError} />
        <div className="actions">
          <Button type="submit" pending={form.pending}>{t(form.pending ? 'common.saving' : 'common.save')}</Button>
          <Link to={back} className="button button-secondary">{t('common.cancel')}</Link>
        </div>
      </form>
    </section>
  )
}
