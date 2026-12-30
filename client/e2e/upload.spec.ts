import { expect, test } from '@playwright/test'
import { bookRow, fillUploadForm, registerReader, signInAsAdmin, unique, uploadBook } from './library.ts'

test('book is sent only after the rights are confirmed', async ({ page }) => {
  const title = unique('Hüquq sınağı')
  await registerReader(page)
  await fillUploadForm(page, title)
  await expect(page.getByLabel('Bu kitabı paylaşmaq hüququm var və müəllif hüquqlarını pozmuram.')).not.toBeChecked()

  let sent = 0
  page.on('request', (request) => { if (request.method() === 'POST' && request.url().endsWith('/me/uploads')) sent++ })
  await page.getByRole('button', { name: 'Yoxlamaya göndər' }).click()
  await expect(page.getByText('Göndərmək üçün bunu təsdiqlə.')).toBeVisible()
  expect(sent).toBe(0)

  await page.locator('input[name=rightsConfirmed]').check()
  await page.getByRole('button', { name: 'Yoxlamaya göndər' }).click()
  await expect(bookRow(page, title)).toContainText('Gözləyir')
  expect(sent).toBe(1)
})

test('rights are explained in English too', async ({ page }) => {
  await page.addInitScript("localStorage.setItem('liber.language', 'en')")
  await registerReader(page)
  await page.goto('/upload')
  await expect(page.getByLabel('I have the right to share this book and do not violate copyright.')).toBeVisible()
})

test('file that is not a PDF is refused', async ({ page }) => {
  await registerReader(page)
  await page.goto('/upload')
  await page.locator('input[name=pdf]').setInputFiles({ name: 'kitab.pdf', mimeType: 'application/pdf', buffer: Buffer.from('bu PDF deyil') })
  await expect(page.locator('#pdf-error')).toBeVisible()
})

test('approved book is published', async ({ page, browser }) => {
  const title = unique('Təsdiq sınağı')
  await registerReader(page)
  await uploadBook(page, title)

  const guest = await (await browser.newContext()).newPage()
  const search = `/books?search=${encodeURIComponent(title)}`
  await guest.goto(search)
  await expect(guest.getByText('Belə kitab tapılmadı')).toBeVisible()

  const staff = await (await browser.newContext()).newPage()
  await signInAsAdmin(staff)
  await staff.goto(`/admin/pending?search=${encodeURIComponent(title)}`)
  await staff.getByRole('link', { name: `Yoxla: ${title}` }).click()
  await staff.getByRole('button', { name: 'Təsdiqlə' }).click()
  await expect(staff.getByText(`“${title}” təsdiqləndi`)).toBeVisible()

  await guest.goto(search)
  await expect(guest.getByRole('link', { name: title })).toBeVisible()
  await page.goto('/notifications')
  await expect(page.getByText(`“${title}” təsdiqləndi`)).toBeVisible()
})

test('rejected book returns to its reader with the reason', async ({ page, browser }) => {
  const title = unique('Rədd sınağı')
  const reason = '2-ci səhifə oxunmur.'
  await registerReader(page)
  await uploadBook(page, title)

  const staff = await (await browser.newContext()).newPage()
  await signInAsAdmin(staff)
  await staff.goto(`/admin/pending?search=${encodeURIComponent(title)}`)
  await staff.getByRole('link', { name: `Yoxla: ${title}` }).click()
  await staff.getByRole('button', { name: 'Rədd et' }).click()
  const dialog = staff.getByRole('dialog')
  await dialog.getByRole('button', { name: 'Rədd et' }).click()
  await expect(dialog.locator('textarea')).toHaveAttribute('aria-invalid', 'true')
  await dialog.locator('textarea').fill(reason)
  await dialog.getByRole('button', { name: 'Rədd et' }).click()
  await expect(staff.getByText(`“${title}” rədd edildi`)).toBeVisible()

  await page.goto('/my-uploads')
  await expect(bookRow(page, title)).toContainText('Rədd edilib')
  await expect(bookRow(page, title)).toContainText(reason)
  await bookRow(page, title).getByRole('link', { name: 'Düzəlt və yenidən göndər' }).click()
  await expect(page.locator('.reason')).toContainText(reason)
  await page.locator('input[name=rightsConfirmed]').check()
  await page.getByRole('button', { name: 'Yenidən yoxlamaya göndər' }).click()
  await expect(bookRow(page, title)).toContainText('Gözləyir')
})
