import { useTranslation } from 'react-i18next'
import { Link } from 'react-router'
import { CategoryIcon } from '../../components/CategoryIcon'
import { EmptyState, ErrorState, PageLoader } from '../../components/states'
import { PageHeader } from '../../components/ui'
import { useCategories, useNameOf, type Category } from '../../lib/catalog'
import { usePageTitle } from '../../lib/hooks'

export function CategoriesPage() {
  const { t } = useTranslation()
  const categories = useCategories()
  usePageTitle(t('nav.categories'))

  return (
    <>
      <PageHeader title={t('nav.categories')} lead={t('categories.lead')} />
      {categories.isPending ? <PageLoader />
        : categories.isError ? <ErrorState error={categories.error} onRetry={() => categories.refetch()} />
          : categories.data.length === 0 ? <EmptyState title={t('categories.emptyTitle')} text={t('categories.emptyText')} />
            : <ul className="drawers">{categories.data.map((category) => <Drawer key={category.id} category={category} />)}</ul>}
    </>
  )
}

/** One drawer of a card catalogue. */
function Drawer({ category }: { category: Category }) {
  const { t } = useTranslation()
  const nameOf = useNameOf()
  return (
    <li>
      <Link to={`/categories/${category.slug}`} className="drawer">
        <span className="drawer-label">
          <CategoryIcon name={category.icon} />
          <strong>{nameOf(category)}</strong>
          <span>{t('books.count', { count: category.bookCount })}</span>
        </span>
        <span className="drawer-pull" aria-hidden />
      </Link>
    </li>
  )
}
