import { useRef, useState } from 'react'
import { closePdf, drawCover, MAX_PDF_BYTES, openPdf, pdfErrorCode } from '../../lib/pdf'

const MAX_IMAGE_BYTES = 5 * 1024 * 1024

interface ChosenPdf { file: File; pages: number; firstPage: File | null }

/** Reads the chosen PDF before it is sent: counts its pages and draws a cover from the first one. */
export function useBookFiles(hasSavedCover: boolean) {
  const [pdf, setPdf] = useState<ChosenPdf | null>(null)
  const [pdfError, setPdfError] = useState<string | null>(null)
  const [isReading, setIsReading] = useState(false)
  const [cover, setCover] = useState<File | null>(null)
  const [coverError, setCoverError] = useState<string | null>(null)
  const latest = useRef<File | null>(null)

  async function choosePdf(file: File): Promise<boolean> {
    latest.current = file
    setPdf(null)
    const problem = !/\.pdf$/i.test(file.name) ? 'file.pdf_invalid' : file.size > MAX_PDF_BYTES ? 'file.pdf_too_large' : null
    setPdfError(problem)
    if (problem) return false

    setIsReading(true)
    const result = await readPdf(file)
    // Another file may have been chosen while this one was being read.
    if (latest.current !== file) return false
    setIsReading(false)
    if (typeof result === 'string') {
      setPdfError(result)
      return false
    }
    setPdf({ file, ...result })
    const isFromPreviousPdf = cover !== null && cover === pdf?.firstPage
    if (result.firstPage && (isFromPreviousPdf || (!cover && !hasSavedCover))) setCover(result.firstPage)
    return true
  }

  function chooseCover(file: File) {
    const problem = file.size > MAX_IMAGE_BYTES ? 'file.image_too_large' : null
    setCoverError(problem)
    if (!problem) setCover(file)
  }

  return { pdf, pdfError, isReading, choosePdf, cover, coverError, chooseCover }
}

async function readPdf(file: File): Promise<Omit<ChosenPdf, 'file'> | string> {
  if (!(await file.slice(0, 1024).text()).includes('%PDF-')) return 'file.pdf_invalid'
  try {
    const document = await openPdf(file)
    try {
      return { pages: document.numPages, firstPage: await drawCover(document).catch(() => null) }
    } finally {
      await closePdf(document)
    }
  } catch (error) {
    return pdfErrorCode(error)
  }
}
