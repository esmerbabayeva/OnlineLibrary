import { useMutation, useQueryClient } from '@tanstack/react-query'
import { useToast } from '../components/toast'
import { translateError } from '../i18n'
import { api, errorCode } from './api'
import { CATALOG, useCatalogRefresh, type BookListItem } from './catalog'

export interface CollectionListItem {
  id: string
  slug: string
  title: string
  description: string | null
  owner: string
  isPublic: boolean
  bookCount: number
  /** The first few books, enough to draw the collection. */
  coverKeys: string[]
}

export interface CollectionDetails extends Omit<CollectionListItem, 'bookCount' | 'coverKeys'> {
  isMine: boolean
  updatedUtc: string
  books: BookListItem[]
}

/** One of the reader's collections, seen from the page of a book. */
export interface CollectionChoice { id: string; slug: string; title: string; isPublic: boolean; hasBook: boolean }

export const collectionPath = (slug: string) => `/collections/${encodeURIComponent(slug)}`

export const choicesPath = (bookId: string) => `/me/books/${bookId}/collections`

/** Shows a change at once and sends the changes of one group one after another, so quick clicks do not collide on the server. */
function useQueuedChange<TData, TChange>(
  path: string, group: string, send: (change: TChange) => Promise<unknown>, apply: (data: TData, change: TChange) => TData,
) {
  const queryClient = useQueryClient()
  const toast = useToast()
  const refresh = useCatalogRefresh()
  const mutationKey = ['collections', group]
  return useMutation({
    mutationKey,
    scope: { id: mutationKey.join(':') },
    mutationFn: send,
    onMutate: async (change: TChange) => {
      await queryClient.cancelQueries({ queryKey: [CATALOG, path] })
      queryClient.setQueryData<TData>([CATALOG, path], (data) => data && apply(data, change))
    },
    onError: (error) => toast(translateError(errorCode(error)), 'error'),
    // Only the last change of the queue brings the saved state back, or the screen would jump between them.
    onSettled: () => (queryClient.isMutating({ mutationKey }) === 1 ? refresh() : undefined),
  })
}

export type BooksChange = { move: string; by: -1 | 1 } | { remove: string }

function changeBooks(books: BookListItem[], change: BooksChange): BookListItem[] {
  if ('remove' in change) return books.filter((book) => book.id !== change.remove)
  const from = books.findIndex((book) => book.id === change.move)
  const to = from + change.by
  if (from < 0 || to < 0 || to >= books.length) return books
  return books.map((book, index) => (index === from ? books[to] : index === to ? books[from] : book))
}

export function useCollectionBooks({ id, slug }: Pick<CollectionDetails, 'id' | 'slug'>) {
  const queryClient = useQueryClient()
  const path = collectionPath(slug)
  return useQueuedChange<CollectionDetails, BooksChange>(
    path, id,
    (change) => {
      if ('remove' in change) return api(`/me/collections/${id}/books/${change.remove}`, { method: 'DELETE' })
      const bookIds = queryClient.getQueryData<CollectionDetails>([CATALOG, path])?.books.map((book) => book.id) ?? []
      return api(`/me/collections/${id}/order`, { method: 'PUT', body: { bookIds } })
    },
    (collection, change) => ({ ...collection, books: changeBooks(collection.books, change) }),
  )
}

export const useCollectionToggle = (bookId: string) => useQueuedChange<CollectionChoice[], Pick<CollectionChoice, 'id' | 'hasBook'>>(
  choicesPath(bookId), bookId,
  ({ id, hasBook }) => api(`/me/collections/${id}/books/${bookId}`, { method: hasBook ? 'PUT' : 'DELETE' }),
  (choices, { id, hasBook }) => choices.map((choice) => (choice.id === id ? { ...choice, hasBook } : choice)),
)
