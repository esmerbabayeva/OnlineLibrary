import {
  BookMarked, BookOpen, BookPlus, BookUp, ChartColumn, Flag, Heart, Home, LayoutDashboard, Library, LibraryBig, MessageSquareText, PenTool, Stamp, Tags,
  Upload, UserRound, UsersRound, type LucideIcon,
} from 'lucide-react'
import type { ParseKeys } from 'i18next'
import type { CSSProperties } from 'react'
import type { StaffSummary } from '../lib/moderation'

export interface NavItem {
  to: string
  label: ParseKeys
  icon: LucideIcon
  end?: boolean
  /** Work that waits in this section. */
  count?: number
  /** Ready-made texts, because category names come from the database. */
  children?: { to: string; text: string; color?: CSSProperties }[]
}

export const readerNav: NavItem[] = [
  { to: '/', label: 'nav.home', icon: Home, end: true },
  { to: '/books', label: 'nav.books', icon: BookOpen },
  { to: '/categories', label: 'nav.categories', icon: Tags },
  { to: '/authors', label: 'nav.authors', icon: PenTool },
  { to: '/collections', label: 'nav.collections', icon: Library },
  { to: '/reading', label: 'nav.readingLists', icon: BookMarked, end: true },
  { to: '/reading/statistics', label: 'nav.readingStatistics', icon: ChartColumn },
  { to: '/favorites', label: 'nav.favorites', icon: Heart },
  { to: '/upload', label: 'nav.upload', icon: Upload },
  { to: '/my-uploads', label: 'nav.myUploads', icon: BookUp },
  { to: '/requests', label: 'nav.requests', icon: BookPlus },
  { to: '/profile', label: 'nav.profile', icon: UserRound },
]

const staffNav = (base: string): NavItem[] => [
  { to: base, label: 'nav.overview', icon: LayoutDashboard, end: true },
  { to: `${base}/pending`, label: 'nav.pending', icon: Stamp },
  { to: `${base}/books`, label: 'nav.books', icon: LibraryBig },
  { to: `${base}/authors`, label: 'nav.authors', icon: PenTool },
  { to: `${base}/categories`, label: 'nav.categories', icon: Tags },
  { to: `${base}/reviews`, label: 'nav.reviews', icon: MessageSquareText },
  { to: `${base}/reports`, label: 'nav.reports', icon: Flag },
  { to: `${base}/requests`, label: 'nav.requests', icon: BookPlus },
]

export const managerNav = staffNav('/manager')

export const adminNav: NavItem[] = [
  ...staffNav('/admin'),
  { to: '/admin/users', label: 'nav.users', icon: UsersRound },
]

export function withCounts(items: NavItem[], { pendingBooks, openReports, openRequests }: StaffSummary): NavItem[] {
  const counts: Partial<Record<ParseKeys, number>> = { 'nav.pending': pendingBooks, 'nav.reports': openReports, 'nav.requests': openRequests }
  return items.map((item) => ({ ...item, count: counts[item.label] }))
}
