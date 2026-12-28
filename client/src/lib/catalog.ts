import { keepPreviousData, useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { useTranslation } from 'react-i18next'
import { useLocation } from 'react-router'
import { useToast } from '../components/toast'
import { translateError } from '../i18n'
import { api, errorCode, type Paged } from './api'

export interface Named { nameAz: string; nameEn: string }
export interface CategoryRef extends Named { slug: string }
export interface Category extends CategoryRef { id: string; icon: string; sortOrder: number; bookCount: number; rowVersion: string }

export interface AuthorRef { id: string; slug: string; name: string }

export interface AuthorListItem {
  id: string
  slug: string
  fullName: string
  photoKey: string | null
  countryCode: string | null
  birthYear: number | null
  deathYear: number | null
  isApproved: boolean
  bookCount: number
}

export interface Author extends Omit<AuthorListItem, 'isApproved'> {
  bioAz: string | null
  bioEn: string | null
  birthMonth: number | null
  birthDay: number | null
  deathMonth: number | null
  deathDay: number | null
  rowVersion: string
}

export const BOOK_LANGUAGES = ['az', 'en', 'tr', 'ru', 'de', 'fr', 'es', 'it', 'fa', 'ar', 'ka', 'uk'] as const
export type BookLanguage = (typeof BOOK_LANGUAGES)[number]

export interface BookListItem {
  id: string
  slug: string
  title: string
  authors: AuthorRef[]
  coverKey: string
  category: CategoryRef
  languageCode: BookLanguage
  publishedYear: number | null
  ratingAverage: number
  ratingCount: number
  downloadCount: number
}

export interface BookDetails extends BookListItem {
  description: string
  pageCount: number
  pdfSizeBytes: number
  uploadedBy: string
  approvedUtc: string
}

export const BOOK_STATUSES = ['Pending', 'Approved', 'Rejected'] as const
export type BookStatus = (typeof BOOK_STATUSES)[number]

export interface ManagedBookListItem extends Pick<BookListItem, 'id' | 'slug' | 'title' | 'authors' | 'coverKey' | 'category'> {
  status: BookStatus
  isHidden: boolean
  uploadedBy: string
  createdUtc: string
}

/** An author without an id is a new name typed by the uploader. */
export interface PickedAuthor { id?: string; name: string; isApproved?: boolean }

export interface ManagedBook {
  id: string
  title: string
  description: string
  authors: PickedAuthor[]
  coverKey: string
  categoryId: string
  languageCode: BookLanguage
  publishedYear: number | null
  pageCount: number
  pdfSizeBytes: number
  status: BookStatus
  rowVersion: string
}

export type ModerationAction = 'Submitted' | 'Approved' | 'Rejected' | 'Resubmitted' | 'Hidden' | 'Unhidden'

export interface ReviewedBook extends ManagedBook {
  category: CategoryRef
  uploadedBy: string
  rightsConfirmedUtc: string
  createdUtc: string
  history: { action: ModerationAction; actor: string; reason: string | null; createdUtc: string }[]
}

export interface UploadDetails extends ManagedBook { rejectionReason: string | null }

export interface UploadListItem extends Pick<BookListItem, 'id' | 'slug' | 'title' | 'coverKey' | 'category'> {
  authors: PickedAuthor[]
  status: BookStatus
  rejectionReason: string | null
  isHidden: boolean
  hiddenReason: string | null
  createdUtc: string
}

export interface BookFilters { languages: BookLanguage[]; minYear: number | null; maxYear: number | null }

/** Every catalogue query starts with this key, so one change refreshes all lists and counts. */
export const CATALOG = 'catalog'

export function useCatalog<T>(path: string) {
  return useQuery({ queryKey: [CATALOG, path], queryFn: ({ signal }) => api<T>(path, { signal }) })
}

/** Keeps the previous page on screen while the next one loads. */
export function useCatalogPage<T>(path: string, enabled = true) {
  return useQuery({
    queryKey: [CATALOG, path],
    queryFn: ({ signal }) => api<Paged<T>>(path, { signal }),
    placeholderData: keepPreviousData,
    enabled,
  })
}

/** Only the number is needed, so the page holds one book. */
export const usePendingCount = () =>
  useCatalog<Paged<ManagedBookListItem>>('/manage/books?status=Pending&pageSize=1').data?.totalCount ?? 0

export const useCategories = () => useCatalog<Category[]>('/categories')

/** A form keeps the version it was opened with, so data under it must not change by itself. */
export function useEditable<T>(path: string) {
  return useQuery({
    queryKey: [CATALOG, path],
    queryFn: ({ signal }) => api<T>(path, { signal }),
    staleTime: Infinity,
    gcTime: 0,
    refetchOnWindowFocus: false,
    refetchOnReconnect: false,
  })
}

export function useCatalogRefresh() {
  const queryClient = useQueryClient()
  return () => queryClient.invalidateQueries({ queryKey: [CATALOG] })
}

/** Runs a change that has no form of its own, such as a deletion, and reports the result. */
export function useCatalogAction<T>(run: (value: T) => Promise<unknown>, doneText: (value: T) => string, onSettled: () => void) {
  const toast = useToast()
  const refresh = useCatalogRefresh()
  return useMutation({
    mutationFn: run,
    onSuccess: (_, value) => toast(doneText(value)),
    onError: (error) => toast(translateError(errorCode(error)), 'error'),
    onSettled: () => {
      onSettled()
      return refresh()
    },
  })
}

export function useNameOf() {
  const { i18n } = useTranslation()
  return (named: Named) => (i18n.language === 'en' ? named.nameEn : named.nameAz)
}

/** Managers and admins share the same pages under their own layout. */
export const useStaffBase = () => (useLocation().pathname.startsWith('/admin') ? '/admin' : '/manager')
