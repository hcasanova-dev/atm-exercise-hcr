import { useCallback, useEffect, useState } from 'react'
import type { SubmitEvent } from 'react'
import './App.css'

type Account = { id: number; accountNumber: string; accountName: string; balance: number }
type Transaction = { id: number; transactionType: 'Deposit' | 'Withdrawal' | 'Transfer'; amount: number; description: string; createdAt: string; sourceAccountName?: string; destinationAccountName?: string }
type ApiTransaction = Omit<Transaction, 'transactionType'> & { transactionType: number }
type Operation = 'deposit' | 'withdraw' | 'transfer'

const apiUrl = import.meta.env.VITE_API_URL ?? 'http://localhost:5000/api'
const money = new Intl.NumberFormat('en-US', { style: 'currency', currency: 'USD' })
const date = new Intl.DateTimeFormat('en-US', { weekday: 'long', year: 'numeric', month: 'long', day: 'numeric' })

function toTransaction(transaction: ApiTransaction): Transaction {
  switch (transaction.transactionType) {
    case 0: return { ...transaction, transactionType: 'Deposit' }
    case 1: return { ...transaction, transactionType: 'Withdrawal' }
    case 2: return { ...transaction, transactionType: 'Transfer' }
    default: throw new Error(`Unknown transaction type: ${transaction.transactionType}`)
  }
}

async function request<T>(path: string, options?: RequestInit): Promise<T> {
  const response = await fetch(`${apiUrl}${path}`, { headers: { 'Content-Type': 'application/json' }, ...options })
  if (!response.ok) {
    const error = await response.json().catch(() => null)
    throw new Error(error?.detail ?? 'The operation could not be completed.')
  }
  return response.json()
}

async function fetchData() {
  const [accounts, transactions] = await Promise.all([request<Account[]>('/accounts'), request<ApiTransaction[]>('/transactions')])
  return { accounts, transactions: transactions.map(toTransaction) }
}

function App() {
  const [accounts, setAccounts] = useState<Account[]>([])
  const [transactions, setTransactions] = useState<Transaction[]>([])
  const [operation, setOperation] = useState<Operation>('deposit')
  const [accountId, setAccountId] = useState('')
  const [destinationId, setDestinationId] = useState('')
  const [amount, setAmount] = useState('')
  const [message, setMessage] = useState('')
  const [error, setError] = useState('')
  const [loading, setLoading] = useState(true)
  const [dataLoaded, setDataLoaded] = useState(false)
  const [submitting, setSubmitting] = useState(false)
  const [today, setToday] = useState(() => new Date())
  const destinations = accounts.filter(account => String(account.id) !== accountId)
  const selectedDestinationId = destinations.some(account => String(account.id) === destinationId)
    ? destinationId
    : destinations[0] ? String(destinations[0].id) : ''

  const applyData = useCallback(({ accounts: loadedAccounts, transactions: loadedTransactions }: Awaited<ReturnType<typeof fetchData>>) => {
    setAccounts(loadedAccounts)
    setTransactions(loadedTransactions)
    setDataLoaded(true)
    setAccountId(current => loadedAccounts.some(account => String(account.id) === current) ? current : (loadedAccounts[0] ? String(loadedAccounts[0].id) : ''))
    setDestinationId(current => current || (loadedAccounts[1] ? String(loadedAccounts[1].id) : ''))
  }, [])

  useEffect(() => {
    const timer = setInterval(() => setToday(new Date()), 60_000)
    return () => clearInterval(timer)
  }, [])

  useEffect(() => {
    let active = true
    fetchData()
      .then(data => { if (active) applyData(data) })
      .catch((reason: Error) => { if (active) setError(reason.message) })
      .finally(() => { if (active) setLoading(false) })
    return () => { active = false }
  }, [applyData])

  const retryLoad = async () => {
    setLoading(true)
    setError('')
    try {
      applyData(await fetchData())
    } catch (reason) {
      setError(reason instanceof Error ? reason.message : 'The data could not be loaded.')
    } finally {
      setLoading(false)
    }
  }

  const submit = async (event: SubmitEvent<HTMLFormElement>) => {
    event.preventDefault(); setError(''); setMessage('')
    const numericAmount = Number(amount)
    if (!Number.isFinite(numericAmount) || numericAmount <= 0) { setError('Enter an amount greater than zero.'); return }
    if (!dataLoaded || !accountId || (operation === 'transfer' && !selectedDestinationId)) { setError('Select the required accounts.'); return }
    setSubmitting(true)
    try {
      const body = operation === 'transfer' ? { sourceAccountId: Number(accountId), destinationAccountId: Number(selectedDestinationId), amount: numericAmount } : { accountId: Number(accountId), amount: numericAmount }
      await request(`/transactions/${operation}`, { method: 'POST', body: JSON.stringify(body) })
      setAmount('')
      setMessage(`${operation[0].toUpperCase()}${operation.slice(1)} completed.`)
      try {
        applyData(await fetchData())
      } catch {
        setError('The transaction completed, but balances and history could not be refreshed. Refresh the page before making another transaction.')
      }
    } catch (reason) { setError(reason instanceof Error ? reason.message : 'The operation could not be completed.') } finally { setSubmitting(false) }
  }

  return <main className="shell">
    <header className="topbar"><div><span className="eyebrow">PRIVATE BANKING / ATM 01</span><h1>Clearwater</h1></div></header>
    <section className="intro"><div><p className="eyebrow">{date.format(today)}</p><h2>Your money, in view.</h2></div><p className="intro-copy">A quiet place to manage your everyday balance.</p></section>
    {error && <div className="notice error">{error}</div>}{message && <div className="notice success">{message}</div>}
    <section className="accounts">{loading ? <div className="empty">Loading accounts...</div> : !dataLoaded ? <div className="empty">Accounts could not be loaded. <button type="button" onClick={retryLoad}>Try again</button></div> : accounts.length === 0 ? <div className="empty">No accounts available.</div> : accounts.map((account, index) => <article className={`account account-${index + 1}`} key={account.id}><div className="account-top"><span>{index === 0 ? 'PRIMARY' : 'RESERVE'}</span><span>•••• {account.accountNumber.slice(-4)}</span></div><div><p>{account.accountName}</p><strong>{money.format(account.balance)}</strong></div><div className="account-foot"><span>USD available</span><span>Account {account.accountNumber}</span></div></article>)}</section>
    <section className="workspace">
      <div className="panel operation-panel"><div className="panel-heading"><div><span className="eyebrow">MOVE MONEY</span><h3>Make a transaction</h3></div></div><div className="tabs">{(['deposit', 'withdraw', 'transfer'] as Operation[]).map(item => <button className={operation === item ? 'active' : ''} onClick={() => setOperation(item)} key={item}>{item}</button>)}</div><form onSubmit={submit}><label>{operation === 'transfer' ? 'From account' : 'Account'}<select value={accountId} onChange={event => setAccountId(event.target.value)}>{accounts.map(account => <option value={account.id} key={account.id}>{account.accountName}</option>)}</select></label>{operation === 'transfer' && <label>To account<select value={selectedDestinationId} onChange={event => setDestinationId(event.target.value)}>{destinations.map(account => <option value={account.id} key={account.id}>{account.accountName}</option>)}</select></label>}<label>Amount<div className="amount-input"><span>$</span><input inputMode="decimal" min="0.01" step="0.01" placeholder="0.00" value={amount} onChange={event => setAmount(event.target.value)} /></div></label><button className="submit" disabled={submitting || loading || !dataLoaded || !accountId || (operation === 'transfer' && !selectedDestinationId)}>{submitting ? 'Processing...' : `Confirm ${operation}`}</button></form></div>
      <div className="panel history-panel"><div className="panel-heading"><div><span className="eyebrow">RECENT ACTIVITY</span><h3>Transaction history</h3></div>{dataLoaded && <span className="count">{transactions.length} records</span>}</div>{loading && !dataLoaded ? <div className="empty">Loading transactions...</div> : !dataLoaded ? <div className="empty">Transaction history could not be loaded.</div> : transactions.length === 0 ? <div className="empty">No transactions yet.</div> : <div className="history">{transactions.map(transaction => <div className="transaction" key={transaction.id}><div className={`transaction-icon ${transaction.transactionType.toLowerCase()}`}>{transaction.transactionType === 'Transfer' ? '↗' : transaction.transactionType === 'Deposit' ? '+' : '−'}</div><div className="transaction-main"><strong>{transaction.transactionType}</strong><span>{transaction.description}</span></div><div className="transaction-meta"><strong className={transaction.transactionType === 'Withdrawal' ? 'negative' : 'positive'}>{transaction.transactionType === 'Withdrawal' ? '-' : '+'}{money.format(transaction.amount)}</strong><span>{new Date(transaction.createdAt).toLocaleString()}</span></div></div>)}</div>}</div>
    </section>
  </main>
}

export default App
