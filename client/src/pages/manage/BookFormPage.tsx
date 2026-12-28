import { useState } from 'react'
import { useTranslation } from 'react-i18next'
import { Link, useNavigate, useParams } from 'react-router'
import { AuthorPicker } from '../../components/AuthorPicker'
import { BookCover } from '../../components/BookCover'
import { ImageUploader } from '../../components/ImageUploader'
import { ErrorState, PageLoader } from '../../components/states'
import { useToast } from '../../components/toast'
import { Button, Field, FormError, PageHeader, SelectField, TextAreaField, type Option } from '../../components/ui'
import { api } from '../../lib/api'
import {
  BOOK_LANGUAGES, useCatalogRefresh, useCategories, useEditable, useNameOf, useStaffBase, type AuthorRef, type ManagedBook,
} from '../../lib/catalog'
import { parseInteger } from '../../lib/format'
import { usePageTitle } from '../../lib/hooks'
import { useForm } from '../../lib/useForm'

export function BookFormPage() {
  const { t } = useTranslation()
  const { id = '' } = useParams()
  const book = useEditable<ManagedBook>(`/manage/books/${id}`)
  usePageTitle(t('manage.editBook'))

  if (book.isPending) return <PageLoader />
  if (book.isError) return <ErrorState error={book.error} onRetry={() => book.refetch()} />
  return (
    <>
      <PageHeader title={t('manage.editBook')} />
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
  const nameOf = useNameOf()
  const base = useStaffBase()
  const navigate = useNavigate()
  const toast = useToast()
  const refresh = useCatalogRefresh()
  const { data: categories = [] } = useCategories()
  const [authors, setAuthors] = useState<AuthorRef[]>(book.authors)

  const form = useForm(
    {
      title: book.title,
      authorIds: joinIds(book.authors),
      description: book.description,
      categoryId: book.categoryId,
      languageCode: book.languageCode as string,
      publishedYear: String(book.publishedYear ?? ''),
    },
    async (values) => {
      const body = {
        ...values,
        authorIds: authors.map((author) => author.id),
        publishedYear: parseInteger(values.publishedYear),
        rowVersion: book.rowVersion,
      }
      await api(`/manage/books/${book.id}`, { method: 'PUT', body })
      void refresh()
      toast(t('manage.saved', { name: values.title.trim() }))
      await navigate(`${base}/books`)
    },
    ({ authorIds, publishedYear }) => ({
      authorIds: authorIds ? undefined : 'validation.author_required',
      publishedYear: parseInteger(publishedYear) === undefined ? 'validation.year' : undefined,
    }),
    ['publishedYear'],
  )

  function onAuthors(next: AuthorRef[]) {
    setAuthors(next)
    form.setValue('authorIds', joinIds(next))
  }

  return (
    <section className="panel">
      <form onSubmit={form.onSubmit} noValidate>
        <FormError code={form.formError} />
        <Field label={t('manage.bookTitle')} maxLength={250} {...form.field('title')} />
        <AuthorPicker name="authorIds" authors={authors} error={form.field('authorIds').error} onChange={onAuthors} />
        <TextAreaField label={t('manage.description')} rows={7} maxLength={4000} {...form.field('description')} />
        <div className="field-row">
          <SelectField label={t('books.category')} options={categories.map((item): Option => [item.id, nameOf(item)])} {...form.field('categoryId')} />
          <SelectField label={t('books.language')} options={BOOK_LANGUAGES.map((code): Option => [code, t(`bookLanguage.${code}`)])}
            {...form.field('languageCode')} />
          <Field label={t('book.published')} inputMode="numeric" hint={t('manage.yearHint')} {...form.field('publishedYear')} />
        </div>
        <div className="actions">
          <Button type="submit" pending={form.pending}>{t(form.pending ? 'common.saving' : 'common.save')}</Button>
          <Link to={`${base}/books`} className="button button-secondary">{t('common.cancel')}</Link>
        </div>
      </form>
    </section>
  )
}

const joinIds = (authors: AuthorRef[]) => authors.map((author) => author.id).join(',')
