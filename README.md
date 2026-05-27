# WalletApp

**ระบบกระเป๋าเงินดิจิทัล Full-Stack ระดับ Production**

สร้างขึ้นเพื่อแก้ปัญหาจริงในระบบการเงิน ไม่ใช่แค่ CRUD ทั่วไป: ป้องกันการตัดเงินซ้ำเมื่อ Client Retry, จัดการ Concurrent Write บน Wallet เดียวกัน, Revoke Token ได้ทันทีหลัง Logout, และ Audit Trail ที่ย้อนหลังได้ทุกเวลา

![CI/CD](https://github.com/tawangno/Portfolio/actions/workflows/ci-cd.yml/badge.svg)
![ASP.NET Core](https://img.shields.io/badge/ASP.NET_Core-10-512BD4?logo=dotnet)
![React](https://img.shields.io/badge/React-19-61DAFB?logo=react)
![TypeScript](https://img.shields.io/badge/TypeScript-5-3178C6?logo=typescript)
![PostgreSQL](https://img.shields.io/badge/PostgreSQL-16-4169E1?logo=postgresql)
![Redis](https://img.shields.io/badge/Redis-7-DC382D?logo=redis)
![Docker](https://img.shields.io/badge/Docker-Compose-2496ED?logo=docker)

---

## Live Demo

| | URL |
|-|-----|
| **Frontend** | [wallet-app.vercel.app](https://wallet-app.vercel.app) |
| **API** | [wallet-api.onrender.com](https://wallet-api.onrender.com) |
| **Swagger** | [wallet-api.onrender.com/swagger](https://wallet-api.onrender.com/swagger) |

> **Test Account:** `demo@example.com` / `Demo1234!`
> **Admin Account:** `admin@example.com` / `Admin1234!`

---

## ทำไม Project นี้ถึงต่างจาก Portfolio ทั่วไป

Portfolio Wallet ส่วนใหญ่มองเงินเป็นแค่ตัวเลข Project นี้ไม่ใช่ ระบบการเงินจริงต้องตอบคำถามเหล่านี้ได้:

- ถ้าผู้ใช้กด "โอนเงิน" สองครั้งเพราะ Network Timeout — เงินจะถูกหักซ้ำหรือไม่?
- ถ้ามีสอง Request พร้อมกันมาตัดเงินจาก Wallet เดียวกัน — จะป้องกัน Balance ติดลบได้อย่างไร?
- หลัง Logout แล้ว — Token ที่หลุดออกไปจะยังใช้งานได้อยู่หรือไม่?
- จะย้อนดู Balance ของ Wallet ณ เวลาใดเวลาหนึ่งในอดีตได้อย่างไร?

Project นี้ตอบทุกคำถาม พร้อม Architecture Decision Records ที่อธิบายเหตุผลเบื้องหลังทุก Decision

---

## System Architecture

```
┌─────────────────────────────────────────────────────────┐
│                  Client (React SPA)                      │
│   Zustand AuthStore │ React Query │ Axios Interceptors   │
└──────────────────────────┬──────────────────────────────┘
                           │ HTTPS + Bearer JWT
┌──────────────────────────▼──────────────────────────────┐
│               ASP.NET Core 10 API                        │
│  CorrelationId → RateLimit → JwtAuth → FluentValidation  │
│  ┌───────────┐  ┌──────────────┐  ┌──────────────────┐  │
│  │AuthService│  │WalletService │  │TransactionService│  │
│  └───────────┘  └──────────────┘  └──────────────────┘  │
│  ┌────────────────────────────────────────────────────┐  │
│  │       EF Core 10 + Execution Strategy (retry)      │  │
│  └───────────────────────┬────────────────────────────┘  │
└──────────────────────────┼──────────────────────────────┘
               ┌───────────┴───────────┐
        ┌──────▼──────┐         ┌──────▼──────┐
        │ PostgreSQL  │         │    Redis     │
        │  (Supabase) │         │  (Upstash)   │
        │ ACID Wallet │         │ JWT Blacklist│
        │  + Ledger   │         │ + TTL Expiry │
        └─────────────┘         └─────────────┘
```

---

## Tech Stack

### Backend
| เทคโนโลยี | เวอร์ชัน | บทบาท |
|-----------|---------|-------|
| ASP.NET Core | 10 | Web API Framework |
| Entity Framework Core | 10 | ORM + Migration + Optimistic Concurrency |
| PostgreSQL | 16 | Primary Database (ACID, `decimal(19,4)`) |
| Redis | 7 | JWT Blacklist (O(1) lookup + TTL auto-expiry) |
| Serilog | latest | Structured Logging พร้อม Correlation ID |
| FluentValidation | latest | Request Validation แบบ Declarative |
| xUnit + Testcontainers | latest | Unit, Integration & Concurrency Tests |

### Frontend
| เทคโนโลยี | เวอร์ชัน | บทบาท |
|-----------|---------|-------|
| React | 19 | UI Framework |
| TypeScript | 5 | Type Safety |
| Vite | latest | Build Tool |
| React Query (TanStack) | latest | Server State + Caching |
| Zustand | latest | Auth State (in-memory token) |
| Axios | latest | HTTP Client + Auto-refresh Interceptor |
| React Hook Form + Zod | latest | Form + Client-side Validation |
| Tailwind CSS | 4 | Utility-first Styling |

### Infrastructure
Docker Compose · Render · Vercel · Supabase · Upstash Redis · GitHub Actions CI/CD

---

## Features

### ความปลอดภัย (Security)

- **JWT + Refresh Token Rotation** — Access Token อายุ 15 นาที + Refresh Token 7 วัน พร้อม Rotation ทุกครั้งที่ Refresh
- **Redis Token Blacklist** — Revoke Token ทันทีหลัง Logout โดยตรวจ `jti` claim ใน Redis ผ่าน `OnTokenValidated` event — ไม่ต้อง Query DB ทุก Request
- **BCrypt (Cost Factor 12)** — Password Hashing ที่ปลอดภัย
- **Rate Limiting** — 60 req/นาที ต่อ IP ผ่าน ASP.NET Core Rate Limiter (Fixed Window)
- **Role-based Authorization** — `User` และ `Admin` แยกสิทธิ์ด้วย `[Authorize(Roles = "Admin")]`

### Financial Integrity (ความถูกต้องทางการเงิน)

- **Double-Entry Ledger** — ทุก Transaction สร้าง Debit + Credit LedgerEntry — สามารถ Reconstruct Balance ณ เวลาใดก็ได้ และ Reconcile ได้ทุกเวลา
- **Idempotency Keys** — Header `X-Idempotency-Key` (UUID) ป้องกันการตัดเงินซ้ำเมื่อ Client Retry — เก็บ Response เดิมไว้ใน DB ภายใน Transaction เดียวกับ Wallet Update
- **Optimistic Locking** — `RowVersion` (Guid) บน Wallets Table ป้องกัน Race Condition — คืน `409 Conflict` เมื่อ Concurrent Write ชนกัน
- **Decimal Precision** — `decimal(19,4)` ใน DB + `decimal` ใน C# ป้องกัน Floating-point Error
- **DB Retry Policy** — EF Core `EnableRetryOnFailure(maxRetryCount: 3)` สำหรับ Transient Error จาก PostgreSQL

### Core Features

- Deposit / Withdraw / Transfer แบบ Atomic พร้อมตรวจสอบยอดอัตโนมัติ
- Transaction History แบบ Paginated พร้อม Filter ตามประเภท, สถานะ, ช่วงวันที่
- Admin Panel — ดูรายชื่อผู้ใช้พร้อม Balance, Toggle สถานะบัญชี, ดู Transaction ทั้งระบบ
- Structured Logging ด้วย Serilog พร้อม `X-Correlation-ID` ทุก Request
- Audit Log บันทึกทุก Action พร้อม IP Address และ Old/New Values
- Swagger UI พร้อม XML Documentation และ JWT Bearer Auth ในตัว

---

## Quick Start

**ต้องการ:** Docker Desktop เท่านั้น

```bash
git clone https://github.com/tawangno/Portfolio.git
cd Portfolio

cp .env.example .env        # แก้ไข JWT_SECRET ให้มีความยาว 32+ ตัวอักษร

docker compose up --build
```

| Service | URL |
|---------|-----|
| Frontend | http://localhost:3000 |
| Backend API | http://localhost:8080 |
| Swagger UI | http://localhost:8080/swagger |

Backend รัน EF Core Migration อัตโนมัติตอนเริ่มต้น ไม่ต้องทำเพิ่ม

---

## Environment Variables

```bash
# Database
POSTGRES_DB=walletdb
POSTGRES_USER=walletuser
POSTGRES_PASSWORD=walletpass

# JWT (ต้องยาวอย่างน้อย 32 ตัวอักษร)
# สร้างด้วย: openssl rand -base64 32
JWT_SECRET=your-secret-key-at-least-32-characters
JWT_ISSUER=WalletApp
JWT_AUDIENCE=WalletApp

# CORS
ALLOWED_ORIGINS=http://localhost:3000

# Frontend
VITE_API_URL=http://localhost:8080
```

ดูตัวแปรทั้งหมดได้ใน [.env.example](.env.example)

---

## API Reference

ทุก Endpoint ตอบในรูปแบบเดียวกัน:

```json
{
  "success": true,
  "data": { ... },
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

# Response
{
  "accessToken": "eyJhbGci...",
  "refreshToken": "d9f2a...",
  "expiresAt": "2026-05-27T12:15:00Z"
}
```

```http
POST /api/auth/refresh        # ต่ออายุ Access Token ด้วย Refresh Token
POST /api/auth/logout         # Blacklist jti ใน Redis + Revoke Refresh Token ใน DB
```

### Wallet Operations

```http
GET /api/wallets/me
Authorization: Bearer <token>

# Response: { "id": "...", "balance": 1500.0000, "currency": "THB", "isActive": true }
```

```http
POST /api/wallets/deposit
Authorization: Bearer <token>
X-Idempotency-Key: 550e8400-e29b-41d4-a716-446655440000   # UUID ใหม่ทุก Operation
Content-Type: application/json

{ "amount": 1000.00, "description": "เติมเงิน" }
```

```http
POST /api/wallets/withdraw
Authorization: Bearer <token>
X-Idempotency-Key: <uuid>
Content-Type: application/json

{ "amount": 500.00, "description": "ถอนเงิน" }
```

```http
POST /api/wallets/transfer
Authorization: Bearer <token>
X-Idempotency-Key: <uuid>
Content-Type: application/json

{
  "destinationWalletId": "a3bb189e-8bf9-3888-9912-ace4e6543002",
  "amount": 200.00,
  "description": "โอนค่าเช่า"
}
```

**Validation:** Amount ต้องอยู่ระหว่าง `0.0001` ถึง `1,000,000` และมีทศนิยมไม่เกิน 4 ตำแหน่ง

**Response Codes:**
- `200` — สำเร็จ คืน TransactionResponse พร้อม LedgerEntry ที่สร้าง
- `400` — ยอดไม่พอ หรือ Validation Error
- `409` — Optimistic Lock Conflict → Client ควร Retry ด้วย Idempotency Key เดิม

### Transactions

```http
GET /api/transactions?page=1&pageSize=15&type=Deposit&status=Completed&from=2026-01-01&to=2026-12-31
Authorization: Bearer <token>

GET /api/transactions/{id}
Authorization: Bearer <token>
```

| Parameter | ค่าที่รองรับ | Default |
|-----------|------------|---------|
| `type` | `Deposit`, `Withdrawal`, `Transfer` | ทั้งหมด |
| `status` | `Pending`, `Completed`, `Failed` | ทั้งหมด |
| `from` / `to` | ISO 8601 Date | ไม่จำกัด |
| `page` / `pageSize` | number | 1 / 15 |

### Admin (ต้องการ Role = Admin)

```http
GET   /api/admin/users?page=1&pageSize=20&search=alice
# คืนรายชื่อผู้ใช้ทั้งหมดพร้อมยอด Wallet Balance

PATCH /api/admin/users/{id}/toggle-status
# Toggle isActive — ผู้ใช้ที่ปิดใช้งานจะ Login ไม่ได้

GET   /api/admin/transactions?page=1&pageSize=20&type=Transfer&status=Completed
# Transaction ทั้งระบบพร้อม Email ของเจ้าของ Wallet
```

---

## Tests

```bash
cd backend

# Unit Tests เท่านั้น (ไม่ต้องใช้ Docker)
dotnet test tests/WalletApp.Tests --filter "Category=Unit"

# ทุก Test รวม Integration (ต้องการ Docker สำหรับ Testcontainers)
dotnet test tests/WalletApp.Tests
```

| ประเภท | รายละเอียด |
|--------|-----------|
| **Unit** | FluentValidation Rules — DepositRequest, WithdrawRequest, TransferRequest, RegisterRequest, LoginRequest |
| **Integration** | WalletService กับ PostgreSQL จริงผ่าน Testcontainers — Deposit, Withdraw, Transfer, Insufficient Balance, Idempotency, Pagination |
| **Concurrency** | 10 Withdrawal พร้อมกันบน Wallet เดียว — ตรวจสอบว่า Balance ไม่ติดลบและ Optimistic Lock ทำงานถูกต้อง |

---

## Project Structure

```
Portfolio/
├── backend/
│   ├── src/WalletApp.API/
│   │   ├── Controllers/          AuthController · WalletController · TransactionController · AdminController
│   │   ├── Services/             WalletService · AuthService · TransactionService · AdminService · AuditService · TokenCacheService
│   │   ├── Services/Interfaces/  Interface contracts แยกออกจาก Implementation
│   │   ├── Models/
│   │   │   ├── Entities/         User · Wallet · Transaction · LedgerEntry · RefreshToken · BlacklistedToken · IdempotencyKey · AuditLog
│   │   │   └── DTOs/             Request/Response แยกตาม Domain (Auth · Wallet · Transaction · Admin)
│   │   ├── Data/                 AppDbContext · EF Configurations · Migrations
│   │   ├── Extensions/           ServiceExtensions (DI · JWT · Redis · Swagger · RateLimit)
│   │   ├── Middleware/           CorrelationIdMiddleware · ExceptionHandlingMiddleware
│   │   ├── Validators/           FluentValidation Rules (Deposit · Withdraw · Transfer · Register · Login)
│   │   └── Common/               ApiResponse<T> · PaginatedResult<T>
│   └── tests/WalletApp.Tests/
│       ├── Unit/                 ValidatorTests — ทดสอบ FluentValidation Rules ทุกตัว
│       ├── Integration/          WalletServiceTests — PostgreSQL จริงผ่าน Testcontainers
│       └── Concurrency/          ConcurrencyTests — 10 concurrent withdrawals
├── frontend/src/
│   ├── api/                      Axios Modules แยกตาม Domain (auth · wallet · transactions · admin)
│   ├── pages/
│   │   ├── auth/                 LoginPage · RegisterPage
│   │   ├── dashboard/            DashboardPage (Balance + Recent Transactions)
│   │   ├── wallet/               WalletPage (Deposit · Withdraw · Transfer)
│   │   ├── transactions/         TransactionsPage (Table + Filter + Pagination)
│   │   └── admin/                AdminPage (Users Tab · Transactions Tab)
│   ├── store/                    Zustand Auth Store (token · user · actions)
│   └── components/ui/            Alert · Badge · ErrorBoundary · Layout · ProtectedRoute · Spinner
├── docs/
│   ├── architecture.md           Sequence Diagram · ER Diagram · Deployment Diagram (Mermaid)
│   └── adr.md                    4 Architecture Decision Records พร้อม Trade-off Analysis
├── .github/workflows/ci-cd.yml   GitHub Actions: Build → Test → Deploy (Render + Vercel)
├── docker-compose.yml            Local 4-service stack (frontend · backend · postgres · redis)
├── render.yaml                   Render Production Deployment Config
└── .env.example                  ตัวแปร Environment ทั้งหมดพร้อม Description
```

---

## Architecture Decisions

| การตัดสินใจ | ที่เลือก | เหตุผลสั้น |
|------------|---------|-----------|
| **Auth** | JWT (15 นาที) + Refresh Token Rotation | Stateless — Scale แนวนอนได้, Revoke ได้ผ่าน Redis Blacklist |
| **Ledger** | Double-Entry | ประวัติ Immutable, Time-travel Query, Reconcile ได้ทุกเวลา |
| **Concurrency** | Optimistic Locking (`RowVersion`) | Throughput ดีกว่า Row Lock, ไม่มี Deadlock Risk, EF Core รองรับ Native |
| **Idempotency** | เก็บ Key + Response ใน DB | อยู่ใน Transaction เดียวกับ Wallet Update — Atomic, ป้องกัน Double-charge |
| **Token Revoke** | Redis Blacklist (`jti`) | O(1) Lookup, TTL Auto-expire ไม่ต้องมี Cleanup Job |
| **Validation** | FluentValidation + Auto-validate | Validation Logic อยู่ใน Class แยก ทดสอบและ Reuse ได้ง่าย |
| **Testing** | Testcontainers (PostgreSQL จริง) | ไม่ใช้ Mock DB — ป้องกัน Migration ผิดพลาดในระบบการเงิน |

ดูรายละเอียดและ Trade-off เต็มใน [docs/adr.md](docs/adr.md)

---

## Documentation

- [docs/architecture.md](docs/architecture.md) — Sequence Diagram (API Flow), ER Diagram (DB Schema), Deployment Diagram
- [docs/adr.md](docs/adr.md) — Architecture Decision Records ทั้ง 4 ข้อพร้อมเหตุผลและ Consequences
