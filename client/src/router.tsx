import type { ComponentType } from 'react'
import { createBrowserRouter, type RouteObject } from 'react-router'
import { GuestOnly, RequireAuth } from './auth/guards'
import { PageLoader } from './components/states'
import { AdminLayout, AuthLayout, ManagerLayout, ReaderLayout } from './layouts'
import { ForgotPasswordPage, LoginPage, RegisterPage, ResetPasswordPage } from './pages/account/AuthPages'
import { BookPage } from './pages/catalog/BookPage'
import { BooksPage, CategoryPage } from './pages/catalog/BooksPage'
import { HomePage } from './pages/HomePage'
import { CrashPage, NotFoundPage } from './pages/StatusPages'

/** Loads the code of a page when it is first opened. */
const lazyPage = (path: string, load: () => Promise<ComponentType>): RouteObject => ({ path, lazy: async () => ({ Component: await load() }) })

const staffSections = (): RouteObject[] => [
  lazyPage('pending', async () => (await import('./pages/manage/PendingPage')).PendingPage),
  lazyPage('pending/:id', async () => (await import('./pages/manage/ReviewPage')).ReviewPage),
  lazyPage('books', async () => (await import('./pages/manage/ManageBooksPage')).ManageBooksPage),
  lazyPage('books/:id', async () => (await import('./pages/manage/BookFormPage')).BookFormPage),
  lazyPage('authors', async () => (await import('./pages/manage/ManageAuthorsPage')).ManageAuthorsPage),
  lazyPage('authors/new', async () => (await import('./pages/manage/AuthorFormPage')).NewAuthorPage),
  lazyPage('authors/:id', async () => (await import('./pages/manage/AuthorFormPage')).AuthorFormPage),
  lazyPage('categories', async () => (await import('./pages/manage/ManageCategoriesPage')).ManageCategoriesPage),
  lazyPage('reviews', async () => (await import('./pages/manage/ManageReviewsPage')).ManageReviewsPage),
  lazyPage('reports', async () => (await import('./pages/manage/ReportsPage')).ReportsPage),
  lazyPage('requests', async () => (await import('./pages/manage/ManageRequestsPage')).ManageRequestsPage),
]

export const router = createBrowserRouter([
  {
    errorElement: <main className="standalone"><CrashPage /></main>,
    hydrateFallbackElement: <PageLoader />,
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
        children: [
          {
            element: <ManagerLayout />,
            children: [lazyPage('', async () => (await import('./pages/manager/OverviewPage')).OverviewPage), ...staffSections()],
          },
        ],
      },
      {
        path: 'admin',
        element: <RequireAuth roles={['Admin']} />,
        children: [
          {
            element: <AdminLayout />,
            children: [
              lazyPage('', async () => (await import('./pages/admin/StatisticsPage')).StatisticsPage),
              lazyPage('users', async () => (await import('./pages/admin/UsersPage')).UsersPage),
              ...staffSections(),
            ],
          },
        ],
      },
      {
        element: <RequireAuth />,
        children: [lazyPage('books/:slug/read', async () => (await import('./pages/reader/ReadPage')).ReadPage)],
      },
      {
        element: <ReaderLayout />,
        children: [
          { index: true, element: <HomePage /> },
          { path: 'books', element: <BooksPage /> },
          { path: 'books/:slug', element: <BookPage /> },
          { path: 'categories/:slug', element: <CategoryPage /> },
          lazyPage('categories', async () => (await import('./pages/catalog/CategoriesPage')).CategoriesPage),
          lazyPage('authors', async () => (await import('./pages/catalog/AuthorsPage')).AuthorsPage),
          lazyPage('authors/:slug', async () => (await import('./pages/catalog/AuthorPage')).AuthorPage),
          lazyPage('collections', async () => (await import('./pages/collections/CollectionsPage')).CollectionsPage),
          lazyPage('collections/:slug', async () => (await import('./pages/collections/CollectionPage')).CollectionPage),
          {
            element: <RequireAuth />,
            children: [
              lazyPage('reading', async () => (await import('./pages/reading/ReadingListsPage')).ReadingListsPage),
              lazyPage('reading/statistics', async () => (await import('./pages/reading/ReadingStatisticsPage')).ReadingStatisticsPage),
              lazyPage('favorites', async () => (await import('./pages/FavoritesPage')).FavoritesPage),
              lazyPage('upload', async () => (await import('./pages/uploads/UploadPages')).UploadPage),
              lazyPage('my-uploads', async () => (await import('./pages/uploads/MyUploadsPage')).MyUploadsPage),
              lazyPage('my-uploads/:id', async () => (await import('./pages/uploads/UploadPages')).EditUploadPage),
              lazyPage('requests', async () => (await import('./pages/requests/RequestsPage')).RequestsPage),
              lazyPage('notifications', async () => (await import('./pages/NotificationsPage')).NotificationsPage),
              lazyPage('profile', async () => (await import('./pages/account/ProfilePage')).ProfilePage),
            ],
          },
          { path: '*', element: <NotFoundPage /> },
        ],
      },
    ],
  },
])
