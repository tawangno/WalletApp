# WalletApp — Payment Gateway / Wallet System

A production-style full-stack wallet system demonstrating backend architecture, authentication, financial data modeling, concurrency control, and cloud deployment.

**Tech Stack:** ASP.NET Core 10 · React + TypeScript · PostgreSQL 16 · Redis 7 · Docker · GitHub Actions

---

## Features

- **JWT Authentication** — short-lived access token (15 min) + refresh token rotation + Redis blacklist on logout
- **Wallet Operations** — deposit, withdraw, transfer with full validation
- **Double-Entry Ledger** — every transaction creates Debit + Credit entries for complete auditability
- **Idempotency Keys** — `X-Idempotency-Key` header prevents duplicate charges on client retry
- **Optimistic Concurrency** — `RowVersion`-based locking protects against race conditions; returns 409 on conflict
- **Role-based Access** — User / Admin roles with protected admin endpoints
- **Admin Panel** — user management (enable/disable) + system-wide transaction monitoring
- **Rate Limiting** — 60 requests/minute per IP via ASP.NET Core Rate Limiter
- **Structured Logging** — Serilog with correlation ID on every request
- **Test Suite** — unit tests, integration tests (Testcontainers PostgreSQL), and concurrency tests

---

## Quick Start (Docker)

**Requirements:** Docker Desktop

```bash
# 1. Clone the repo
git clone <repo-url>
cd Portfolio

# 2. Copy env file
cp .env.example .env

# 3. Start everything
docker compose up --build
```

| Service | URL |
|---------|-----|
| Frontend | http://localhost:3000 |
| Backend API | http://localhost:8080 |
| Swagger UI | http://localhost:8080/swagger |

That's it. The backend automatically runs EF Core migrations on startup.

---

## Environment Variables

Copy `.env.example` to `.env` and fill in values before running.

| Variable | Description | Default |
|----------|-------------|---------|
| `POSTGRES_DB` | PostgreSQL database name | `walletdb` |
| `POSTGRES_USER` | PostgreSQL username | `walletuser` |
| `POSTGRES_PASSWORD` | PostgreSQL password | `walletpass` |
| `JWT_SECRET` | Secret key for signing JWT tokens (min 32 chars) | change in production |
| `JWT_ISSUER` | JWT issuer claim | `WalletApp` |
| `JWT_AUDIENCE` | JWT audience claim | `WalletApp` |

> **Production note:** Never commit `.env` to git. Use a secret manager or CI/CD environment variables.

---

## API Reference

### Authentication

```http
# Register
POST /api/auth/register
Content-Type: application/json

{
  "email": "alice@example.com",
  "password": "Secret123!",
  "firstName": "Alice",
  "lastName": "Smith"
}

# Login → get access token + refresh token
POST /api/auth/login
Content-Type: application/json

{
  "email": "alice@example.com",
  "password": "Secret123!"
}

# All subsequent requests:
Authorization: Bearer <access_token>
```

### Wallet Operations

```http
# Get wallet
GET /api/wallets/me
Authorization: Bearer <token>

# Deposit — use a unique UUID per request to prevent duplicates
POST /api/wallets/deposit
Authorization: Bearer <token>
X-Idempotency-Key: 550e8400-e29b-41d4-a716-446655440000
Content-Type: application/json

{
  "amount": 1000.00,
  "description": "Top-up"
}

# Withdraw
POST /api/wallets/withdraw
Authorization: Bearer <token>
X-Idempotency-Key: 550e8400-e29b-41d4-a716-446655440001
Content-Type: application/json

{
  "amount": 500.00,
  "description": "ATM"
}

# Transfer to another wallet
POST /api/wallets/transfer
Authorization: Bearer <token>
X-Idempotency-Key: 550e8400-e29b-41d4-a716-446655440002
Content-Type: application/json

{
  "destinationWalletId": "a3bb189e-8bf9-3888-9912-ace4e6543002",
  "amount": 200.00,
  "description": "Rent"
}
```

### Transaction History

```http
# Paginated history with optional filters
GET /api/transactions?page=1&pageSize=15&type=Deposit&status=Completed&from=2026-01-01&to=2026-12-31
Authorization: Bearer <token>

# Single transaction
GET /api/transactions/{id}
Authorization: Bearer <token>
```

### Admin Endpoints (Admin role required)

```http
# List all users
GET /api/admin/users?page=1&pageSize=20&search=alice
Authorization: Bearer <admin_token>

# Enable / disable a user
PATCH /api/admin/users/{id}/toggle-status
Authorization: Bearer <admin_token>

# All transactions in the system
GET /api/admin/transactions?page=1&type=Transfer&status=Completed
Authorization: Bearer <admin_token>
```

### Standard Response Format

All endpoints return the same envelope:

```json
{
  "success": true,
  "data": { ... },
  "error": null,
  "correlationId": "3fa85f64-5717-4562-b3fc-2c963f66afa6"
}
```

Error response:

```json
{
  "success": false,
  "data": null,
  "error": "Insufficient balance.",
  "correlationId": "3fa85f64-5717-4562-b3fc-2c963f66afa6"
}
```

---

## Running Tests

```bash
cd backend

# Unit tests only (no Docker required)
dotnet test tests/WalletApp.Tests --filter "Category=Unit"

# All tests (requires Docker for Testcontainers)
dotnet test tests/WalletApp.Tests
```

**Test coverage:**
- **19 unit tests** — FluentValidation rules for all request DTOs
- **Integration tests** — WalletService operations against a real PostgreSQL container (Testcontainers)
- **Concurrency tests** — 10 parallel deposits/withdrawals verify balance integrity; idempotency under concurrent retry

---

## Project Structure

```
Portfolio/
├── backend/
│   ├── src/WalletApp.API/
│   │   ├── Controllers/        # Auth, Wallet, Transaction, Admin
│   │   ├── Services/           # Business logic + interfaces
│   │   ├── Models/
│   │   │   ├── Entities/       # EF Core entity models
│   │   │   └── DTOs/           # Request/response DTOs
│   │   ├── Data/               # AppDbContext + EF configurations
│   │   ├── Middleware/         # CorrelationId, ExceptionHandling
│   │   ├── Validators/         # FluentValidation validators
│   │   └── Extensions/         # ServiceExtensions (DI wiring)
│   └── tests/WalletApp.Tests/
│       ├── Unit/               # ValidatorTests
│       ├── Integration/        # WalletServiceTests (Testcontainers)
│       └── Concurrency/        # ConcurrencyTests
├── frontend/
│   └── src/
│       ├── api/                # axios API modules (auth, wallet, transactions, admin)
│       ├── components/ui/      # Shared: Layout, Badge, Spinner, Alert, ProtectedRoute
│       ├── pages/              # auth/, dashboard/, wallet/, transactions/, admin/
│       ├── store/              # zustand auth store
│       └── types/              # TypeScript interfaces
├── docs/
│   ├── architecture.md         # Mermaid diagrams: API flow, DB schema, deployment
│   └── adr.md                  # Architecture Decision Records (4 decisions)
├── docker-compose.yml
└── .env.example
```

---

## Architecture

See [docs/architecture.md](docs/architecture.md) for:
- API request flow (sequence diagram)
- Database schema with double-entry ledger (ER diagram)
- Deployment architecture diagram

See [docs/adr.md](docs/adr.md) for the reasoning behind key technical decisions:
- ADR-001: JWT + Refresh Token vs Session-based Auth
- ADR-002: Double-Entry Ledger vs Single Balance Column
- ADR-003: Idempotency Keys for Financial Operations
- ADR-004: Optimistic Locking vs Pessimistic Locking
