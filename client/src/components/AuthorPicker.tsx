import { Plus, X } from 'lucide-react'
import { useId, useState, type KeyboardEvent } from 'react'
import { useTranslation } from 'react-i18next'
import { Link } from 'react-router'
import { translateError } from '../i18n'
import { useCatalogPage, useStaffBase, type AuthorListItem, type PickedAuthor } from '../lib/catalog'
import { SearchBox } from './filters'

interface Props {
  name: string
  authors: PickedAuthor[]
  error?: string
  onChange: (authors: PickedAuthor[]) => void
  /** Readers may add a name that is not in the catalogue; the staff create the author instead. */
  canSuggest?: boolean
}

const same = (first: string, second: string) => first.toLocaleLowerCase('az') === second.toLocaleLowerCase('az')

export function AuthorPicker({ name, authors, error, onChange, canSuggest = false }: Props) {
  const { t } = useTranslation()
  const labelId = useId()
  const base = useStaffBase()
  const [search, setSearch] = useState('')
  const query = new URLSearchParams({ search, pageSize: '8' })
  const found = useCatalogPage<AuthorListItem>(`${canSuggest ? '' : '/manage'}/authors?${query}`, search !== '')
  const isReady = search !== '' && !found.isPending && !found.isPlaceholderData
  const results = isReady ? (found.data?.items ?? []).filter((author) => !authors.some((chosen) => chosen.id === author.id)) : []
  const isNewName = [...(found.data?.items ?? []).map((author) => author.fullName), ...authors.map((author) => author.name)]
    .every((known) => !same(known, search))
  const suggestion = canSuggest && isReady && search.length > 1 && isNewName ? search : null

  function choose(author: PickedAuthor) {
    onChange([...authors, author])
    setSearch('')
  }

  const chooseFound = ({ id, fullName }: AuthorListItem) => choose({ id, name: fullName, isApproved: true })
  const suggest = (newName: string) => choose({ name: newName, isApproved: false })

  function onKeyDown(event: KeyboardEvent) {
    if (event.key !== 'Enter' || !(event.target instanceof HTMLInputElement)) return
    event.preventDefault()
    if (results.length > 0) chooseFound(results[0])
    else if (suggestion) suggest(suggestion)
  }

  return (
    <div className="field" role="group" aria-labelledby={labelId} onKeyDown={onKeyDown}>
      <span id={labelId} className="field-label">{t('manage.authors')}</span>
      {authors.length > 0 && (
        <ul className="chips">
          {authors.map((author) => (
            <li key={author.id ?? author.name}>
              {author.name}
              {author.isApproved === false && <small>{t('upload.newAuthor')}</small>}
              <button type="button" aria-label={t('manage.removeAuthor', { name: author.name })}
                onClick={() => onChange(authors.filter((item) => item !== author))}>
                <X size={16} aria-hidden />
              </button>
            </li>
          ))}
        </ul>
      )}
      <SearchBox name={name} value={search} label={t('manage.findAuthor')} onSearch={setSearch} />
      {isReady && (
        <div className="picker-results">
          {results.map((author) => (
            <button key={author.id} type="button" onClick={() => chooseFound(author)}>{author.fullName}</button>
          ))}
          {suggestion && (
            <button type="button" className="picker-suggestion" onClick={() => suggest(suggestion)}>
              <Plus size={16} aria-hidden />{t('upload.suggestAuthor', { name: suggestion })}
            </button>
          )}
          {!canSuggest && results.length === 0 && (
            <p>{t('authors.emptyTitle')}. <Link to={`${base}/authors/new`} target="_blank">{t('manage.newAuthor')}</Link></p>
          )}
        </div>
      )}
      <p className={error ? 'field-error' : 'field-hint'}>{error ? translateError(error) : t(canSuggest ? 'upload.authorsHint' : 'manage.authorsHint')}</p>
    </div>
  )
}
