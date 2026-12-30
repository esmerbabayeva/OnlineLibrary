import { expect, test } from '@playwright/test'
import { newEmail } from './library.ts'
import { PASSWORD } from './settings.ts'

test('reader registers, signs out and signs in again', async ({ page }) => {
  const email = newEmail()
  await page.goto('/register')
  await page.locator('[name=fullName]').fill('Aysel Sınaq')
  await page.locator('[name=email]').fill(email)
  await page.locator('[name=password]').fill('qisa')
  await page.getByRole('button', { name: 'Hesab yarat' }).click()
  await expect(page.locator('[name=password]')).toHaveAttribute('aria-invalid', 'true')

  await page.locator('[name=password]').fill(PASSWORD)
  await page.getByRole('button', { name: 'Hesab yarat' }).click()
  const account = page.getByRole('button', { name: 'Hesab menyusu' })
  await account.click()
  await expect(page.locator('.popover-user')).toContainText('Aysel Sınaq')
  await page.getByRole('button', { name: 'Çıxış' }).click()
  await expect(account).toHaveCount(0)

  await page.goto('/login')
  await page.locator('[name=email]').fill(email)
  await page.locator('[name=password]').fill('sehvsifre1')
  await page.getByRole('button', { name: 'Daxil ol' }).click()
  await expect(page.locator('.form-error')).toBeVisible()

  await page.locator('[name=password]').fill(PASSWORD)
  await page.getByRole('button', { name: 'Daxil ol' }).click()
  await expect(account).toBeVisible()
  await page.reload()
  await expect(account).toBeVisible()
})

test('guest is sent to the sign-in page from closed pages', async ({ page }) => {
  for (const path of ['/upload', '/my-uploads', '/manager/pending', '/admin']) {
    await page.goto(path)
    await expect(page).toHaveURL('/login')
  }
})
