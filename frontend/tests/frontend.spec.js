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

test('uses the displayed destination when the source account changes', async ({ page }) => {
  const accounts = [
    { id: 1, accountNumber: '10000001', accountName: 'Checking Account', balance: 1000 },
    { id: 2, accountNumber: '20000001', accountName: 'Savings Account', balance: 2000 },
  ]
  let transfer
  await page.route('**/api/**', async route => {
    const url = new URL(route.request().url())
    if (url.pathname === '/api/accounts') {
      await route.fulfill({ json: accounts })
    } else if (url.pathname === '/api/transactions' && route.request().method() === 'GET') {
      await route.fulfill({ json: [] })
    } else if (url.pathname === '/api/transactions/transfer' && route.request().method() === 'POST') {
      transfer = route.request().postDataJSON()
      await route.fulfill({ json: { id: 1 } })
    } else {
      throw new Error(`Unexpected request: ${route.request().method()} ${url.pathname}`)
    }
  })

  await page.goto('/')
  await expect(page.getByText('Checking Account', { exact: true }).first()).toBeVisible()
  await page.getByRole('button', { name: 'transfer', exact: true }).click()
  await page.getByRole('combobox', { name: 'From account' }).selectOption('2')
  await expect(page.getByRole('combobox', { name: 'To account' })).toHaveValue('1')
  await page.getByLabel('Amount').fill('25')
  await page.getByRole('button', { name: 'Confirm transfer' }).click()

  await expect(page.getByText('Transfer completed.')).toBeVisible()
  expect(transfer).toEqual({ sourceAccountId: 2, destinationAccountId: 1, amount: 25 })
})

test('shows a loading failure, disables operations, and allows retry', async ({ page }) => {
  let unavailable = true
  await page.route('**/api/**', async route => {
    const url = new URL(route.request().url())
    if (unavailable) {
      await route.fulfill({ status: 503, json: { detail: 'Service unavailable.' } })
    } else if (url.pathname === '/api/accounts') {
      await route.fulfill({ json: [
        { id: 1, accountNumber: '10000001', accountName: 'Checking Account', balance: 1000 },
        { id: 2, accountNumber: '20000001', accountName: 'Savings Account', balance: 2000 },
      ] })
    } else if (url.pathname === '/api/transactions') {
      await route.fulfill({ json: [] })
    } else {
      throw new Error(`Unexpected request: ${route.request().method()} ${url.pathname}`)
    }
  })

  await page.goto('/')
  await expect(page.getByText('Service unavailable.')).toBeVisible()
  await expect(page.getByText('Transaction history could not be loaded.')).toBeVisible()
  await expect(page.getByText('No transactions yet.')).toHaveCount(0)
  await expect(page.getByRole('button', { name: 'Confirm deposit' })).toBeDisabled()

  unavailable = false
  await page.getByRole('button', { name: 'Try again' }).click()
  await expect(page.getByText('Checking Account', { exact: true }).first()).toBeVisible()
  await expect(page.getByText('No transactions yet.')).toBeVisible()
  await expect(page.getByRole('button', { name: 'Confirm deposit' })).toBeEnabled()
})

test('shows and updates the current date without unsupported status claims', async ({ page }) => {
  await page.clock.install({ time: new Date('2026-03-16T12:00:00Z') })
  await page.route('**/api/**', route => route.fulfill({ json: [] }))
  await page.goto('/')
  const expectedDate = await page.evaluate(() => new Intl.DateTimeFormat('en-US', {
    weekday: 'long', year: 'numeric', month: 'long', day: 'numeric',
  }).format(new Date()))
  await expect(page.getByText(expectedDate, { exact: true })).toBeVisible()
  await expect(page.getByText('Online', { exact: true })).toHaveCount(0)
  await expect(page.getByText('SECURE', { exact: true })).toHaveCount(0)
  await page.clock.fastForward('24:00:00')
  const nextDate = await page.evaluate(() => new Intl.DateTimeFormat('en-US', {
    weekday: 'long', year: 'numeric', month: 'long', day: 'numeric',
  }).format(new Date()))
  await expect(page.getByText(nextDate, { exact: true })).toBeVisible()
})
