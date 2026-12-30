import { BookCheck, BookPlus, BookX, SearchCheck, SearchX, type LucideIcon } from 'lucide-react'
import { useTranslation } from 'react-i18next'
import { Link } from 'react-router'
import { Pagination } from '../components/Pagination'
import { EmptyState, ErrorState, SkeletonRows } from '../components/states'
import { Button, PageHeader } from '../components/ui'
import { linkOf, useMarkRead, useNotifications, useUnreadCount, type NotificationItem, type NotificationType } from '../lib/community'
import { formatDate } from '../lib/format'
import { usePageTitle } from '../lib/hooks'
import { useListParams } from '../lib/useListParams'

const ICONS: Record<NotificationType, LucideIcon> = {
  BookApproved: BookCheck, BookRejected: BookX, NewBook: BookPlus, RequestFulfilled: SearchCheck, RequestDeclined: SearchX,
}

export function NotificationsPage() {
  const { t } = useTranslation()
  const list = useListParams()
  const notifications = useNotifications(list.get('page') || '1')
  const unread = useUnreadCount()
  const markRead = useMarkRead()
  usePageTitle(t('notifications.title'))

  return (
    <>
      <PageHeader title={t('notifications.title')} lead={t('notifications.lead')}>
        {unread > 0 && <Button variant="secondary" pending={markRead.isPending} onClick={() => markRead.mutate(undefined)}>{t('notifications.readAll')}</Button>}
      </PageHeader>
      {notifications.isPending ? <SkeletonRows count={4} />
        : notifications.isError ? <ErrorState error={notifications.error} onRetry={() => notifications.refetch()} />
          : notifications.data.items.length === 0 ? (
            <EmptyState title={t('notifications.emptyTitle')} text={t('notifications.emptyText')}>
              <Link to="/authors" className="button button-primary">{t('authors.all')}</Link>
            </EmptyState>
          ) : (
            <>
              <ul className="notifications">
                {notifications.data.items.map((item) => (
                  <NotificationRow key={item.id} item={item} onOpen={() => item.isRead || markRead.mutate(item.id)} />
                ))}
              </ul>
              <Pagination page={notifications.data.page} totalPages={notifications.data.totalPages} onChange={(page) => list.change({ page: String(page) })} />
            </>
          )}
    </>
  )
}

function NotificationRow({ item, onOpen }: { item: NotificationItem; onOpen: () => void }) {
  const { t, i18n } = useTranslation()
  const Icon = ICONS[item.type]
  return (
    <li>
      <Link to={linkOf(item)} className="notification" data-unread={!item.isRead} onClick={onOpen}>
        <Icon size={24} aria-hidden />
        <span className="notification-text">
          <strong>{t(`notifications.${item.type}`, { title: item.title, author: item.authorName })}</strong>
          {item.reason && <span className="prose">{t('notifications.reason', { reason: item.reason })}</span>}
          <span className="field-hint">{formatDate(item.createdUtc, i18n.language)}</span>
        </span>
        {!item.isRead && <span className="unread-dot"><span className="visually-hidden">{t('notifications.unread')}</span></span>}
      </Link>
    </li>
  )
}
