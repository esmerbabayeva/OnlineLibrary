import { api } from './api'
import { useCatalog, useCatalogAction, type BookListItem, type CategoryRef } from './catalog'
import type { ReportType, Reviewer } from './reader'
import { useTranslation } from 'react-i18next'

export interface StaffSummary { pendingBooks: number; openReports: number; openRequests: number }

export interface ManagedReview {
  id: string
  user: Reviewer
  book: Pick<BookListItem, 'slug' | 'title' | 'coverKey'>
  rating: number
  text: string | null
  isHidden: boolean
  createdUtc: string
}

export const REPORT_STATUSES = ['Open', 'Resolved', 'Dismissed'] as const
export type ReportStatus = (typeof REPORT_STATUSES)[number]

export interface Report {
  id: string
  book: Pick<BookListItem, 'id' | 'slug' | 'title' | 'coverKey'> & { isHidden: boolean }
  type: ReportType
  description: string
  reporter: string
  status: ReportStatus
  createdUtc: string
  closedBy: string | null
  closedUtc: string | null
  note: string | null
}

export interface MonthlyActivity { month: string; newUsers: number; newBooks: number; downloads: number }

export interface Statistics {
  totals: {
    books: number
    pendingBooks: number
    hiddenBooks: number
    authors: number
    users: number
    blockedUsers: number
    downloads: number
    favorites: number
    reviews: number
    openReports: number
    storageBytes: number
  }
  months: MonthlyActivity[]
  categories: { category: CategoryRef; books: number; downloads: number }[]
  popularBooks: { slug: string; title: string; downloads: number }[]
}

const NOTHING: StaffSummary = { pendingBooks: 0, openReports: 0, openRequests: 0 }

export const useStaffSummary = () => useCatalog<StaffSummary>('/manage/summary').data ?? NOTHING

export function useUnhideBook() {
  const { t } = useTranslation()
  return useCatalogAction<{ id: string; title: string }>(
    (book) => api(`/manage/books/${book.id}/unhide`, { method: 'POST' }), (book) => t('visibility.shown', { name: book.title }), () => {})
}
