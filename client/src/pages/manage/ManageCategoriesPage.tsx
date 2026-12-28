import { Plus } from 'lucide-react'
import { useState } from 'react'
import { useTranslation } from 'react-i18next'
import { CATEGORY_ICONS } from '../../components/categoryIcons'
import { CategoryIcon } from '../../components/CategoryIcon'
import { ConfirmDialog } from '../../components/ConfirmDialog'
import { Dialog } from '../../components/Dialog'
import { EmptyState, ErrorState, SkeletonRows } from '../../components/states'
import { useToast } from '../../components/toast'
import { Button, Field, FormError, PageHeader } from '../../components/ui'
import { api } from '../../lib/api'
import { useCatalogAction, useCatalogRefresh, useCategories, useNameOf, type Category } from '../../lib/catalog'
import { parseInteger } from '../../lib/format'
import { pastel } from '../../lib/colors'
import { usePageTitle } from '../../lib/hooks'
import { useForm } from '../../lib/useForm'

export function ManageCategoriesPage() {
  const { t } = useTranslation()
  const nameOf = useNameOf()
  const categories = useCategories()
  const [edited, setEdited] = useState<Category | 'new' | null>(null)
  const [removed, setRemoved] = useState<Category | null>(null)
  const removal = useCatalogAction<Category>(
    (category) => api(`/manage/categories/${category.id}`, { method: 'DELETE' }),
    (category) => t('manage.deleted', { name: nameOf(category) }),
    () => setRemoved(null),
  )
  usePageTitle(t('nav.categories'))
  const nextOrder = Math.max(0, ...(categories.data ?? []).map((category) => category.sortOrder)) + 10

  return (
    <>
      <PageHeader title={t('nav.categories')} lead={t('manage.categoriesLead')}>
        <Button onClick={() => setEdited('new')}><Plus size={18} aria-hidden />{t('manage.newCategory')}</Button>
      </PageHeader>

      {categories.isPending ? <SkeletonRows count={6} />
        : categories.isError ? <ErrorState error={categories.error} onRetry={() => categories.refetch()} />
          : categories.data.length === 0 ? <EmptyState title={t('categories.emptyTitle')} text={t('categories.emptyText')} />
            : <CategoryTable categories={categories.data} onEdit={setEdited} onDelete={setRemoved} />}

      {edited && (
        <CategoryDialog category={edited === 'new' ? undefined : edited} nextOrder={nextOrder} onClose={() => setEdited(null)} />
      )}
      {removed && (
        <ConfirmDialog danger title={t('manage.deleteCategoryTitle')} text={t('manage.deleteCategoryText', { name: nameOf(removed) })}
          action={t('common.delete')} pending={removal.isPending} onConfirm={() => removal.mutate(removed)} onClose={() => setRemoved(null)} />
      )}
    </>
  )
}

interface TableProps { categories: Category[]; onEdit: (category: Category) => void; onDelete: (category: Category) => void }

function CategoryTable({ categories, onEdit, onDelete }: TableProps) {
  const { t } = useTranslation()
  return (
    <table className="table">
      <thead>
        <tr>
          <th>{t('manage.nameAz')}</th><th>{t('manage.nameEn')}</th><th>{t('manage.order')}</th><th>{t('books.title')}</th>
          <th><span className="visually-hidden">{t('users.actions')}</span></th>
        </tr>
      </thead>
      <tbody>
        {categories.map((category, index) => (
          <tr key={category.id}>
            <td><span className="person" style={pastel(index)}><CategoryIcon name={category.icon} /><strong>{category.nameAz}</strong></span></td>
            <td data-label={t('manage.nameEn')}>{category.nameEn}</td>
            <td data-label={t('manage.order')}>{category.sortOrder}</td>
            <td data-label={t('books.title')}>{category.bookCount}</td>
            <td>
              <span className="row-actions">
                <Button variant="quiet" aria-label={`${t('common.edit')}: ${category.nameAz}`} onClick={() => onEdit(category)}>{t('common.edit')}</Button>
                <Button variant="quiet" aria-label={`${t('common.delete')}: ${category.nameAz}`} onClick={() => onDelete(category)}>{t('common.delete')}</Button>
              </span>
            </td>
          </tr>
        ))}
      </tbody>
    </table>
  )
}

function CategoryDialog({ category, nextOrder, onClose }: { category?: Category; nextOrder: number; onClose: () => void }) {
  const { t } = useTranslation()
  const toast = useToast()
  const refresh = useCatalogRefresh()
  const form = useForm(
    {
      nameAz: category?.nameAz ?? '',
      nameEn: category?.nameEn ?? '',
      sortOrder: String(category?.sortOrder ?? nextOrder),
      icon: category?.icon ?? 'book-open',
    },
    async (values) => {
      const body = { ...values, sortOrder: parseInteger(values.sortOrder), rowVersion: category?.rowVersion }
      if (category) await api(`/manage/categories/${category.id}`, { method: 'PUT', body })
      else await api('/manage/categories', { method: 'POST', body })
      await refresh()
      toast(t('manage.saved', { name: values.nameAz.trim() }))
      onClose()
    },
    ({ sortOrder }) => (parseInteger(sortOrder) === undefined ? { sortOrder: 'validation.out_of_range' } : {}),
  )

  return (
    <Dialog title={t(category ? 'manage.editCategory' : 'manage.newCategory')} isLocked={form.pending} onClose={onClose}>
      <form onSubmit={form.onSubmit} noValidate>
        <FormError code={form.formError} />
        <Field label={t('manage.nameAz')} maxLength={60} {...form.field('nameAz')} />
        <Field label={t('manage.nameEn')} maxLength={60} {...form.field('nameEn')} />
        <Field label={t('manage.order')} inputMode="numeric" maxLength={3} hint={t('manage.orderHint')} {...form.field('sortOrder')} />
        <fieldset className="icon-choice">
          <legend>{t('manage.icon')}</legend>
          <div>
            {Object.keys(CATEGORY_ICONS).map((name) => (
              <label key={name} title={name}>
                <input type="radio" name="icon" value={name} aria-label={name} checked={form.values.icon === name}
                  onChange={() => form.setValue('icon', name)} />
                <CategoryIcon name={name} />
              </label>
            ))}
          </div>
        </fieldset>
        <div className="dialog-actions">
          <Button variant="secondary" onClick={onClose} disabled={form.pending}>{t('common.cancel')}</Button>
          <Button type="submit" pending={form.pending}>{t(form.pending ? 'common.saving' : 'common.save')}</Button>
        </div>
      </form>
    </Dialog>
  )
}
