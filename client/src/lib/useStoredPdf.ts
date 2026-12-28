import { useEffect, useState } from 'react'
import { ApiError, download } from './api'
import { closePdf, openPdf, pdfErrorCode, type Pdf } from './pdf'

/** Opens the PDF of a book and frees it when the reader leaves. */
export function useStoredPdf(bookId: string) {
  const [pdf, setPdf] = useState<Pdf | null>(null)
  const [error, setError] = useState<unknown>(null)
  const [attempt, setAttempt] = useState(0)

  useEffect(() => {
    const abort = new AbortController()
    let opened: Pdf | undefined

    async function load() {
      try {
        opened = await openPdf(await download(`/books/${bookId}/pdf`, abort.signal))
        if (abort.signal.aborted) await closePdf(opened)
        else setPdf(opened)
      } catch (cause) {
        if (!abort.signal.aborted) setError(cause instanceof ApiError ? cause : new ApiError(0, pdfErrorCode(cause)))
      }
    }

    void load()
    return () => {
      abort.abort()
      if (opened) void closePdf(opened)
    }
  }, [bookId, attempt])

  function retry() {
    setError(null)
    setAttempt(attempt + 1)
  }

  return { pdf, error, retry }
}
