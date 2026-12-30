import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { useLocation, useNavigate } from 'react-router'
import { useAuth } from '../auth/AuthContext'
import { useToast } from '../components/toast'
import { translateError } from '../i18n'
import { api, download, errorCode } from './api'
import { CATALOG, useCatalogRefresh, type BookDetails } from './catalog'
import type { ReadingPlace } from './reading'

export interface Reviewer { fullName: string; avatarKey: string | null }

export interface ReviewItem { id: string; user: Reviewer; rating: number; text: string; createdUtc: string }

export interface OwnReview { id: string; rating: number; text: string | null; isHidden: boolean }

export interface ReaderBook { isFavorite: boolean; review: OwnReview | null; reading: ReadingPlace | null }

export const REPORT_TYPES = ['Copyright', 'WrongInfo', 'BrokenFile'] as const
export type ReportType = (typeof REPORT_TYPES)[number]

export const readerBookPath = (bookId: string) => `/me/books/${bookId}`

export function useReaderBook(bookId: string, refetchOnMount: boolean | 'always' = true) {
  const { user } = useAuth()
  const path = readerBookPath(bookId)
  return useQuery({ queryKey: [CATALOG, path], queryFn: ({ signal }) => api<ReaderBook>(path, { signal }), enabled: !!user, refetchOnMount })
}

/** Sends a guest to the login page and brings them back to the same book. */
export function useSignedIn() {
  const { user } = useAuth()
  const { pathname } = useLocation()
  const navigate = useNavigate()
  return (action: () => void) => () => (user ? action() : void navigate('/login', { state: { from: pathname } }))
}

/** The heart answers at once and turns back if the server refuses. */
export function useFavoriteToggle(bookId: string) {
  const queryClient = useQueryClient()
  const toast = useToast()
  const refresh = useCatalogRefresh()
  const key = [CATALOG, readerBookPath(bookId)]
  return useMutation({
    mutationFn: (isFavorite: boolean) => api(`${readerBookPath(bookId)}/favorite`, { method: isFavorite ? 'PUT' : 'DELETE' }),
    onMutate: async (isFavorite) => {
      await queryClient.cancelQueries({ queryKey: key })
      const before = queryClient.getQueryData<ReaderBook>(key)
      queryClient.setQueryData<ReaderBook>(key, { review: null, reading: null, ...before, isFavorite })
      return before
    },
    onError: (error, _, before) => {
      queryClient.setQueryData(key, before)
      toast(translateError(errorCode(error)), 'error')
    },
    onSettled: refresh,
  })
}

export function useBookDownload(book: BookDetails) {
  const toast = useToast()
  const refresh = useCatalogRefresh()
  return useMutation({
    mutationFn: async () => saveFile(await download(`/books/${book.id}/download`), `${book.title}.pdf`),
    onSuccess: () => void refresh(),
    onError: (error) => toast(translateError(errorCode(error)), 'error'),
  })
}

function saveFile(file: Blob, name: string) {
  const url = URL.createObjectURL(file)
  const link = Object.assign(document.createElement('a'), { href: url, download: name })
  link.click()
  // The browser needs a moment to take the file over.
  setTimeout(() => URL.revokeObjectURL(url), 60_000)
}
