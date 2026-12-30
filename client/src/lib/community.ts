import { useMutation, useQuery } from '@tanstack/react-query'
import { useAuth } from '../auth/AuthContext'
import { api, type Paged } from './api'
import { CATALOG, useCatalogRefresh, type BookListItem } from './catalog'

export type NotificationType = 'BookApproved' | 'BookRejected' | 'NewBook' | 'RequestFulfilled' | 'RequestDeclined'

export interface NotificationItem {
  id: string
  type: NotificationType
  title: string
  bookSlug: string | null
  bookId: string | null
  authorName: string | null
  reason: string | null
  createdUtc: string
  isRead: boolean
}

export const REQUEST_STATUSES = ['Open', 'Fulfilled', 'Declined'] as const
export type RequestStatus = (typeof REQUEST_STATUSES)[number]

export interface BookRequest {
  id: string
  title: string
  authorName: string | null
  note: string | null
  status: RequestStatus
  createdUtc: string
  book: Pick<BookListItem, 'slug' | 'title' | 'coverKey'> | null
  reason: string | null
  answeredUtc: string | null
  /** The names reach only the staff. */
  requester: string | null
  answeredBy: string | null
}

const NOTIFICATIONS = '/me/notifications'
const CHECK_EVERY_MS = 60_000

export function useUnreadCount(): number {
  const { user } = useAuth()
  const path = `${NOTIFICATIONS}/unread-count`
  const unread = useQuery({
    queryKey: [CATALOG, path],
    queryFn: ({ signal }) => api<{ count: number }>(path, { signal }),
    enabled: !!user,
    refetchInterval: CHECK_EVERY_MS,
  })
  return user ? (unread.data?.count ?? 0) : 0
}

export function useNotifications(page: string) {
  const path = `${NOTIFICATIONS}?page=${page}`
  return useQuery({
    queryKey: [CATALOG, path],
    queryFn: ({ signal }) => api<Paged<NotificationItem>>(path, { signal }),
    refetchOnMount: 'always',
    refetchInterval: CHECK_EVERY_MS,
  })
}

/** Without an id every notification becomes read. */
export function useMarkRead() {
  const refresh = useCatalogRefresh()
  return useMutation({
    mutationFn: (id?: string) => api(`${NOTIFICATIONS}/${id ? `${id}/` : ''}read`, { method: 'PUT' }),
    onSettled: refresh,
  })
}

export function linkOf({ type, bookSlug, bookId }: NotificationItem): string {
  if (type === 'BookRejected') return `/my-uploads/${bookId}`
  return bookSlug ? `/books/${bookSlug}` : '/requests'
}
