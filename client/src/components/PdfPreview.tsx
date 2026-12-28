import { useState } from 'react'
import type { Pdf } from '../lib/pdf'
import { useStoredPdf } from '../lib/useStoredPdf'
import { PageCanvas, PageControls } from './PdfPages'
import { ErrorState, PageLoader } from './states'

/** Shows a stored PDF one page at a time. Give it a key that changes with the file. */
export function PdfPreview({ bookId }: { bookId: string }) {
  const { pdf, error, retry } = useStoredPdf(bookId)
  if (error) return <ErrorState error={error} onRetry={retry} />
  return <div className="pdf-preview">{pdf ? <Pages pdf={pdf} /> : <PageLoader />}</div>
}

function Pages({ pdf }: { pdf: Pdf }) {
  const [page, setPage] = useState(1)
  return (
    <>
      <PageControls page={page} total={pdf.numPages} onOpen={setPage} />
      <PageCanvas key={page} pdf={pdf} number={page} />
    </>
  )
}
