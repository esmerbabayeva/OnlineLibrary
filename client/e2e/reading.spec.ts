import { expect, test } from '@playwright/test'
import { registerReader } from './library.ts'

test('search finds a book without Azerbaijani letters', async ({ page }) => {
  await page.goto('/books')
  const search = page.getByRole('searchbox', { name: 'Kitab və ya müəllif axtar' })
  await search.last().fill('leyli ve mecnun')
  await expect(page.getByRole('link', { name: 'Leyli və Məcnun Nizami Gəncəvi' })).toBeVisible()
  await expect(page).toHaveURL(/search=leyli/)

  await search.last().fill('belə kitab yoxdur 404')
  await expect(page.getByText('Belə kitab tapılmadı')).toBeVisible()
})

test('reader opens a book and continues from the same page', async ({ page }) => {
  await registerReader(page)
  await page.goto('/books/leyli-ve-mecnun')
  await page.getByRole('link', { name: 'Onlayn oxu' }).click()
  await expect(page.locator('.reader-sheet canvas')).toBeVisible()

  const current = page.locator('.reader-bar input')
  await expect(current).toHaveValue('1')
  const saved = page.waitForResponse((response) => response.request().method() === 'PUT' && response.url().endsWith('/progress'))
  await page.getByRole('button', { name: 'Növbəti səhifə' }).click()
  await expect(current).toHaveValue('2')
  expect((await saved).ok()).toBe(true)

  await page.reload()
  await expect(page.locator('.reader-sheet canvas')).toBeVisible()
  await expect(current).toHaveValue('2')
})
