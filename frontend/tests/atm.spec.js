import { test as base, expect } from '@playwright/test'
import { spawn, execFileSync } from 'node:child_process'
import { mkdtemp, rm, rmdir } from 'node:fs/promises'
import { tmpdir } from 'node:os'
import { join } from 'node:path'
import { fileURLToPath } from 'node:url'

const apiProject = fileURLToPath(new URL('../../src/ATM.Api/ATM.Api.csproj', import.meta.url))
const apiDll = fileURLToPath(new URL('../../src/ATM.Api/bin/Debug/net10.0/ATM.Api.dll', import.meta.url))

const test = base.extend({
  api: async ({ browserName }, provide) => {
    const directory = await mkdtemp(join(tmpdir(), `atm-e2e-${browserName}-`))
    const database = join(directory, 'atm.db')
    const process = spawn('dotnet', ['exec', apiDll], {
      env: {
        ...globalThis.process.env,
        ASPNETCORE_URLS: 'http://127.0.0.1:0',
        ASPNETCORE_ENVIRONMENT: 'Development',
        ConnectionStrings__Atm: `Data Source=${database}`,
      },
      stdio: ['ignore', 'pipe', 'pipe'],
    })
    let output = ''
    try {
      const baseUrl = await new Promise((resolve, reject) => {
        const timer = setTimeout(() => reject(new Error(`API startup timed out: ${output}`)), 30000)
        const collect = chunk => {
          output += chunk.toString()
          const match = output.match(/Now listening on: (http:\/\/127\.0\.0\.1:\d+)/)
          if (match) {
            clearTimeout(timer)
            resolve(match[1])
          }
        }
        process.stdout.on('data', collect)
        process.stderr.on('data', collect)
        process.once('error', error => { clearTimeout(timer); reject(error) })
        process.once('exit', code => { clearTimeout(timer); reject(new Error(`API exited (${code}): ${output}`)) })
      })
      await provide(baseUrl)
    } finally {
      if (process.pid && process.exitCode === null && process.signalCode === null) {
        const exited = new Promise(resolve => process.once('exit', resolve))
        process.kill()
        await exited
      }
      await rm(database, { force: true })
      await rm(`${database}-wal`, { force: true })
      await rm(`${database}-shm`, { force: true })
      await rmdir(directory)
    }
  },
})

test.beforeAll(() => {
  execFileSync('dotnet', ['build', apiProject, '--nologo'], { stdio: 'inherit' })
})

test('renders deposit, withdrawal and transfer history returned by the API', async ({ page, api }) => {
  await page.route('**/api/**', async route => {
    const url = new URL(route.request().url())
    const response = await route.fetch({ url: `${api}${url.pathname}${url.search}` })
    await route.fulfill({ response })
  })

  await page.goto('/')
  await expect(page.getByText('Checking Account', { exact: true }).first()).toBeVisible()

  for (const [operation, amount] of [['deposit', '25'], ['withdraw', '10'], ['transfer', '5']]) {
    await page.getByRole('button', { name: operation, exact: true }).click()
    await page.getByLabel('Amount').fill(amount)
    await page.getByRole('button', { name: `Confirm ${operation}` }).click()
    await expect(page.getByText(`${operation[0].toUpperCase()}${operation.slice(1)} completed.`)).toBeVisible()
  }

  await expect(page.locator('.transaction-main strong')).toHaveText(['Transfer', 'Withdrawal', 'Deposit'])
  await expect(page.getByText('$1,010.00')).toBeVisible()
  await expect(page.getByText('$2,005.00')).toBeVisible()
})

test('reports a committed transaction separately from a failed refresh', async ({ page, api, request }) => {
  let committed = false
  await page.route('**/api/**', async route => {
    if (committed && route.request().method() === 'GET') {
      await route.fulfill({ status: 503, contentType: 'application/problem+json', body: '{"detail":"Refresh failed"}' })
      return
    }
    const url = new URL(route.request().url())
    const response = await route.fetch({ url: `${api}${url.pathname}${url.search}` })
    if (route.request().method() === 'POST' && response.ok()) committed = true
    await route.fulfill({ response })
  })

  await page.goto('/')
  await expect(page.getByText('Checking Account', { exact: true }).first()).toBeVisible()
  await page.getByLabel('Amount').fill('25')
  await page.getByRole('button', { name: 'Confirm deposit' }).click()

  await expect(page.getByText('Deposit completed.')).toBeVisible()
  await expect(page.getByText(/transaction completed, but balances and history could not be refreshed/i)).toBeVisible()
  await expect(page.getByLabel('Amount')).toHaveValue('')
  const response = await request.get(`${api}/api/transactions`)
  expect(response.ok()).toBeTruthy()
  const transactions = await response.json()
  expect(transactions).toHaveLength(1)
  expect(transactions[0].amount).toBe(25)
})

test('reports a rejected transaction without showing success', async ({ page, api, request }) => {
  await page.route('**/api/**', async route => {
    const url = new URL(route.request().url())
    const response = await route.fetch({ url: `${api}${url.pathname}${url.search}` })
    await route.fulfill({ response })
  })

  await page.goto('/')
  await expect(page.getByText('Checking Account', { exact: true }).first()).toBeVisible()
  await page.getByRole('button', { name: 'withdraw', exact: true }).click()
  await page.getByLabel('Amount').fill('1500')
  await page.getByRole('button', { name: 'Confirm withdraw' }).click()

  await expect(page.getByText('Insufficient funds.')).toBeVisible()
  await expect(page.locator('.notice.success')).toHaveCount(0)
  await expect(page.getByLabel('Amount')).toHaveValue('1500')
  const response = await request.get(`${api}/api/transactions`)
  expect(response.ok()).toBeTruthy()
  expect(await response.json()).toHaveLength(0)
})
