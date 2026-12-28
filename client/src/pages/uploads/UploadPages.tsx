import { useTranslation } from 'react-i18next'
import { Link, useParams } from 'react-router'
import { EmptyState, ErrorState, PageLoader } from '../../components/states'
import { PageHeader } from '../../components/ui'
import { useEditable, type UploadDetails } from '../../lib/catalog'
import { usePageTitle } from '../../lib/hooks'
import { UploadForm } from './UploadForm'

export function UploadPage() {
  const { t } = useTranslation()
  usePageTitle(t('nav.upload'))
  return (
    <>
      <PageHeader title={t('nav.upload')} lead={t('upload.lead')} />
      <UploadForm />
    </>
  )
}

export function EditUploadPage() {
  const { t } = useTranslation()
  const { id = '' } = useParams()
  const upload = useEditable<UploadDetails>(`/me/uploads/${id}`)
  usePageTitle(t('uploads.editTitle'))

  if (upload.isPending) return <PageLoader />
  if (upload.isError) return <ErrorState error={upload.error} onRetry={() => upload.refetch()} />
  if (upload.data.status === 'Approved') {
    return (
      <EmptyState title={t('uploads.closedTitle')} text={t('uploads.closedText')}>
        <Link to="/my-uploads" className="button button-primary">{t('nav.myUploads')}</Link>
      </EmptyState>
    )
  }
  return (
    <>
      <PageHeader title={t('uploads.editTitle')} />
      {upload.data.rejectionReason && (
        <section className="reason"><h2>{t('uploads.rejectionReason')}</h2><p>{upload.data.rejectionReason}</p></section>
      )}
      <UploadForm key={id} upload={upload.data} />
    </>
  )
}
