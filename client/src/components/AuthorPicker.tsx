import { X } from 'lucide-react'
import { useId, useState, type KeyboardEvent } from 'react'
import { useTranslation } from 'react-i18next'
import { Link } from 'react-router'
import { translateError } from '../i18n'
import { useCatalogPage, useStaffBase, type AuthorListItem, type AuthorRef } from '../lib/catalog'
import { SearchBox } from './filters'

interface Props { name: string; authors: AuthorRef[]; error?: string; onChange: (authors: AuthorRef[]) => void }

export function AuthorPicker({ name, authors, error, onChange }: Props) {
  const { t } = useTranslation()
  const labelId = useId()
  const base = useStaffBase()
  const [search, setSearch] = useState('')
  const found = useCatalogPage<AuthorListItem>(`/manage/authors?${new URLSearchParams({ search, pageSize: '8' })}`, search !== '')
  const isChosen = (id: string) => authors.some((author) => author.id === id)
  const results = (search && found.data?.items.filter((author) => !isChosen(author.id))) || []

  function choose({ id, slug, fullName }: AuthorListItem) {
    onChange([...authors, { id, slug, name: fullName }])
    setSearch('')
  }

  function onKeyDown(event: KeyboardEvent) {
    if (event.key !== 'Enter' || !(event.target instanceof HTMLInputElement)) return
    event.preventDefault()
    if (results.length > 0) choose(results[0])
  }

  return (
    <div className="field" role="group" aria-labelledby={labelId} onKeyDown={onKeyDown}>
      <span id={labelId} className="field-label">{t('manage.authors')}</span>
      {authors.length > 0 && (
        <ul className="chips">
          {authors.map((author) => (
            <li key={author.id}>
              {author.name}
              <button type="button" aria-label={t('manage.removeAuthor', { name: author.name })}
                onClick={() => onChange(authors.filter((item) => item.id !== author.id))}>
                <X size={16} aria-hidden />
              </button>
            </li>
          ))}
        </ul>
      )}
      <SearchBox name={name} value={search} label={t('manage.findAuthor')} onSearch={setSearch} />
      {search && !found.isPending && !found.isPlaceholderData && (
        <div className="picker-results">
          {results.map((author) => (
            <button key={author.id} type="button" onClick={() => choose(author)}>{author.fullName}</button>
          ))}
          {results.length === 0 && (
            <p>{t('authors.emptyTitle')}. <Link to={`${base}/authors/new`} target="_blank">{t('manage.newAuthor')}</Link></p>
          )}
        </div>
      )}
      <p className={error ? 'field-error' : 'field-hint'}>{error ? translateError(error) : t('manage.authorsHint')}</p>
    </div>
  )
}
