# ATM Application

## Project Overview

A single-user ATM web application for two USD accounts. It supports account balances, deposits, withdrawals, transfers, and persistent transaction history. The initial accounts are Checking Account ($1,000) and Savings Account ($2,000).

## Technology Stack

- Backend: C#, ASP.NET Core Web API, .NET 10
- Persistence: Entity Framework Core 10 and SQLite
- Frontend: React 19, TypeScript, Vite 8
- Tests: xUnit with SQLite in-memory fixtures, and Playwright browser tests

## Architecture

The solution uses a pragmatic Clean Architecture split. `ATM.Domain` contains entities, financial invariants, enums, and business exceptions. `ATM.Application` contains DTOs, separate query and write contracts, a transaction mapper contract, a unit-of-work contract, and the financial use-case service. `ATM.Infrastructure` implements those contracts with EF Core and SQLite, including DTO projection, transaction boundaries, and idempotent seeding. Queries return DTOs; write repositories return tracked account entities for balance updates. Services depend on abstractions rather than `DbContext`. `ATM.Api` contains controllers, dependency injection, CORS, startup, and centralized ProblemDetails error handling. The API depends on Application and Infrastructure; Domain remains independent of both.

## Project Structure

```text
src/
  ATM.Api/             Controllers, middleware, startup
  ATM.Application/     DTOs, interfaces, financial service
  ATM.Domain/          Entities, financial rules, enums, business exceptions
  ATM.Infrastructure/  EF Core queries, repositories, unit of work, SQLite
tests/
  ATM.UnitTests/       Domain, persistence, service, and middleware tests
frontend/
  src/App.tsx          ATM dashboard and API integration
  tests/               Playwright browser tests
```

## Prerequisites

- .NET SDK 10.0 or newer
- Node.js 24 and npm 11 recommended (Vite requires Node.js 20.19+ within the 20.x line, or 22.12+)
- No database server or credentials are required for local development

## Running the Application

From the repository root:

```powershell
dotnet restore ATM.slnx
dotnet build ATM.slnx
dotnet run --project src/ATM.Api/ATM.Api.csproj --launch-profile http
```

The `http` launch profile starts the API at `http://localhost:5172`. The API creates its SQLite database automatically on startup. Its OpenAPI document is available at `http://localhost:5172/openapi/v1.json` in development.

In a second terminal:

```powershell
Set-Location frontend
$env:VITE_API_URL = "http://localhost:5172/api"
npm ci
npm run dev
```

Open the Vite URL, normally `http://localhost:5173`. The frontend otherwise defaults to `http://localhost:5000/api`; set `VITE_API_URL` to match the API URL before starting Vite.

## Database

The default connection string is `Data Source=atm.db`; the relative database path is resolved from the API process's working directory. Override it with `ConnectionStrings__Atm`, for example with an absolute SQLite path. The initializer uses `EnsureCreated` and seeds two accounts only when the account table is empty, so restarting does not reset balances or duplicate accounts. To reset local development data, stop the API and delete the ignored `atm.db`, `atm.db-shm`, and `atm.db-wal` files from the actual database directory before restarting.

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

The [ATM.Api.http](src/ATM.Api/ATM.Api.http) file contains runnable examples for these endpoints. POST requests modify the local database.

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

Successful operations return `200` with the created transaction as JSON. The `transactionType` field is numeric: `0` for deposit, `1` for withdrawal, and `2` for transfer; the frontend maps these values to labels. Invalid accounts return `404` ProblemDetails. Invalid amounts, same-account transfers, and insufficient funds return `400` ProblemDetails (`application/problem+json`), for example:

```json
{ "title": "The request could not be completed.", "status": 400, "detail": "Insufficient funds." }
```

## Testing

From the repository root, run the .NET tests:

```powershell
dotnet test tests/ATM.UnitTests/ATM.UnitTests.csproj
```

In the frontend directory, install dependencies and run lint, the production build, and browser tests:

```powershell
Set-Location frontend
npm ci
npm run lint
npm run build
npx playwright install chromium
npm run test:e2e
```

`npm run build` includes the TypeScript check. The .NET suite covers domain balance rules, deposits, withdrawals, insufficient funds, transfers, invalid amounts, transaction history, rollback after a persistence failure, and API error handling. The Playwright integration tests build and start the API with an isolated temporary SQLite database and exercise transaction history, rejected operations, and a failed refresh in a browser. The frontend-only browser tests use mocked API responses to check account selection, loading failures and retry, and the displayed date.

Playwright starts Vite on port `4173`; that port must be available. To use an existing Chromium-based browser instead of Playwright's downloaded Chromium, set `PLAYWRIGHT_CHROMIUM_EXECUTABLE_PATH` to its executable before running the tests.

## Architectural Decisions and Trade-offs

1. Clean Architecture keeps financial rules independent from HTTP and SQLite details while remaining small enough for a time-boxed exercise.
2. SQLite provides durable local persistence with no external service; production would use a server database and stronger concurrency controls.
3. `decimal` with two-decimal validation avoids floating-point errors for money.
4. Each operation uses an EF database transaction, and transfers update both accounts plus one history row before commit.
5. Controllers are thin; `AtmService` orchestrates use cases and domain entities enforce financial rules.
6. No secrets are required. Local databases, build outputs, IDE files, and environment files are ignored by Git.

## Limitations and Future Improvements

Authentication, authorization, multi-user support, idempotency keys, richer audit logging, server-grade concurrency control, database migrations, and production deployment configuration are intentionally out of scope. Add pagination to transaction history so the API and frontend do not load all transactions at once. Define and enforce monetary limits for transaction amounts and account balances, including safe handling of overflow and frontend numeric precision. The API currently allows any CORS origin for local development and should be restricted before deployment.
