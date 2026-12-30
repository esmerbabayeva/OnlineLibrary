import { useQuery, useQueryClient, useMutation } from '@tanstack/react-query'
import { useCallback, useEffect, useRef } from 'react'
import { useTranslation } from 'react-i18next'
import { useToast } from '../components/toast'
import { translateError } from '../i18n'
import { api, errorCode } from './api'
import { CATALOG, useCatalogAction, type BookListItem, type CategoryRef } from './catalog'
import { readerBookPath, type ReaderBook } from './reader'

export const SHELVES = ['Reading', 'WantToRead', 'Finished'] as const
export type ReadingShelf = (typeof SHELVES)[number]

export interface ReadingPlace { shelf: ReadingShelf | null; lastPage: number | null }

export interface ReadingItem {
  book: BookListItem
  pageCount: number
  lastPage: number | null
  lastReadUtc: string | null
  shelvedUtc: string
}

export interface Note { id: string; page: number; text: string; createdUtc: string; updatedUtc: string | null }

export interface Marks { bookmarks: number[]; notes: Note[] }

export interface ReadingStatistics {
  year: number
  firstYear: number
  currentYear: number
  targetBooks: number | null
  months: { month: number; books: number; pages: number }[]
  categories: { category: CategoryRef; books: number }[]
  wantToRead: number
  reading: number
}

/** A finished book opens at the beginning, any other one where the reader stopped. */
export const startPage = (place: ReadingPlace | null, total: number) =>
  place?.lastPage && place.shelf !== 'Finished' ? Math.min(place.lastPage, total) : 1

/** An empty value takes the book off the lists. */
export function useShelfChange(book: Pick<BookListItem, 'id' | 'title'>) {
  const { t } = useTranslation()
  return useCatalogAction<ReadingShelf | ''>(
    (shelf) => api(`${readerBookPath(book.id)}/shelf`, shelf ? { method: 'PUT', body: { shelf } } : { method: 'DELETE' }),
    (shelf) => t(shelf ? `reading.moved.${shelf}` : 'reading.removed', { name: book.title }),
    () => {},
  )
}

const marksPath = (bookId: string) => `${readerBookPath(bookId)}/marks`

export function useMarks(bookId: string) {
  const path = marksPath(bookId)
  return useQuery({ queryKey: [CATALOG, path], queryFn: ({ signal }) => api<Marks>(path, { signal }) })
}

export function useMarksRefresh(bookId: string) {
  const queryClient = useQueryClient()
  return () => queryClient.invalidateQueries({ queryKey: [CATALOG, marksPath(bookId)] })
}

/** The ribbon appears at once and goes back if the server refuses. */
export function useBookmarkToggle(bookId: string, page: number) {
  const queryClient = useQueryClient()
  const toast = useToast()
  const refresh = useMarksRefresh(bookId)
  const key = [CATALOG, marksPath(bookId)]
  return useMutation({
    mutationFn: (isMarked: boolean) => api(`${readerBookPath(bookId)}/bookmarks/${page}`, { method: isMarked ? 'PUT' : 'DELETE' }),
    onMutate: async (isMarked) => {
      await queryClient.cancelQueries({ queryKey: key })
      const before = queryClient.getQueryData<Marks>(key)
      const others = before?.bookmarks.filter((number) => number !== page) ?? []
      queryClient.setQueryData<Marks>(key, {
        bookmarks: isMarked ? [...others, page].toSorted((first, second) => first - second) : others,
        notes: before?.notes ?? [],
      })
      return before
    },
    onError: (error, _, before) => {
      queryClient.setQueryData(key, before)
      toast(translateError(errorCode(error)), 'error')
    },
    onSettled: refresh,
  })
}

const SETTLE_MS = 1500

/** Remembers a page once the reader stays on it for a moment or leaves from it. */
export function useSavedPage(bookId: string, page: number, start: number) {
  const queryClient = useQueryClient()
  const unsaved = useRef<number | null>(null)
  const hasTurned = useRef(false)

  const save = useCallback(() => {
    const lastPage = unsaved.current
    if (lastPage === null) return
    unsaved.current = null
    queryClient.setQueryData<ReaderBook>([CATALOG, readerBookPath(bookId)], (mine) => mine && {
      ...mine, reading: { shelf: mine.reading?.shelf === 'Finished' ? 'Finished' : 'Reading', lastPage },
    })
    api(`${readerBookPath(bookId)}/progress`, { method: 'PUT', body: { page: lastPage }, keepalive: true })
      .then(() => queryClient.invalidateQueries({ predicate: ({ queryKey }) => String(queryKey[1]).startsWith('/me/reading') }))
      .catch(() => { unsaved.current ??= lastPage })
  }, [bookId, queryClient])

  useEffect(() => {
    // A glance at the first page is not reading yet.
    if (page !== start) hasTurned.current = true
    if (hasTurned.current) unsaved.current = page
    const timer = setTimeout(() => {
      unsaved.current = page
      save()
    }, SETTLE_MS)
    return () => clearTimeout(timer)
  }, [page, start, save])

  useEffect(() => {
    const onHide = () => document.visibilityState === 'hidden' && save()
    document.addEventListener('visibilitychange', onHide)
    return () => {
      document.removeEventListener('visibilitychange', onHide)
      save()
    }
  }, [save])
}
