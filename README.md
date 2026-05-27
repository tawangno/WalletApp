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

**Backend:** ASP.NET Core 10 · EF Core 10 · PostgreSQL 16 · Redis 7 · Serilog · FluentValidation · xUnit · Testcontainers

**Frontend:** React 19 · TypeScript · Vite · React Query · Zustand · Axios · React Hook Form · Zod · Tailwind CSS 4

**Infrastructure:** Docker Compose · Render · Vercel · Supabase · Upstash · GitHub Actions

---

## Features

### ความปลอดภัย
- **JWT Authentication** — Access Token อายุ 15 นาที + Refresh Token Rotation (7 วัน)
- **Redis Blacklist** — Revoke Token ได้ทันทีหลัง Logout โดยไม่ต้อง Query DB ทุก Request
- **BCrypt** — Password Hashing ด้วย Cost Factor 12
- **Rate Limiting** — 60 Request/นาที ต่อ IP ผ่าน ASP.NET Core Rate Limiter

### การเงินและความถูกต้อง
- **Double-Entry Ledger** — ทุก Transaction สร้าง Debit + Credit Entry ย้อนดูยอดได้ทุกช่วงเวลา
- **Idempotency Keys** — Header `X-Idempotency-Key` ป้องกันการตัดเงินซ้ำเมื่อ Client Retry
- **Optimistic Locking** — `RowVersion` บน Wallet ป้องกัน Race Condition, คืน 409 เมื่อชนกัน
- **Decimal Precision** — ใช้ `decimal(19,4)` ป้องกัน Floating-point Error ทางการเงิน

### ฟีเจอร์หลัก
- ฝาก / ถอน / โอนเงินแบบ Atomic พร้อมตรวจสอบยอดอัตโนมัติ
- ประวัติ Transaction แบบ Paginated พร้อม Filter ตามประเภท, สถานะ, ช่วงวันที่
- Admin Panel — จัดการบัญชีผู้ใช้ + ดู Transaction ทั้งระบบ
- Structured Logging พร้อม Correlation ID ทุก Request สำหรับ Tracing

---

## Quick Start

**ต้องการ:** Docker Desktop

```bash
git clone https://github.com/tawangno/WalletApp.git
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

### Authentication

```http
POST /api/auth/register
Content-Type: application/json

{ "email": "alice@example.com", "password": "Secret123!", "firstName": "Alice", "lastName": "Smith" }

---

POST /api/auth/login
Content-Type: application/json

{ "email": "alice@example.com", "password": "Secret123!" }

---

POST /api/auth/refresh        # ต่ออายุ Access Token
POST /api/auth/logout         # Blacklist JTI + Revoke Refresh Token
```

### Wallet Operations

```http
GET  /api/wallets/me
Authorization: Bearer <token>

---

POST /api/wallets/deposit
Authorization: Bearer <token>
X-Idempotency-Key: <uuid>          # สำคัญ: ส่ง UUID ใหม่ทุก Request ต่างกัน

{ "amount": 1000.00, "description": "เติมเงิน" }

---

POST /api/wallets/withdraw
POST /api/wallets/transfer         # เพิ่ม "destinationWalletId": "<uuid>"
```

### Transactions

```http
GET /api/transactions?page=1&pageSize=15&type=Deposit&status=Completed&from=2026-01-01&to=2026-12-31
GET /api/transactions/{id}
```

### Admin (ต้องการ Role = Admin)

```http
GET   /api/admin/users?page=1&search=alice
PATCH /api/admin/users/{id}/toggle-status
GET   /api/admin/transactions?page=1&type=Transfer
```

### Response Format

ทุก Endpoint ตอบในรูปแบบเดียวกัน:

```json
{
  "success": true,
  "data": { ... },
  "error": null,
  "correlationId": "3fa85f64-5717-4562-b3fc-2c963f66afa6"
}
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

| ประเภท | จำนวน | รายละเอียด |
|--------|-------|-----------|
| Unit | 19 | FluentValidation Rules ทุก DTO |
| Integration | — | WalletService กับ PostgreSQL จริงผ่าน Testcontainers |
| Concurrency | — | 10 Operation พร้อมกันบน Wallet เดียว — ตรวจสอบ Balance Integrity |

---

## Project Structure

```
Portfolio/
├── backend/
│   ├── src/WalletApp.API/
│   │   ├── Controllers/      Auth · Wallet · Transaction · Admin
│   │   ├── Services/         Business Logic + Interface Contracts
│   │   ├── Models/Entities/  User · Wallet · Transaction · LedgerEntry · AuditLog
│   │   ├── Models/DTOs/      Request/Response แยกตาม Domain
│   │   ├── Data/             AppDbContext · EF Configurations · Migrations
│   │   ├── Middleware/       CorrelationId · ExceptionHandling
│   │   └── Validators/       FluentValidation Rules
│   └── tests/WalletApp.Tests/
│       ├── Unit/             Validator Tests
│       ├── Integration/      Testcontainers (PostgreSQL จริง)
│       └── Concurrency/      Parallel Operation Safety
├── frontend/src/
│   ├── api/                  Axios Modules แยกตาม Domain
│   ├── pages/                Auth · Dashboard · Wallet · Transactions · Admin
│   ├── store/                Zustand Auth Store
│   └── components/ui/        Shared Components
├── docs/
│   ├── architecture.md       Mermaid Diagrams (API Flow, DB Schema, Deployment)
│   └── adr.md                4 Architecture Decision Records
├── docker-compose.yml
├── render.yaml               Production Deployment Config
└── .env.example
```

---

## Architecture Decisions

| การตัดสินใจ | เลือก | เหตุผล |
|------------|-------|--------|
| **Auth** | JWT + Refresh Rotation | Scale แนวนอนได้, Revoke ได้ผ่าน Redis Blacklist |
| **Ledger** | Double-Entry | ประวัติ Immutable, Time-travel Query, Reconciliation ได้ |
| **Concurrency** | Optimistic Locking | Throughput ดีกว่า Row Lock, Client Retry 409 ปลอดภัยด้วย Idempotency |
| **Idempotency** | เก็บใน DB | อยู่ใน Transaction เดียวกับ Wallet Update — Atomic |
| **Token Revoke** | Redis Blacklist | O(1) Lookup, TTL Auto-expire ไม่ต้องมี Cleanup Job |

ดูรายละเอียดและ Trade-off เต็มใน [docs/adr.md](docs/adr.md)

---

## Documentation

- [docs/architecture.md](docs/architecture.md) — Sequence Diagram, ER Diagram, Deployment Diagram
- [docs/adr.md](docs/adr.md) — Architecture Decision Records ทั้ง 4 ข้อ
