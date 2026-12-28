import type { ManagedBook, PickedAuthor } from './catalog'
import { parseInteger } from './format'
import type { FormErrors } from './useForm'

const MAX_AUTHORS = 10

/** The authors themselves live outside the form; their names stand for them here, so an empty list counts as an empty field. */
export type BookValues = Record<'title' | 'authors' | 'description' | 'categoryId' | 'languageCode' | 'publishedYear', string>

export const authorNames = (authors: PickedAuthor[]) => authors.map((author) => author.name).join(', ')

export const bookValues = (book?: ManagedBook): BookValues => ({
  title: book?.title ?? '',
  authors: authorNames(book?.authors ?? []),
  description: book?.description ?? '',
  categoryId: book?.categoryId ?? '',
  languageCode: book?.languageCode ?? 'az',
  publishedYear: String(book?.publishedYear ?? ''),
})

export const bookErrors = ({ authors, publishedYear }: BookValues, picked: PickedAuthor[]): FormErrors<BookValues> => ({
  authors: !authors ? 'validation.author_required' : picked.length > MAX_AUTHORS ? 'validation.too_many_authors' : undefined,
  publishedYear: parseInteger(publishedYear) === undefined ? 'validation.year' : undefined,
})
