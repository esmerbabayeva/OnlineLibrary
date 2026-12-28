import type { ParseKeys } from 'i18next'
import { createBrowserRouter, type RouteObject } from 'react-router'
import { GuestOnly, RequireAuth } from './auth/guards'
import { AdminLayout, AuthLayout, ManagerLayout, ReaderLayout } from './layouts'
import { ForgotPasswordPage, LoginPage, RegisterPage, ResetPasswordPage } from './pages/account/AuthPages'
import { ProfilePage } from './pages/account/ProfilePage'
import { UsersPage } from './pages/admin/UsersPage'
import { HomePage } from './pages/HomePage'
import { AdminOverviewPage, ManagerOverviewPage } from './pages/manager/OverviewPages'
import { ComingSoonPage, CrashPage, NotFoundPage } from './pages/StatusPages'

const soon = (path: string, section: ParseKeys): RouteObject => ({ path, element: <ComingSoonPage key={section} section={section} /> })

const staffSections = (): RouteObject[] => [
  soon('pending', 'nav.pending'),
  soon('books', 'nav.books'),
  soon('authors', 'nav.authors'),
  soon('categories', 'nav.categories'),
  soon('reviews', 'nav.reviews'),
  soon('reports', 'nav.reports'),
]

export const router = createBrowserRouter([
  {
    errorElement: <main className="standalone"><CrashPage /></main>,
    children: [
      {
        element: <AuthLayout />,
        children: [
          {
            element: <GuestOnly />,
            children: [
              { path: 'login', element: <LoginPage /> },
              { path: 'register', element: <RegisterPage /> },
            ],
          },
          { path: 'forgot-password', element: <ForgotPasswordPage /> },
          { path: 'reset-password', element: <ResetPasswordPage /> },
        ],
      },
      {
        path: 'manager',
        element: <RequireAuth roles={['Manager', 'Admin']} />,
        children: [{ element: <ManagerLayout />, children: [{ index: true, element: <ManagerOverviewPage /> }, ...staffSections()] }],
      },
      {
        path: 'admin',
        element: <RequireAuth roles={['Admin']} />,
        children: [
          {
            element: <AdminLayout />,
            children: [
              { index: true, element: <AdminOverviewPage /> },
              { path: 'users', element: <UsersPage /> },
              ...staffSections(),
            ],
          },
        ],
      },
      {
        element: <ReaderLayout />,
        children: [
          { index: true, element: <HomePage /> },
          soon('books', 'nav.books'),
          soon('categories', 'nav.categories'),
          soon('authors', 'nav.authors'),
          {
            element: <RequireAuth />,
            children: [
              soon('favorites', 'nav.favorites'),
              soon('upload', 'nav.upload'),
              soon('my-uploads', 'nav.myUploads'),
              { path: 'profile', element: <ProfilePage /> },
            ],
          },
          { path: '*', element: <NotFoundPage /> },
        ],
      },
    ],
  },
])
