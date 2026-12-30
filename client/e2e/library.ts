import { randomUUID } from 'node:crypto'
import { expect, type Page } from '@playwright/test'
import { ADMIN_EMAIL, PASSWORD } from './settings.ts'

export const newEmail = () => `oxucu-${randomUUID()}@example.com`
export const unique = (text: string) => `${text} ${randomUUID().slice(0, 8)}`

/** Signs in without the form, for tests that are about something else. */
export async function registerReader(page: Page, fullName = 'Sınaq Oxucu') {
  const response = await page.request.post('/api/v1/auth/register', { data: { fullName, email: newEmail(), password: PASSWORD } })
  expect(response.ok()).toBe(true)
}

export async function signInAsAdmin(page: Page) {
  const response = await page.request.post('/api/v1/auth/login', { data: { email: ADMIN_EMAIL, password: PASSWORD } })
  expect(response.ok()).toBe(true)
}

/** A small valid PDF. The note makes every file different, because the site accepts one PDF only once. */
export function createPdf(pages: number) {
  const kids = Array.from({ length: pages }, (_, index) => `${3 + index} 0 R`).join(' ')
  const objects = [
    '<< /Type /Catalog /Pages 2 0 R >>',
    `<< /Type /Pages /Kids [${kids}] /Count ${pages} >>`,
    ...Array.from({ length: pages }, () => '<< /Type /Page /Parent 2 0 R /MediaBox [0 0 300 400] /Resources << >> >>'),
  ]
  let pdf = `%PDF-1.4\n%${randomUUID()}\n`
  const offsets = objects.map((object, index) => {
    const offset = pdf.length
    pdf += `${index + 1} 0 obj\n${object}\nendobj\n`
    return offset
  })
  const table = pdf.length
  pdf += `xref\n0 ${objects.length + 1}\n0000000000 65535 f \n`
  for (const offset of offsets) pdf += `${String(offset).padStart(10, '0')} 00000 n \n`
  pdf += `trailer\n<< /Size ${objects.length + 1} /Root 1 0 R >>\nstartxref\n${table}\n%%EOF`
  return { name: 'kitab.pdf', mimeType: 'application/pdf', buffer: Buffer.from(pdf, 'latin1') }
}

export async function fillUploadForm(page: Page, title: string) {
  await page.goto('/upload')
  await page.locator('input[name=pdf]').setInputFiles(createPdf(3))
  await expect(page.getByText('3 səhifə')).toBeVisible()
  await page.getByLabel('Kitabın adı').fill(title)
  await page.getByLabel('Təsvir').fill('Brauzer sınağı üçün kitab.')
  await page.locator('input[name=authors]').fill(`Müəllif ${title}`)
  await page.getByRole('button', { name: 'adını yeni müəllif kimi əlavə et' }).click()
  await page.locator('select[name=categoryId]').selectOption({ index: 1 })
}

export async function uploadBook(page: Page, title: string) {
  await fillUploadForm(page, title)
  await page.locator('input[name=rightsConfirmed]').check()
  await page.getByRole('button', { name: 'Yoxlamaya göndər' }).click()
  await expect(page).toHaveURL('/my-uploads')
}

export const bookRow = (page: Page, title: string) => page.locator('.book-row', { hasText: title })
