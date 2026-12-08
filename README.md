# ATM Application

## Project Overview

A single-user ATM web application for two USD accounts. It supports account balances, deposits, withdrawals, transfers, and persistent transaction history. The initial accounts are Checking Account ($1,000) and Savings Account ($2,000).

## Technology Stack

- Backend: C#, ASP.NET Core Web API, .NET 10
- Application: EF Core 10 and SQLite
- Frontend: React 19, TypeScript, Vite 8
- Tests: xUnit with SQLite in-memory fixtures

## Architecture

The solution uses a pragmatic Clean Architecture split. `ATM.Domain` contains entities, financial invariants, enums, and business exceptions. `ATM.Application` contains DTOs, separate query and write contracts, a transaction mapper contract, a unit-of-work contract, and the financial use-case service. `ATM.Infrastructure` implements those contracts with EF Core and SQLite, including DTO projection, transaction boundaries, and idempotent seeding. Queries return DTOs; write repositories return tracked account entities for balance updates. Services depend on abstractions rather than `DbContext`. `ATM.Api` contains controllers, dependency injection, CORS, startup, and centralized ProblemDetails error handling. The API depends on Application and Infrastructure; Domain remains independent of both.

## Project Structure

```text
src/
  ATM.Api/             Controllers, middleware, startup
  ATM.Application/     DTOs, interfaces, financial service
  ATM.Domain/          Entities, enums, business exceptions
  ATM.Infrastructure/  EF Core DbContext, SQLite, seeding
tests/
  ATM.UnitTests/       Financial business behavior tests
frontend/
  src/App.tsx          ATM dashboard and API integration
```

## Prerequisites

- .NET SDK 10.0 or newer
- Node.js 24 and npm 11 (Node 20+ is expected to work)
- No database server or credentials are required for local development

## Running the Application

From the repository root:

```powershell
dotnet restore ATM.slnx
dotnet build ATM.slnx
dotnet run --project src/ATM.Api/ATM.Api.csproj
```

The API uses the connection string `Data Source=atm.db` and creates the database automatically on startup. The development profile runs on the URLs shown by `dotnet run` (the frontend defaults to `http://localhost:5000/api`; set `VITE_API_URL` if the API uses another URL).

In a second terminal:

```powershell
Set-Location frontend
npm install
npm run dev
```

Open the Vite URL, normally `http://localhost:5173`.

## Database

SQLite stores balances and transaction history in `src/ATM.Api/atm.db` when started from the project directory. The initializer uses `EnsureCreated` and seeds exactly two accounts only when the account table is empty, so restarting does not reset balances or duplicate accounts. To reset local development data, stop the API and delete the ignored `atm.db`, `atm.db-shm`, and `atm.db-wal` files before restarting.

The current SQLite implementation is intended for a single local user. Concurrent writers are limited by SQLite locking and there is no production-grade optimistic concurrency token.

## API Documentation

All endpoints are under `/api`:

| Method | Endpoint | Purpose |
| --- | --- | --- |
| GET | `/accounts` | Return both accounts and balances |
| GET | `/accounts/{id}` | Return one account |
| GET | `/accounts/{id}/transactions` | Return incoming and outgoing transactions for an account |
| GET | `/transactions` | Return all transactions, newest first |
| POST | `/transactions/deposit` | Deposit into an account |
| POST | `/transactions/withdraw` | Withdraw from an account |
| POST | `/transactions/transfer` | Transfer between two different accounts |

Example requests:

```json
POST /api/transactions/deposit
{ "accountId": 1, "amount": 125.50, "description": "Cash deposit" }
```

```json
POST /api/transactions/withdraw
{ "accountId": 1, "amount": 40.00 }
```

```json
POST /api/transactions/transfer
{ "sourceAccountId": 1, "destinationAccountId": 2, "amount": 200.00, "description": "Move to savings" }
```

Successful operations return the created transaction as JSON. Invalid accounts return `404` ProblemDetails. Invalid amounts, same-account transfers, and insufficient funds return `400` ProblemDetails, for example:

```json
{ "type": "about:blank", "title": "The request could not be completed.", "status": 400, "detail": "Insufficient funds." }
```

## Testing

```powershell
dotnet test tests/ATM.UnitTests/ATM.UnitTests.csproj
Set-Location frontend
npx tsc -b
npm run build
npx playwright install chromium
npm run test:e2e
```

The test suite covers domain balance rules, deposits, withdrawals, insufficient funds, transfers, invalid amounts, transaction history, rollback after a persistence failure, and API error handling. The Playwright tests start the API with an isolated temporary SQLite database and exercise transaction history and a failed refresh in a browser.

## Architectural Decisions and Trade-offs

1. Clean Architecture keeps financial rules independent from HTTP and SQLite details while remaining small enough for a time-boxed exercise.
2. SQLite provides durable local persistence with no external service; production would use a server database and stronger concurrency controls.
3. `decimal` with two-decimal validation avoids floating-point errors for money.
4. Each operation uses an EF database transaction, and transfers update both accounts plus one history row before commit.
5. Controllers are thin; `AtmService` orchestrates use cases and domain entities enforce financial rules.
6. No secrets are required. Local databases, build outputs, IDE files, and environment files are ignored by Git.

## Limitations and Future Improvements

Authentication, authorization, multi-user support, idempotency keys, richer audit logging, server-grade concurrency control, database migrations, and production deployment configuration are intentionally out of scope. Define and enforce monetary limits for transaction amounts and account balances, including safe handling of overflow and frontend numeric precision. The API currently allows any CORS origin for local development and should be restricted before deployment.
