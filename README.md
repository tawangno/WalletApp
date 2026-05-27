# WalletApp

**ระบบกระเป๋าเงินดิจิทัลแบบ Full-Stack สำหรับการชำระเงิน**

สร้างขึ้นเพื่อแก้ปัญหาจริงในระบบการเงิน — ไม่ใช่แค่ CRUD ทั่วไป ได้แก่ การป้องกันการตัดเงินซ้ำ, Race Condition บน Balance, Audit Trail ย้อนหลังได้, และ Token Revocation ที่สมบูรณ์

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

## Tech Stack

### Backend
| เทคโนโลยี | เวอร์ชัน | บทบาท |
|-----------|---------|-------|
| ASP.NET Core | 10 | Web API Framework |
| Entity Framework Core | 10 | ORM + Migration |
| PostgreSQL | 16 | Primary Database |
| Redis | 7 | Token Blacklist + Cache |
| Serilog | latest | Structured Logging |
| FluentValidation | latest | Request Validation |
| xUnit + Testcontainers | latest | Unit & Integration Tests |

### Frontend
| เทคโนโลยี | เวอร์ชัน | บทบาท |
|-----------|---------|-------|
| React | 19 | UI Framework |
| TypeScript | 5 | Type Safety |
| Vite | latest | Build Tool |
| React Query (TanStack) | latest | Server State Management |
| Zustand | latest | Client State (Auth) |
| Axios | latest | HTTP Client + Interceptor |
| React Hook Form + Zod | latest | Form + Validation |
| Tailwind CSS | 4 | Styling |

### Infrastructure
Docker Compose · Render · Vercel · Supabase · Upstash · GitHub Actions

---

## Features

### ความปลอดภัย (Security)

- **JWT Authentication** — Access Token อายุ 15 นาที + Refresh Token Rotation (7 วัน) เก็บใน DB
- **Redis Blacklist** — Revoke Token ได้ทันทีหลัง Logout โดยตรวจ `jti` claim ผ่าน `OnTokenValidated` event ทุก Request โดยไม่ต้อง Query DB
- **BCrypt** — Password Hashing ด้วย Cost Factor 12
- **Rate Limiting** — 60 Request/นาที ต่อ IP ผ่าน ASP.NET Core Rate Limiter (Fixed Window)
- **Role-based Authorization** — `User` และ `Admin` role แยกสิทธิ์ชัดเจนด้วย `[Authorize(Roles = "Admin")]`

### การเงินและความถูกต้อง (Financial Integrity)

- **Double-Entry Ledger** — ทุก Transaction สร้าง Debit + Credit LedgerEntry สามารถ Reconstruct Balance ณ เวลาใดก็ได้
- **Idempotency Keys** — Header `X-Idempotency-Key` (UUID) ป้องกันการตัดเงินซ้ำเมื่อ Client Retry โดยเก็บ Response เดิมไว้ใน DB (TTL 24 ชั่วโมง)
- **Optimistic Locking** — `RowVersion` (Guid) บน Wallets Table ป้องกัน Race Condition บน Balance คืน `409 Conflict` เมื่อ Concurrent Write ชนกัน
- **Decimal Precision** — ใช้ `decimal(19,4)` ป้องกัน Floating-point Error ทางการเงิน
- **DB Retry Policy** — EF Core ตั้ง `EnableRetryOnFailure(maxRetryCount: 3)` สำหรับ Transient Error จาก PostgreSQL

### ฟีเจอร์หลัก (Core Features)

- ฝาก (Deposit) / ถอน (Withdraw) / โอน (Transfer) แบบ Atomic พร้อมตรวจสอบยอดอัตโนมัติ
- ประวัติ Transaction แบบ Paginated พร้อม Filter ตามประเภท, สถานะ, ช่วงวันที่
- Admin Panel — ดูรายชื่อผู้ใช้ทั้งหมดพร้อมยอด Balance, เปิด/ปิดบัญชีผู้ใช้, ดู Transaction ทั้งระบบ
- Structured Logging ด้วย Serilog พร้อม `X-Correlation-ID` ทุก Request สำหรับ End-to-end Tracing
- Audit Log บันทึกทุก Action สำคัญพร้อม IP Address และ Old/New Values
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

# JWT (ใน Production ใช้ Secret จาก Secret Manager)
JWT_SECRET=your-secret-key-at-least-32-characters
JWT_ISSUER=WalletApp
JWT_AUDIENCE=WalletApp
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
X-Idempotency-Key: 550e8400-e29b-41d4-a716-446655440000   # UUID ใหม่ทุก Operation ต่างกัน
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

**กฎ Validation:** Amount ต้องอยู่ระหว่าง `0.0001` ถึง `1,000,000` และมีทศนิยมไม่เกิน 4 ตำแหน่ง

**Response Codes ที่สำคัญ:**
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

**Query Parameters:**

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

# Unit Tests (ไม่ต้องใช้ Docker)
dotnet test tests/WalletApp.Tests --filter "Category=Unit"

# ทุก Test (ต้องการ Docker สำหรับ Testcontainers)
dotnet test tests/WalletApp.Tests
```

| ประเภท | รายละเอียด |
|--------|-----------|
| **Unit** | FluentValidation Rules ทุก DTO (Deposit, Withdraw, Transfer, Register, Login) |
| **Integration** | WalletService กับ PostgreSQL จริงผ่าน Testcontainers — ครอบคลุม Deposit, Withdraw, Transfer, Insufficient Balance |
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
│   │   │   ├── Entities/         User · Wallet · Transaction · LedgerEntry · RefreshToken · IdempotencyKey · AuditLog
│   │   │   └── DTOs/             Request/Response แยกตาม Domain (Auth · Wallet · Transaction · Admin)
│   │   ├── Data/                 AppDbContext · EF Configurations · Migrations
│   │   ├── Extensions/           ServiceExtensions (DI registration · JWT · Redis · Swagger)
│   │   ├── Middleware/           CorrelationIdMiddleware · ExceptionHandlingMiddleware
│   │   ├── Validators/           FluentValidation Rules (DepositRequest · WithdrawRequest · TransferRequest · RegisterRequest · LoginRequest)
│   │   └── Common/               ApiResponse<T> · PaginatedResult<T>
│   └── tests/WalletApp.Tests/
│       ├── Unit/                 Validator Tests (ไม่ต้องใช้ DB)
│       ├── Integration/          Testcontainers — PostgreSQL จริง
│       └── Concurrency/          Parallel Operation Safety (10 concurrent withdrawals)
├── frontend/src/
│   ├── api/                      Axios Modules แยกตาม Domain (auth · wallet · transactions · admin)
│   ├── pages/
│   │   ├── auth/                 LoginPage · RegisterPage
│   │   ├── dashboard/            DashboardPage
│   │   ├── wallet/               WalletPage (Deposit · Withdraw · Transfer)
│   │   ├── transactions/         TransactionsPage (List + Filter)
│   │   └── admin/                AdminPage (Users · Transactions)
│   ├── store/                    Zustand Auth Store (token · user · actions)
│   └── components/ui/            Shared UI Components
├── docs/
│   ├── architecture.md           Sequence Diagram · ER Diagram · Deployment Diagram (Mermaid)
│   └── adr.md                    4 Architecture Decision Records พร้อม Trade-off Analysis
├── docker-compose.yml            Local 4-service stack (frontend · backend · postgres · redis)
├── render.yaml                   Production Deployment Config
└── .env.example                  ตัวแปร Environment ทั้งหมดพร้อม Description
```

---

## Architecture Decisions

| การตัดสินใจ | ที่เลือก | เหตุผลสั้น |
|------------|---------|-----------|
| **Auth** | JWT + Refresh Rotation | Stateless — Scale แนวนอนได้, Revoke ได้ผ่าน Redis Blacklist |
| **Ledger** | Double-Entry | ประวัติ Immutable, Time-travel Query, Reconciliation ได้ทุกเวลา |
| **Concurrency** | Optimistic Locking (`RowVersion`) | Throughput ดีกว่า Row Lock, ไม่มี Deadlock Risk, EF Core รองรับ Native |
| **Idempotency** | เก็บ Key + Response ใน DB | อยู่ใน Transaction เดียวกับ Wallet Update — Atomic, ป้องกัน Double-charge |
| **Token Revoke** | Redis Blacklist (jti) | O(1) Lookup, TTL Auto-expire ไม่ต้องมี Cleanup Job |
| **Validation** | FluentValidation + Auto-validate | Validation Logic อยู่ใน Class แยก ทดสอบได้ง่าย |

ดูรายละเอียดและ Trade-off เต็มใน [docs/adr.md](docs/adr.md)

---

## Documentation

- [docs/architecture.md](docs/architecture.md) — Sequence Diagram (API Flow), ER Diagram (DB Schema), Deployment Diagram
- [docs/adr.md](docs/adr.md) — Architecture Decision Records ทั้ง 4 ข้อพร้อมเหตุผลและ Consequence
