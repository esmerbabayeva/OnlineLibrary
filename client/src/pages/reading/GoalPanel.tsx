import { motion } from 'framer-motion'
import { useState, type CSSProperties } from 'react'
import { useTranslation } from 'react-i18next'
import { Dialog } from '../../components/Dialog'
import { useToast } from '../../components/toast'
import { Button, Field, FormError } from '../../components/ui'
import { api } from '../../lib/api'
import { useCatalogAction, useCatalogRefresh } from '../../lib/catalog'
import { parseInteger } from '../../lib/format'
import { useForm } from '../../lib/useForm'

const MAX_GOAL = 1000

interface GoalProps { finished: number; target: number | null; isCurrent: boolean }

export function GoalPanel({ finished, target, isCurrent }: GoalProps) {
  const { t } = useTranslation()
  const [isEditing, setIsEditing] = useState(false)
  return (
    <section className="panel goal">
      <div className="goal-text">
        <h2>{t('readingStats.goal')}</h2>
        {target === null ? <p>{t(isCurrent ? 'readingStats.noGoal' : 'readingStats.noPastGoal')}</p> : (
          <>
            <p className="goal-count"><strong>{finished}</strong> / {t('books.count', { count: target })}</p>
            {finished >= target ? <p>{t('readingStats.goalReached')}</p>
              : isCurrent && <p>{t('readingStats.goalLeft', { count: target - finished })}</p>}
          </>
        )}
        {isCurrent && (
          <Button variant={target === null ? 'primary' : 'secondary'} onClick={() => setIsEditing(true)}>
            {t(target === null ? 'readingStats.setGoal' : 'readingStats.changeGoal')}
          </Button>
        )}
      </div>
      {target !== null && <GoalShelf finished={finished} target={target} />}
      {isEditing && <GoalDialog target={target} onClose={() => setIsEditing(false)} />}
    </section>
  )
}

const MAX_SPINES = 40
const SPINE_HEIGHTS = [104, 92, 112, 98, 108, 88, 116, 96]

/** One spine for every book of the goal, filled in as books are finished. */
function GoalShelf({ finished, target }: { finished: number; target: number }) {
  if (target > MAX_SPINES) return <span className="goal-bar" aria-hidden><i style={{ '--share': Math.min(1, finished / target) } as CSSProperties} /></span>
  return (
    <div className="goal-shelf" aria-hidden>
      {Array.from({ length: Math.min(MAX_SPINES, Math.max(target, finished)) }, (_, index) => (
        <span key={index} style={{ height: SPINE_HEIGHTS[index % SPINE_HEIGHTS.length] }}>
          {index < finished && (
            <motion.i initial={{ y: -18, opacity: 0 }} animate={{ y: 0, opacity: 1 }}
              transition={{ delay: index * 0.04, type: 'spring', stiffness: 300, damping: 22 }} />
          )}
        </span>
      ))}
    </div>
  )
}

function GoalDialog({ target, onClose }: { target: number | null; onClose: () => void }) {
  const { t } = useTranslation()
  const toast = useToast()
  const refresh = useCatalogRefresh()
  const remove = useCatalogAction<void>(() => api('/me/reading/goal', { method: 'DELETE' }), () => t('readingStats.goalRemoved'), onClose)
  const { field, formError, pending, onSubmit } = useForm({ targetBooks: target?.toString() ?? '' }, async ({ targetBooks }) => {
    await api('/me/reading/goal', { method: 'PUT', body: { targetBooks: Number(targetBooks) } })
    await refresh()
    toast(t('readingStats.goalSaved'))
    onClose()
  }, ({ targetBooks }) => {
    const books = parseInteger(targetBooks)
    if (books === null || (books && books >= 1 && books <= MAX_GOAL)) return {}
    return { targetBooks: 'readingStats.range' }
  })

  return (
    <Dialog title={t(target === null ? 'readingStats.setGoal' : 'readingStats.changeGoal')} isLocked={pending || remove.isPending} onClose={onClose}>
      <form onSubmit={onSubmit} noValidate>
        <FormError code={formError} />
        <Field label={t('readingStats.howMany')} inputMode="numeric" maxLength={4} autoFocus {...field('targetBooks')} />
        <div className="dialog-actions">
          {target !== null && <Button variant="quiet" pending={remove.isPending} disabled={pending} onClick={() => remove.mutate()}>{t('readingStats.removeGoal')}</Button>}
          <Button variant="secondary" disabled={pending || remove.isPending} onClick={onClose}>{t('common.cancel')}</Button>
          <Button type="submit" pending={pending} disabled={remove.isPending}>{t('common.save')}</Button>
        </div>
      </form>
    </Dialog>
  )
}
