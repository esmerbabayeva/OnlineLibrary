import { useState } from 'react'
import { useTranslation } from 'react-i18next'
import { CategoryIcon } from '../../components/CategoryIcon'
import { ErrorState, SkeletonRows } from '../../components/states'
import { Button } from '../../components/ui'
import { api } from '../../lib/api'
import { useCatalog, useCatalogAction, useCategories, useNameOf, type Category } from '../../lib/catalog'
import { pastel } from '../../lib/colors'

export function InterestsSection() {
  const { t } = useTranslation()
  const categories = useCategories()
  const interests = useCatalog<string[]>('/me/interests')
  const failed = [categories, interests].find((query) => query.isError)

  return (
    <section className="panel" id="interests">
      <h2>{t('interests.title')}</h2>
      <p className="field-hint">{t('interests.lead')}</p>
      {failed ? <ErrorState error={failed.error} onRetry={() => failed.refetch()} />
        : categories.data && interests.data ? <InterestChoice categories={categories.data} saved={interests.data} />
          : <SkeletonRows count={2} />}
    </section>
  )
}

function InterestChoice({ categories, saved }: { categories: Category[]; saved: string[] }) {
  const { t } = useTranslation()
  const nameOf = useNameOf()
  const [chosen, setChosen] = useState(saved)
  const save = useCatalogAction<string[]>(
    (categoryIds) => api('/me/interests', { method: 'PUT', body: { categoryIds } }), () => t('interests.saved'), () => {})
  const isChanged = chosen.length !== saved.length || chosen.some((id) => !saved.includes(id))

  return (
    <>
      <fieldset className="interests">
        <legend className="visually-hidden">{t('interests.title')}</legend>
        {categories.map((category, index) => (
          <label key={category.id} style={pastel(index)}>
            <input type="checkbox" checked={chosen.includes(category.id)}
              onChange={({ target }) => setChosen(target.checked ? [...chosen, category.id] : chosen.filter((id) => id !== category.id))} />
            <CategoryIcon name={category.icon} />{nameOf(category)}
          </label>
        ))}
      </fieldset>
      <Button pending={save.isPending} disabled={!isChanged} onClick={() => save.mutate(chosen)}>{t('common.save')}</Button>
    </>
  )
}
