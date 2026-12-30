import type { UseQueryResult } from '@tanstack/react-query'
import { Pencil, Trash2, X } from 'lucide-react'
import { useState } from 'react'
import { useTranslation } from 'react-i18next'
import { ConfirmDialog } from '../../components/ConfirmDialog'
import { ErrorState, SkeletonRows } from '../../components/states'
import { Button, FormError, TextAreaField } from '../../components/ui'
import { api } from '../../lib/api'
import { useCatalogAction } from '../../lib/catalog'
import { formatDate } from '../../lib/format'
import { readerBookPath } from '../../lib/reader'
import { useMarksRefresh, type Marks, type Note } from '../../lib/reading'
import { useForm } from '../../lib/useForm'

interface PanelProps {
  bookId: string
  page: number
  marks: UseQueryResult<Marks>
  onOpen: (page: number) => void
  onClose: () => void
}

export function MarksPanel({ bookId, page, marks, onOpen, onClose }: PanelProps) {
  const { t } = useTranslation()
  return (
    <aside className="marks" aria-labelledby="marks-title">
      <header>
        <h2 id="marks-title">{t('reader.marks')}</h2>
        <button type="button" className="icon-button" aria-label={t('common.close')} title={t('common.close')} onClick={onClose}><X size={20} aria-hidden /></button>
      </header>
      <NewNote bookId={bookId} page={page} />
      {marks.isPending ? <SkeletonRows count={3} />
        : marks.isError ? <ErrorState error={marks.error} onRetry={() => marks.refetch()} />
          : (
            <>
              <Bookmarks pages={marks.data.bookmarks} page={page} onOpen={onOpen} />
              <Notes bookId={bookId} notes={marks.data.notes} onOpen={onOpen} />
            </>
          )}
    </aside>
  )
}

const MAX_NOTE = 2000

function NewNote({ bookId, page }: { bookId: string; page: number }) {
  const { t } = useTranslation()
  const refresh = useMarksRefresh(bookId)
  const { field, formError, pending, onSubmit } = useForm({ text: '' }, async ({ text }, reset) => {
    await api(`${readerBookPath(bookId)}/notes`, { method: 'POST', body: { page, text } })
    reset()
    await refresh()
  })
  return (
    <form onSubmit={onSubmit} noValidate>
      <FormError code={formError} />
      <TextAreaField label={t('reader.noteFor', { page })} maxLength={MAX_NOTE} {...field('text')} />
      <Button type="submit" pending={pending}>{t('reader.addNote')}</Button>
    </form>
  )
}

function Bookmarks({ pages, page, onOpen }: { pages: number[]; page: number; onOpen: (page: number) => void }) {
  const { t } = useTranslation()
  return (
    <section>
      <h3>{t('reader.bookmarks')}</h3>
      {pages.length === 0 ? <p className="field-hint">{t('reader.noBookmarks')}</p> : (
        <ul className="bookmark-pages">
          {pages.map((number) => (
            <li key={number}>
              <button type="button" aria-current={number === page ? 'page' : undefined} aria-label={t('reader.openPage', { page: number })}
                onClick={() => onOpen(number)}>{number}</button>
            </li>
          ))}
        </ul>
      )}
    </section>
  )
}

function Notes({ bookId, notes, onOpen }: { bookId: string; notes: Note[]; onOpen: (page: number) => void }) {
  const { t } = useTranslation()
  const [editing, setEditing] = useState<string | null>(null)
  const [deleting, setDeleting] = useState<Note | null>(null)
  const remove = useCatalogAction<Note>((note) => api(`/me/notes/${note.id}`, { method: 'DELETE' }), () => t('reader.noteDeleted'), () => setDeleting(null))

  return (
    <section>
      <h3>{t('reader.notes')}</h3>
      {notes.length === 0 ? <p className="field-hint">{t('reader.noNotes')}</p> : (
        <ol className="notes">
          {notes.map((note) => (
            <li key={note.id}>
              {editing === note.id ? <EditNote bookId={bookId} note={note} onDone={() => setEditing(null)} />
                : <NoteView note={note} onOpen={onOpen} onEdit={() => setEditing(note.id)} onDelete={() => setDeleting(note)} />}
            </li>
          ))}
        </ol>
      )}
      {deleting && (
        <ConfirmDialog title={t('reader.deleteNoteTitle')} text={t('reader.deleteNoteText')} action={t('common.delete')} danger pending={remove.isPending}
          onConfirm={() => remove.mutate(deleting)} onClose={() => setDeleting(null)} />
      )}
    </section>
  )
}

interface NoteProps { note: Note; onOpen: (page: number) => void; onEdit: () => void; onDelete: () => void }

function NoteView({ note, onOpen, onEdit, onDelete }: NoteProps) {
  const { t, i18n } = useTranslation()
  return (
    <>
      <div className="note-head">
        <button type="button" className="link-button" onClick={() => onOpen(note.page)}>{t('reader.pageLink', { page: note.page })}</button>
        <span>{formatDate(note.updatedUtc ?? note.createdUtc, i18n.language)}</span>
      </div>
      <p className="prose">{note.text}</p>
      <div className="note-actions">
        <button type="button" className="icon-button" aria-label={t('common.edit')} title={t('common.edit')} onClick={onEdit}><Pencil size={17} aria-hidden /></button>
        <button type="button" className="icon-button" aria-label={t('common.delete')} title={t('common.delete')} onClick={onDelete}><Trash2 size={17} aria-hidden /></button>
      </div>
    </>
  )
}

function EditNote({ bookId, note, onDone }: { bookId: string; note: Note; onDone: () => void }) {
  const { t } = useTranslation()
  const refresh = useMarksRefresh(bookId)
  const { field, formError, pending, onSubmit } = useForm({ text: note.text }, async ({ text }) => {
    await api(`/me/notes/${note.id}`, { method: 'PUT', body: { text } })
    await refresh()
    onDone()
  })
  return (
    <form onSubmit={onSubmit} noValidate>
      <FormError code={formError} />
      <TextAreaField label={t('reader.noteFor', { page: note.page })} maxLength={MAX_NOTE} autoFocus {...field('text')} />
      <div className="actions">
        <Button type="submit" pending={pending}>{t('common.save')}</Button>
        <Button variant="quiet" disabled={pending} onClick={onDone}>{t('common.cancel')}</Button>
      </div>
    </form>
  )
}
