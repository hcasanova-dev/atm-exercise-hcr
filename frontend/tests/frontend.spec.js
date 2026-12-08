import { test, expect } from '@playwright/test'

test('preserves the selected account when refreshing after a transaction', async ({ page }) => {
  let deposited = false
  await page.route('**/api/**', async route => {
    const url = new URL(route.request().url())
    if (url.pathname === '/api/accounts') {
      await route.fulfill({ json: [
        { id: 1, accountNumber: '10000001', accountName: 'Checking Account', balance: 1000 },
        { id: 2, accountNumber: '20000001', accountName: 'Savings Account', balance: deposited ? 2025 : 2000 },
      ] })
    } else if (url.pathname === '/api/transactions' && route.request().method() === 'GET') {
      await route.fulfill({ json: [] })
    } else if (url.pathname === '/api/transactions/deposit' && route.request().method() === 'POST') {
      const body = route.request().postDataJSON()
      expect(body.accountId).toBe(2)
      expect(body.amount).toBe(25)
      deposited = true
      await route.fulfill({ json: { id: 1 } })
    } else {
      throw new Error(`Unexpected request: ${route.request().method()} ${url.pathname}`)
    }
  })

  await page.goto('/')
  await expect(page.getByText('Checking Account', { exact: true }).first()).toBeVisible()
  await page.getByRole('combobox', { name: 'Account', exact: true }).selectOption('2')
  await page.getByLabel('Amount').fill('25')
  await page.getByRole('button', { name: 'Confirm deposit' }).click()

  await expect(page.getByText('Deposit completed.')).toBeVisible()
  await expect(page.getByRole('combobox', { name: 'Account', exact: true })).toHaveValue('2')
  await expect(page.getByText('$2,025.00')).toBeVisible()
})
