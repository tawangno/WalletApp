# WalletApp

**Production-grade digital wallet system built to solve real financial engineering problems.**

Most portfolio wallets treat money as a number. This one doesn't. It answers the hard questions every payment system must handle:

- If a user taps "Transfer" twice due to a network timeout — will the money be charged twice?
- If two requests hit the same wallet simultaneously — how do you prevent the balance from going negative?
- After a user logs out — can a leaked access token still be used?
- How do you reconstruct a wallet's balance at any point in the past?

Each answer is backed by a concrete implementation and an [Architecture Decision Record](docs/adr.md).

---

[![CI/CD](https://github.com/tawangno/WalletApp/actions/workflows/ci-cd.yml/badge.svg)](https://github.com/tawangno/WalletApp/actions)
[![ASP.NET Core](https://img.shields.io/badge/ASP.NET_Core-10-512BD4?logo=dotnet)](https://dotnet.microsoft.com)
[![React](https://img.shields.io/badge/React-19-61DAFB?logo=react)](https://react.dev)
[![TypeScript](https://img.shields.io/badge/TypeScript-5-3178C6?logo=typescript)](https://www.typescriptlang.org)
[![PostgreSQL](https://img.shields.io/badge/PostgreSQL-16-4169E1?logo=postgresql)](https://www.postgresql.org)
[![Redis](https://img.shields.io/badge/Redis-7-DC382D?logo=redis)](https://redis.io)
[![Docker](https://img.shields.io/badge/Docker-Compose-2496ED?logo=docker)](https://www.docker.com)

---

## Live Demo

<!-- TODO: add the real Vercel and Render URLs here once deployed, with a non-admin demo account only. -->

Deployment configuration is included for Render ([render.yaml](render.yaml)) and Vercel ([frontend/vercel.json](frontend/vercel.json)).
To try it now, run the whole stack locally with Docker: see [Quick Start](#quick-start).

---

## Architecture

```
┌────────────────────────────────────────────────────────────┐
│                    React SPA (Vercel)                       │
│        Zustand AuthStore  │  React Query  │  Axios          │
│              auto-refresh interceptor on 401               │
└───────────────────────────┬────────────────────────────────┘
                            │  HTTPS  +  Bearer JWT
┌───────────────────────────▼────────────────────────────────┐
│               ASP.NET Core 10 API (Render)                  │
│                                                            │
│   CorrelationId → JWT Auth → RateLimit → FluentValidation  │
│                                                            │
│  ┌─────────────┐  ┌──────────────┐  ┌───────────────────┐  │
│  │ AuthService │  │ WalletService│  │ TransactionService│  │
│  └─────────────┘  └──────────────┘  └───────────────────┘  │
│  ┌──────────────────────────────────────────────────────┐  │
│  │   EF Core 10  ·  Execution Strategy  ·  Retry(3)     │  │
│  └──────────────────────────┬───────────────────────────┘  │
└─────────────────────────────┼──────────────────────────────┘
               ┌──────────────┴──────────────┐
        ┌──────▼──────┐               ┌──────▼──────┐
        │ PostgreSQL  │               │    Redis     │
        │  (Supabase) │               │  (Upstash)   │
        │             │               │              │
        │ ACID Wallet │               │ JWT Blacklist│
        │   + Ledger  │               │ + TTL expiry │
        └─────────────┘               └─────────────┘
```

**Request lifecycle:** Every request carries an `X-Correlation-ID`. Authentication validates the JWT signature _and_ checks the Redis blacklist (O(1) lookup) to catch revoked tokens before they reach business logic.

---

## Tech Stack

### Backend

| Technology | Version | Role |
|-----------|---------|------|
| ASP.NET Core | 10 | Web API framework |
| Entity Framework Core | 10 | ORM + migrations + optimistic concurrency |
| PostgreSQL | 16 | Primary database — ACID, `decimal(19,4)` |
| Redis | 7 | JWT blacklist — O(1) lookup, TTL auto-expiry |
| Serilog | latest | Structured logging with correlation IDs |
| FluentValidation | latest | Declarative request validation |
| BCrypt.Net-Next | 4.2 | Password hashing — cost factor 12 |
| xUnit + Testcontainers | latest | Unit, integration, and concurrency tests |

### Frontend

| Technology | Version | Role |
|-----------|---------|------|
| React | 19 | UI framework |
| TypeScript | 5 | Type safety |
| Vite | 8 | Build tool and dev server |
| TanStack Query | 5 | Server state management + cache invalidation |
| Zustand | 5 | Client auth state (in-memory access token) |
| Axios | latest | HTTP client + auto-refresh interceptor |
| React Hook Form + Zod | latest | Form management + client-side validation |
| Tailwind CSS | 4 | Utility-first styling |

### Infrastructure

| Service | Purpose |
|---------|---------|
| Docker Compose | Local 4-service stack (frontend, backend, postgres, redis) |
| GitHub Actions | CI/CD — build → test → auto-deploy |
| Render | Backend hosting (Docker runtime) |
| Vercel | Frontend hosting (static) |
| Supabase | Managed PostgreSQL 16 |
| Upstash | Managed Redis 7 |

---

## Key Engineering Decisions

This section explains _why_ specific patterns were chosen — not just what they are.

### Idempotency Keys — preventing double-charges on retry

**Problem:** A user taps "Transfer". The request reaches the server, commits, but the response is lost in transit. The client retries. Without protection, money is deducted twice.

**Solution:** The client sends a UUID `X-Idempotency-Key` header (required on deposit, withdraw and transfer). The server stores the key and serialized response **within the same database transaction** as the wallet update. A retry finds the existing key and returns the cached response without re-executing.

The critical detail: the idempotency key is saved inside the same `BeginTransactionAsync` block as the wallet mutation. If the key save fails (duplicate), the wallet update rolls back. There is no window where money moves but no key is recorded.

Keys are scoped per user (unique on user, endpoint and key), so one user's key can never replay another user's response. The server also stores a SHA-256 of the request body: reusing a key with a different body returns `422` instead of silently replaying the old result.

### Optimistic Locking — preventing race conditions

**Problem:** Two withdrawal requests arrive simultaneously for the same wallet. Both read a balance of ฿500. Both deduct ฿400. Both try to write ฿100. Without protection, the second write silently wins and the balance is wrong.

**Solution:** Each `Wallet` row has a `RowVersion` (Guid) column. On every update, EF Core appends `WHERE RowVersion = <original_value>` to the SQL. If another transaction already changed the row, zero rows are updated and EF throws `DbUpdateConcurrencyException`. The losing transaction gets a `409 Conflict` and the client retries with the same idempotency key — which now returns the cached result from the winning transaction.

This was chosen over pessimistic locking (SELECT FOR UPDATE) because it avoids deadlock risk and performs better under the expected read-heavy workload. See [ADR-004](docs/adr.md#adr-004-optimistic-locking-vs-pessimistic-locking) for the full trade-off analysis.

### Append-only Ledger — immutable financial audit trail

**Problem:** Updating a balance column in place destroys history. You cannot reconstruct what happened, cannot reconcile, cannot answer "what was this wallet's balance on March 15th at 14:23?"

**Solution:** Every wallet operation appends `LedgerEntry` rows that are never updated or deleted: a deposit writes one `Credit`, a withdrawal one `Debit`, and a transfer a paired `Debit` (source) and `Credit` (destination) in the same transaction. Each entry stores `BalanceAfter`, so the wallet's `Balance` column is only a running cache; the authoritative record is the ledger, and the balance at any point in time is the `BalanceAfter` of the last entry before that moment.

**Next step:** full double-entry bookkeeping, where deposits and withdrawals post against a system settlement wallet so that every transaction's debits equal its credits.

### Redis JWT Blacklist — immediate logout

**Problem:** JWTs are stateless. A standard logout that just deletes the client token still leaves the signed token valid until expiry (15 minutes). A stolen token can be used for up to 15 minutes after the user logs out.

**Solution:** On logout, the `jti` (JWT ID) claim is written to Redis with a TTL matching the token's remaining lifetime. The `OnTokenValidated` event handler checks Redis on every authenticated request. If the `jti` is present, the request is rejected immediately. When the JWT expires naturally, the Redis key expires too — no cleanup job needed.

---

## Quick Start

**Requirement:** Docker Desktop only.

```bash
git clone https://github.com/tawangno/WalletApp.git
cd WalletApp

cp .env.example .env
# Edit .env — set JWT_SECRET to a random 32+ character string
# Generate one with: openssl rand -base64 32

docker compose up --build
```

| Service | URL |
|---------|-----|
| Frontend | http://localhost:3000 |
| Backend API | http://localhost:8080 |
| Swagger UI | http://localhost:8080/swagger |

EF Core migrations run automatically on backend startup. No manual steps required.

---

## Environment Variables

```bash
# Database
POSTGRES_DB=walletdb
POSTGRES_USER=walletuser
POSTGRES_PASSWORD=walletpass

# JWT — must be 32+ characters
# Generate: openssl rand -base64 32
JWT_SECRET=your-secret-key-at-least-32-characters-long
JWT_ISSUER=WalletApp
JWT_AUDIENCE=WalletApp

# CORS — comma-separated list of allowed origins
ALLOWED_ORIGINS=http://localhost:3000

# Frontend
VITE_API_URL=http://localhost:8080
```

See [.env.example](.env.example) for all variables with descriptions.

---

## API Reference

All endpoints return a consistent envelope:

```json
{
  "success": true,
  "data": { },
  "error": null,
  "correlationId": "3fa85f64-5717-4562-b3fc-2c963f66afa6"
}
```

### Authentication

```http
POST /api/auth/register
Content-Type: application/json

{
  "email": "alice@example.com",
  "password": "Secret123!",
  "firstName": "Alice",
  "lastName": "Smith"
}
```

```http
POST /api/auth/login
Content-Type: application/json

{ "email": "alice@example.com", "password": "Secret123!" }
```

```
POST /api/auth/refresh    — Renew access token using refresh token
POST /api/auth/logout     — Blacklist JWT jti in Redis + revoke refresh token in DB
```

### Wallet Operations

```http
GET /api/wallets/me
Authorization: Bearer <access_token>
```

```http
POST /api/wallets/deposit
Authorization: Bearer <access_token>
X-Idempotency-Key: 550e8400-e29b-41d4-a716-446655440000
Content-Type: application/json

{ "amount": 1000.00, "description": "Top up" }
```

```http
POST /api/wallets/withdraw
Authorization: Bearer <access_token>
X-Idempotency-Key: <uuid>
Content-Type: application/json

{ "amount": 500.00, "description": "ATM withdrawal" }
```

```http
POST /api/wallets/transfer
Authorization: Bearer <access_token>
X-Idempotency-Key: <uuid>
Content-Type: application/json

{
  "destinationWalletId": "a3bb189e-8bf9-3888-9912-ace4e6543002",
  "amount": 200.00,
  "description": "Rent payment"
}
```

**Amount constraints:** `0.0001` – `1,000,000`, max 4 decimal places.

**Response codes:**

| Code | Meaning |
|------|---------|
| `200` | Success — returns `TransactionResponse` |
| `400` | Insufficient balance or validation error |
| `409` | Optimistic lock conflict — retry with the same idempotency key |
| `422` | Idempotency key already used with a different request body |
| `429` | Rate limit exceeded |

### Transactions

```http
GET /api/transactions?page=1&pageSize=15&type=Deposit&status=Completed&from=2026-01-01&to=2026-12-31
Authorization: Bearer <access_token>

GET /api/transactions/{id}
Authorization: Bearer <access_token>
```

| Parameter | Accepted values | Default |
|-----------|----------------|---------|
| `type` | `Deposit`, `Withdrawal`, `Transfer` | all |
| `status` | `Pending`, `Completed`, `Failed` | all |
| `from` / `to` | ISO 8601 date string | unbounded |
| `page` / `pageSize` | integer | `1` / `15` |

### Admin _(requires `Role = Admin`)_

```
GET   /api/admin/users?page=1&search=alice         — All users with wallet balances
PATCH /api/admin/users/{id}/toggle-status          — Enable / disable an account
GET   /api/admin/transactions?page=1&type=Transfer — All system transactions with owner email
```

### Health

```
GET /health   — Returns DB + Redis connectivity status
```

---

## Testing

```bash
cd backend

# Unit tests only — no Docker required
dotnet test tests/WalletApp.Tests --filter "Category=Unit"

# All tests including integration — requires Docker for Testcontainers
dotnet test tests/WalletApp.Tests
```

| Type | What is tested |
|------|---------------|
| **Unit** | All FluentValidation rules — `DepositRequest`, `WithdrawRequest`, `TransferRequest` (18 test cases) |
| **Integration** | `WalletService` against a real PostgreSQL instance via Testcontainers — deposit, withdraw, transfer, insufficient balance, idempotency deduplication, per-user key scoping, key reuse with a different body, pagination, date range filtering (18 test cases) |
| **Concurrency** | 4 test cases: 10 concurrent deposits (balance equals sum of successful operations), 10 concurrent withdrawals (balance never goes negative), sequential correctness, and 5 concurrent calls with the same idempotency key (charges only once) |

**Why Testcontainers instead of mocking?** Mocking the database hides EF Core query translation bugs and migration issues. A concurrency test against an in-memory mock is meaningless because the isolation model is completely different. The integration tests use a real PostgreSQL container — the same engine that runs in production.

---

## Project Structure

```
WalletApp/
├── backend/
│   ├── src/WalletApp.API/
│   │   ├── Controllers/          AuthController, WalletController, TransactionController, AdminController
│   │   ├── Services/             WalletService, AuthService, TransactionService, AdminService, AuditService, TokenCacheService
│   │   ├── Services/Interfaces/  Interface contracts decoupled from implementation
│   │   ├── Models/
│   │   │   ├── Entities/         User, Wallet, Transaction, LedgerEntry, RefreshToken, BlacklistedToken, IdempotencyKey, AuditLog
│   │   │   └── DTOs/             Request/Response types per domain (Auth, Wallet, Transaction, Admin)
│   │   ├── Data/                 AppDbContext, EF configurations, migrations
│   │   ├── Extensions/           ServiceExtensions — DI, JWT, Redis, Swagger, RateLimit
│   │   ├── Middleware/           CorrelationIdMiddleware, ExceptionHandlingMiddleware
│   │   ├── Validators/           FluentValidation rules — one class per request type
│   │   └── Common/               ApiResponse<T>, PaginatedResult<T>, DomainException
│   └── tests/WalletApp.Tests/
│       ├── Unit/                 ValidatorTests — all FluentValidation rules
│       ├── Integration/          WalletServiceTests — real PostgreSQL via Testcontainers
│       └── Concurrency/          ConcurrencyTests — 10 concurrent withdrawals
├── frontend/src/
│   ├── api/                      Axios modules per domain (auth, wallet, transactions, admin)
│   ├── pages/
│   │   ├── auth/                 LoginPage, RegisterPage
│   │   ├── dashboard/            DashboardPage — balance card + recent transactions
│   │   ├── wallet/               WalletPage — deposit, withdraw, transfer forms
│   │   ├── transactions/         TransactionsPage — table + filters + pagination
│   │   └── admin/                AdminPage — users tab, transactions tab
│   ├── store/                    Zustand auth store — token, user, login/logout actions
│   ├── components/ui/            Alert, Badge, ErrorBoundary, Layout, ProtectedRoute, Spinner
│   ├── types/                    Shared TypeScript interfaces — ApiResponse, User, Wallet, Transaction, PaginatedResult
│   └── lib/                      Router configuration, React Query client setup
├── docs/
│   ├── architecture.md           Sequence diagram, ER diagram, deployment diagram (Mermaid)
│   └── adr.md                    4 Architecture Decision Records with trade-off analysis
├── .github/workflows/ci-cd.yml   GitHub Actions — build → test → deploy (Render + Vercel)
├── docker-compose.yml            Local 4-service stack
├── render.yaml                   Render production deployment config
└── .env.example                  All environment variables with descriptions
```

---

## Database Schema

The append-only ledger means the wallet `Balance` column is a cache. The authoritative record is the immutable `LedgerEntries` table.

| Table | Purpose | Notable columns |
|-------|---------|-----------------|
| `Users` | Accounts | `Email`, `PasswordHash`, `Role`, `IsActive` |
| `Wallets` | Balances | `Balance decimal(19,4)`, `Currency`, `RowVersion`, `IsActive` |
| `Transactions` | Operation metadata | `Type`, `Status`, `Amount`, `IdempotencyKey` |
| `LedgerEntries` | Immutable audit trail | `EntryType (Debit/Credit)`, `Amount`, `BalanceAfter` |
| `RefreshTokens` | Token storage | `Token`, `ExpiresAt`, `RevokedAt`, `IsRevoked` |
| `BlacklistedTokens` | Revoked JTIs | `Jti`, `ExpiresAt` |
| `IdempotencyKeys` | Request deduplication | `Key`, `Endpoint`, `ResponseBody`, `ExpiresAt` |
| `AuditLogs` | Action history | `Action`, `OldValues`, `NewValues`, `IpAddress` |

---

## Architecture Decision Records

| Decision | Choice | Short rationale |
|----------|--------|----------------|
| **Auth mechanism** | JWT (15 min) + Refresh Token Rotation | Stateless — scales horizontally; revocable via Redis blacklist |
| **Ledger design** | Append-only, `BalanceAfter` per entry | Immutable history; balance reconstructible at any timestamp; supports reconciliation |
| **Concurrency control** | Optimistic locking (`RowVersion`) | Higher throughput than row locks; no deadlock risk; native EF Core support |
| **Idempotency** | Key + response stored in DB | Atomic with wallet update — no window where money moves without a recorded key |
| **Token revocation** | Redis blacklist on `jti` | O(1) lookup; TTL auto-expiry eliminates cleanup jobs |
| **Refresh tokens** | SHA-256 hash stored, atomic rotation, reuse revokes all sessions | A database leak exposes no usable token; a stolen token is detected on reuse |
| **Validation** | FluentValidation with auto-validate | Rules in separate, testable classes; reusable across layers |
| **Test database** | Testcontainers (real PostgreSQL) | Mock databases cannot catch query translation bugs or migration issues |

Full trade-off analysis in [docs/adr.md](docs/adr.md).

---

## Documentation

- [docs/architecture.md](docs/architecture.md) — API sequence diagram, full ER diagram, deployment architecture (Mermaid)
- [docs/adr.md](docs/adr.md) — Architecture Decision Records with context, decision, and consequences for each choice
