import { useTranslation } from 'react-i18next'
import { authorNames, type BookValues } from '../lib/bookForm'
import { BOOK_LANGUAGES, useCategories, useNameOf, type PickedAuthor } from '../lib/catalog'
import type { FormFields } from '../lib/useForm'
import { AuthorPicker } from './AuthorPicker'
import { Field, SelectField, TextAreaField, type Option } from './ui'

interface Props {
  form: FormFields<keyof BookValues>
  authors: PickedAuthor[]
  onAuthors: (authors: PickedAuthor[]) => void
  canSuggest?: boolean
}

/** The description of a book, shared by the uploader and the staff. */
export function BookFields({ form, authors, onAuthors, canSuggest }: Props) {
  const { t } = useTranslation()
  const nameOf = useNameOf()
  const { data: categories = [] } = useCategories()
  const category = form.field('categoryId')
  const categoryOptions = categories.map((item): Option => [item.id, nameOf(item)])

  function changeAuthors(next: PickedAuthor[]) {
    onAuthors(next)
    form.setValue('authors', authorNames(next))
  }

  return (
    <>
      <Field label={t('manage.bookTitle')} maxLength={250} {...form.field('title')} />
      <AuthorPicker name="authors" authors={authors} error={form.field('authors').error} onChange={changeAuthors} canSuggest={canSuggest} />
      <TextAreaField label={t('manage.description')} rows={7} maxLength={4000} {...form.field('description')} />
      <div className="field-row">
        <SelectField label={t('books.category')} {...category}
          options={category.value ? categoryOptions : [['', t('common.choose')], ...categoryOptions]} />
        <SelectField label={t('books.language')} options={BOOK_LANGUAGES.map((code): Option => [code, t(`bookLanguage.${code}`)])}
          {...form.field('languageCode')} />
        <Field label={t('book.published')} inputMode="numeric" hint={t('manage.yearHint')} {...form.field('publishedYear')} />
      </div>
    </>
  )
}
