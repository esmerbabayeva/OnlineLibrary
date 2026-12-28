import { getDocument, GlobalWorkerOptions, type PDFDocumentProxy, type PDFPageProxy } from 'pdfjs-dist'
import workerUrl from 'pdfjs-dist/build/pdf.worker.min.mjs?url'

GlobalWorkerOptions.workerSrc = workerUrl

export type Pdf = PDFDocumentProxy

export const MAX_PDF_BYTES = 50 * 1024 * 1024

const COVER_WIDTH = 640

export async function openPdf(file: Blob): Promise<Pdf> {
  return getDocument({
    data: await file.arrayBuffer(),
    cMapUrl: '/pdfjs/cmaps/',
    iccUrl: '/pdfjs/iccs/',
    standardFontDataUrl: '/pdfjs/standard_fonts/',
    wasmUrl: '/pdfjs/wasm/',
  }).promise
}

/** Frees the worker behind the document. */
export const closePdf = (pdf: Pdf) => pdf.loadingTask.destroy()

export function drawPage(page: PDFPageProxy, canvas: HTMLCanvasElement, width: number) {
  const viewport = page.getViewport({ scale: width / page.getViewport({ scale: 1 }).width })
  canvas.width = Math.floor(viewport.width)
  canvas.height = Math.floor(viewport.height)
  return page.render({ canvas, viewport })
}

export async function drawCover(pdf: Pdf): Promise<File> {
  const canvas = document.createElement('canvas')
  await drawPage(await pdf.getPage(1), canvas, COVER_WIDTH).promise
  const image = await new Promise<Blob | null>((resolve) => canvas.toBlob(resolve, 'image/jpeg', 0.9))
  if (!image) throw new Error('The first page could not be drawn')
  return new File([image], 'cover.jpg', { type: image.type })
}

/** Gives the same codes as the server, so one text explains both. */
export function pdfErrorCode(error: unknown): string {
  return error instanceof Error && error.name === 'PasswordException' ? 'file.pdf_encrypted' : 'file.pdf_damaged'
}
