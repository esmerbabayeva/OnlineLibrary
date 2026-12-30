import { useTranslation } from 'react-i18next'
import type { BookListItem } from '../lib/catalog'
import { SHELVES, useShelfChange, type ReadingShelf } from '../lib/reading'
import { Options } from './ui'

/** A book is on one reading list at a time. */
export function ShelfSelect({ book, shelf }: { book: Pick<BookListItem, 'id' | 'title'>; shelf: ReadingShelf | null }) {
  const { t } = useTranslation()
  const move = useShelfChange(book)
  return (
    <span className="select shelf-select">
      <select aria-label={t('reading.list', { name: book.title })} value={move.isPending ? move.variables : shelf ?? ''} disabled={move.isPending}
        onChange={(event) => move.mutate(event.target.value as ReadingShelf | '')}>
        <Options options={[['', t(shelf ? 'reading.remove' : 'reading.add')], ...SHELVES.map((name): [string, string] => [name, t(`reading.shelf.${name}`)])]} />
      </select>
    </span>
  )
}
