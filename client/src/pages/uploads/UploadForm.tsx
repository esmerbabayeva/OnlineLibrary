import { FileText, FileUp } from 'lucide-react'
import { useEffect, useRef, useState, type DragEvent } from 'react'
import { useTranslation } from 'react-i18next'
import { useNavigate } from 'react-router'
import { BookFields } from '../../components/BookFields'
import { PdfDialog } from '../../components/PdfDialog'
import { useToast } from '../../components/toast'
import { Button, FormError } from '../../components/ui'
import { translateError } from '../../i18n'
import { api, ApiError, imageUrl } from '../../lib/api'
import { bookErrors, bookValues } from '../../lib/bookForm'
import { useCatalogRefresh, type PickedAuthor, type UploadDetails } from '../../lib/catalog'
import { formatMegabytes, formatNumber } from '../../lib/format'
import { useForm } from '../../lib/useForm'
import { useBookFiles } from './useBookFiles'

/** Sends a new book, or a corrected one when an earlier upload is given. */
export function UploadForm({ upload }: { upload?: UploadDetails }) {
  const { t } = useTranslation()
  const navigate = useNavigate()
  const toast = useToast()
  const refresh = useCatalogRefresh()
  const files = useBookFiles(upload !== undefined)
  const [authors, setAuthors] = useState<PickedAuthor[]>(upload?.authors ?? [])
  const [progress, setProgress] = useState(0)

  const form = useForm(
    { pdf: '', cover: '', ...bookValues(upload), rightsConfirmed: '' },
    async (values) => {
      const body = new FormData()
      for (const name of ['title', 'description', 'categoryId', 'languageCode', 'publishedYear', 'rightsConfirmed'] as const) {
        if (values[name].trim()) body.append(name, values[name].trim())
      }
      authors.forEach(({ id, name }, index) => body.append(`authors[${index}].${id ? 'id' : 'name'}`, id ?? name))
      if (files.pdf) body.append('pdf', files.pdf.file)
      if (files.cover) body.append('cover', files.cover)
      if (upload) body.append('rowVersion', upload.rowVersion)

      setProgress(0)
      const [path, method] = upload ? [`/me/uploads/${upload.id}`, 'PUT' as const] : ['/me/uploads', 'POST' as const]
      await api<unknown>(path, { method, body, onProgress: setProgress }).catch(nameTheField)
      void refresh()
      toast(t('upload.sent', { name: values.title.trim() }))
      await navigate('/my-uploads')
    },
    (values) => ({
      ...bookErrors(values, authors),
      pdf: files.pdf || (upload && !files.pdfError) ? undefined : (files.pdfError ?? 'file.pdf_required'),
      cover: files.pdf && !files.cover && !upload ? 'book.cover_required' : undefined,
      rightsConfirmed: values.rightsConfirmed ? undefined : 'validation.rights_required',
    }),
    ['publishedYear', 'pdf', 'cover'],
  )

  async function choosePdf(file: File) {
    form.setValue('pdf', '')
    if (await files.choosePdf(file)) form.setValue('cover', '')
  }

  function chooseCover(file: File) {
    form.setValue('cover', '')
    files.chooseCover(file)
  }

  return (
    <form className="upload-form" onSubmit={form.onSubmit} noValidate>
      <section className="panel upload-files">
        <CoverPart files={files} upload={upload} error={files.coverError ?? form.field('cover').error} onChoose={chooseCover} />
        <PdfPart files={files} upload={upload} error={files.pdfError ?? form.field('pdf').error} onChoose={(file) => void choosePdf(file)} />
      </section>
      <section className="panel upload-fields">
        <BookFields form={form} authors={authors} onAuthors={setAuthors} canSuggest />
        <RightsBox isChecked={form.values.rightsConfirmed !== ''} error={form.field('rightsConfirmed').error}
          onChange={(isChecked) => form.setValue('rightsConfirmed', isChecked ? 'true' : '')} />
        <FormError code={form.formError} />
        {form.pending && <SendProgress share={progress} />}
        <div className="actions">
          <Button type="submit" pending={form.pending} disabled={files.isReading}>{t(upload ? 'upload.resubmit' : 'upload.submit')}</Button>
        </div>
      </section>
    </form>
  )
}

type Files = ReturnType<typeof useBookFiles>
interface PartProps { files: Files; upload?: UploadDetails; error?: string; onChoose: (file: File) => void }

function PdfPart({ files, upload, error, onChoose }: PartProps) {
  const { t } = useTranslation()
  const [isOver, setIsOver] = useState(false)
  const [isPreviewOpen, setIsPreviewOpen] = useState(false)
  const current = files.pdf
    ? { name: files.pdf.file.name, pages: files.pdf.pages, bytes: files.pdf.file.size }
    : upload && { name: t('upload.currentPdf'), pages: upload.pageCount, bytes: upload.pdfSizeBytes }

  function onDrop(event: DragEvent) {
    event.preventDefault()
    setIsOver(false)
    const file = event.dataTransfer.files[0]
    if (file) onChoose(file)
  }

  return (
    <div className="field">
      <label className="drop-zone" data-over={isOver} data-filled={current !== undefined} onDragOver={(event) => { event.preventDefault(); setIsOver(true) }}
        onDragLeave={() => setIsOver(false)} onDrop={onDrop}>
        <FileInput name="pdf" accept="application/pdf,.pdf" label={t('upload.pdf')} error={error} onChoose={onChoose} />
        {files.isReading ? <span role="status">{t('upload.reading')}</span>
          : current ? <FileFacts {...current} />
            : <><FileUp size={28} aria-hidden /><strong>{t('upload.drop')}</strong><span>{t('upload.choose')}</span></>}
      </label>
      {error && <p id="pdf-error" className="field-error">{translateError(error)}</p>}
      {upload && !files.pdf && <Button variant="quiet" onClick={() => setIsPreviewOpen(true)}>{t('uploads.view')}</Button>}
      {upload && isPreviewOpen && <PdfDialog book={upload} onClose={() => setIsPreviewOpen(false)} />}
    </div>
  )
}

function FileFacts({ name, pages, bytes }: { name: string; pages: number; bytes: number }) {
  const { t, i18n } = useTranslation()
  return (
    <>
      <FileText size={24} aria-hidden />
      <strong>{name}</strong>
      <span>{t('upload.facts', { pages: formatNumber(pages, i18n.language), size: formatMegabytes(bytes, i18n.language) })}</span>
      <span className="drop-zone-action">{t('upload.changePdf')}</span>
    </>
  )
}

function CoverPart({ files, upload, error, onChoose }: PartProps) {
  const { t } = useTranslation()
  const firstPage = files.pdf?.firstPage
  const isFirstPage = !!firstPage && files.cover === firstPage

  return (
    <div className="upload-cover">
      <span className="cover">
        {files.cover ? <LocalImage file={files.cover} alt={t('manage.cover')} />
          : upload && <img src={imageUrl('covers', upload.coverKey)} alt={t('manage.cover')} />}
      </span>
      <p className="field-hint">{t(isFirstPage ? 'upload.coverFromPdf' : files.cover || upload ? 'image.hint' : 'upload.coverLater')}</p>
      <div className="actions">
        <label className="button button-secondary file-button">
          <FileInput name="cover" accept="image/jpeg,image/png,image/webp" label={t('manage.cover')} error={error} onChoose={onChoose} />
          {t('manage.chooseCover')}
        </label>
        {firstPage && !isFirstPage && <Button variant="quiet" onClick={() => onChoose(firstPage)}>{t('upload.useFirstPage')}</Button>}
      </div>
      {error && <p id="cover-error" className="field-error">{translateError(error)}</p>}
    </div>
  )
}

function LocalImage({ file, alt }: { file: File; alt: string }) {
  const image = useRef<HTMLImageElement>(null)
  useEffect(() => {
    const url = URL.createObjectURL(file)
    if (image.current) image.current.src = url
    return () => URL.revokeObjectURL(url)
  }, [file])
  return <img ref={image} alt={alt} />
}

interface FileInputProps { name: string; accept: string; label: string; error?: string; onChoose: (file: File) => void }

function FileInput({ name, accept, label, error, onChoose }: FileInputProps) {
  return (
    <input type="file" name={name} accept={accept} className="visually-hidden" aria-label={label} aria-invalid={error ? true : undefined}
      aria-describedby={error ? `${name}-error` : undefined}
      onChange={(event) => {
        const file = event.target.files?.[0]
        event.target.value = ''
        if (file) onChoose(file)
      }} />
  )
}

function RightsBox({ isChecked, error, onChange }: { isChecked: boolean; error?: string; onChange: (isChecked: boolean) => void }) {
  const { t } = useTranslation()
  return (
    <div className="field">
      <label className="check-box">
        <input type="checkbox" name="rightsConfirmed" checked={isChecked} aria-invalid={error ? true : undefined}
          aria-describedby={error ? 'rights-error' : undefined} onChange={(event) => onChange(event.target.checked)} />
        <span>{t('upload.rights')}</span>
      </label>
      {error && <p id="rights-error" className="field-error">{translateError(error)}</p>}
    </div>
  )
}

function SendProgress({ share }: { share: number }) {
  const { t } = useTranslation()
  const percent = Math.floor(share * 100)
  return (
    <div className="send-progress">
      <span>{percent < 100 ? t('upload.sending', { percent }) : t('upload.checking')}</span>
      <progress max={100} value={percent} aria-label={t('upload.sendingLabel')} />
    </div>
  )
}

/** File problems come as one code for the whole request; this puts them next to the file. */
function nameTheField(error: unknown): never {
  if (!(error instanceof ApiError)) throw error
  const field = /^file\.(pdf|too_large)/.test(error.code) ? 'pdf'
    : /^(file\.image|book\.cover)/.test(error.code) ? 'cover'
      : error.code === 'book.authors_invalid' ? 'authors'
        : error.code === 'book.category_invalid' ? 'categoryId' : null
  throw field ? new ApiError(error.status, error.code, { [field]: [error.code] }) : error
}
