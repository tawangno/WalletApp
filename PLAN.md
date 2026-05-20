# Portfolio Code Project Roadmap

> Main Stack:
- ASP.NET Core
- React + TypeScript
- PostgreSQL
- Docker
- Azure

---

# Main Project — Payment Gateway / Wallet System

## Goal
Build a production-style full-stack system demonstrating:
- Backend architecture
- Authentication
- Database design
- Security
- Deployment

> **เป้าหมาย:** สร้างระบบ Wallet และ Payment Gateway ที่เขียนในระดับ production จริง เพื่อแสดงให้เห็นว่าสามารถออกแบบและพัฒนาระบบการเงินได้อย่างถูกต้อง ปลอดภัย และ scale ได้ ครอบคลุมตั้งแต่ backend, frontend, security, infrastructure ไปจนถึง deployment จริงบน cloud

---

# Project Phases

> **หลักการจัดลำดับ:** เริ่มจากฐานรากไปหายอด — ต้องมี infrastructure ก่อน, auth ก่อน business logic, core feature ก่อน polish, ทุกอย่างพร้อมแล้วค่อย deploy และทำ optional

---

## Phase 1 — Foundation (รากฐาน)
> **เป้าหมาย:** ให้ระบบ run ได้บน local ด้วย Docker และมีโครงสร้างพร้อมพัฒนาต่อ

**ลำดับงาน:**
1. `[x]` **Docker** — สร้าง `docker-compose.yml` ที่รวม PostgreSQL + Redis ก่อน ให้ dev environment พร้อมตั้งแต่ต้น
2. `[x]` **Backend: Project Setup** — สร้าง ASP.NET Core Web API, วาง folder structure, ตั้งค่า DI, appsettings, Swagger
3. `[x]` **Backend: Database Design** — ออกแบบ schema ทุก table, กำหนด relationship, สร้าง EF Core migrations
4. `[x]` **Frontend: Setup React Project** — สร้างโปรเจกต์ React + TypeScript, ตั้งค่า Routing, axios client, env config

**✅ Phase 1 เสร็จสมบูรณ์** (2026-05-19)

---

## Phase 2 — Authentication (ระบบยืนยันตัวตน)
> **เป้าหมาย:** login/register ทำงานได้ครบ ทั้ง backend และ frontend เชื่อมกันได้จริง

**ลำดับงาน:**
1. `[x]` **Backend: Authentication System** — Register API, Login API, JWT, Refresh Token, Password Hashing, Role-based Auth
2. `[x]` **Backend: Redis Integration** — Token storage ใน Redis สำหรับ refresh token และ blacklist
3. `[x]` **Frontend: Authentication Pages** — Login page, Register page, Protected Routes, Token handling ผ่าน axios interceptor

**✅ Phase 2 เสร็จสมบูรณ์** (2026-05-19)

---

## Phase 3 — Core Business Logic (logic หลักของระบบ)
> **เป้าหมาย:** Wallet ทำงานได้ครบ deposit/withdraw/transfer พร้อม concurrency control และ idempotency

**ลำดับงาน:**
1. `[x]` **Backend: Wallet System** — Deposit, Withdraw, Transfer พร้อม Concurrency Control, Idempotency Keys, Decimal precision
2. `[x]` **Backend: Transaction System** — Transaction history, status tracking, pagination, search & filter
3. `[x]` **Backend: Security** — Input validation (FluentValidation), Global exception handler, API response standard, Rate limiting, HTTPS, Correlation ID
4. `[x]` **Backend: Logging** — Request logging, Error logging, Transaction logs ผ่าน Serilog
5. `[x]` **Frontend: Dashboard** — Wallet summary, Transaction summary, User overview
6. `[x]` **Frontend: Wallet Features** — Deposit/Withdraw/Transfer form พร้อม Zod validation และ idempotency key
7. `[x]` **Frontend: Transactions UI** — Transaction table, pagination, status badge, search & filter

**✅ Phase 3 เสร็จสมบูรณ์** (2026-05-19)

---

## Phase 4 — Quality & Testing (ความถูกต้องและคุณภาพ)
> **เป้าหมาย:** มีหลักฐานว่าระบบทำงานถูกต้องแม้ใน edge case และ concurrent scenario

**ลำดับงาน:**
1. `[x]` **Backend: Testing** — Unit tests (business logic), Integration tests (real DB via Testcontainers), API tests, Concurrency tests
2. `[x]` **Frontend: UI Improvements** — Responsive layout, reusable components, loading states, error handling ครบทุก case

**✅ Phase 4 เสร็จสมบูรณ์** (2026-05-20)

---

## Phase 5 — Admin & Documentation (ระบบ admin และเอกสาร)
> **เป้าหมาย:** ระบบมี admin panel ใช้งานได้ และมี documentation พร้อมให้ reviewer อ่าน

**ลำดับงาน:**
1. `[x]` **Frontend: Admin Panel** — User management, Transaction monitoring
2. `[x]` **Backend: API Documentation** — Swagger configuration, request/response examples
3. `[x]` **Documentation: Architecture Diagram** — API flow, DB schema (Ledger model), Deployment diagram
4. `[x]` **Documentation: ADR** — บันทึกเหตุผลการตัดสินใจสำคัญ 4 เรื่อง
5. `[x]` **Documentation: README** — Project overview, installation guide, API examples, Postman collection

**✅ Phase 5 เสร็จสมบูรณ์** (2026-05-20)

**เสร็จ Phase 5 เมื่อ:** คนที่ไม่รู้จักโปรเจกต์นี้มาก่อนอ่าน README แล้ว run และทดสอบได้ภายใน 5 นาที

---

## Phase 6 — Deployment & CI/CD (ออก production)
> **เป้าหมาย:** โปรเจกต์ deploy จริงบน internet มี URL ให้คลิกได้ และ deploy อัตโนมัติทุกครั้งที่ push

**ลำดับงาน:**
1. `[x]` **Infrastructure: Database Hosting** — ตั้งค่า managed PostgreSQL บน Supabase, ตั้ง environment variables
2. `[x]` **Infrastructure: Backend Deployment** — Deploy ASP.NET Core บน Render พร้อม production config + health endpoint
3. `[x]` **Infrastructure: Frontend Deployment** — Deploy React บน Vercel เชื่อมต่อกับ backend
4. `[x]` **Infrastructure: CI/CD** — GitHub Actions: build pipeline → test pipeline → auto deploy ทุกครั้งที่ merge main
5. `[ ]` **Documentation: Demo Video** — อัดวิดีโอ 1-3 นาที แสดง flow หลักพร้อมอธิบาย technical decision

**เสร็จ Phase 6 เมื่อ:** push code แล้ว CI ผ่าน → deploy อัตโนมัติ → มี live URL ของทั้ง frontend และ backend

---

### ~~Phase 6.5 — Prod / Staging Separation~~ (ยกเลิก)
> ยกเลิกเนื่องจาก Supabase free tier มีข้อจำกัดในการสร้างหลาย project — ใช้ single environment แทน

---

### Phase 6.6 — Cloud Setup (ทำบน dashboard / CLI)
> **เป้าหมาย:** ทำ manual steps ทั้งหมดเพื่อให้ infrastructure พร้อม deploy จริง (single environment)
> ต้องทำตามลำดับนี้เพราะแต่ละขั้นต้องการ URL/Key จากขั้นก่อน

**ลำดับงาน:**
1. `[x]` **GitHub** — `git init` → commit ทั้งหมด → สร้าง repo บน GitHub → push `main`
2. `[x]` **Supabase** — สร้าง 1 project (`walletapp`) → copy PostgreSQL connection string (Direct tab)
3. `[x]` **Upstash** — สร้าง 1 Redis database (`walletapp`) → copy `redis://default:...` URL
4. `[x]` **Render** — สร้าง Web Service จาก branch `main`, runtime Docker, ตั้ง env vars ทั้งหมด → copy deploy hook URL
5. `[ ]` **Vercel** — Import repo, root = `frontend/`, ตั้ง `VITE_API_URL` → copy production URL
6. `[ ]` **Render: ตั้ง CORS** — กลับไปตั้ง `AllowedOrigins__0` บน Render ด้วย Vercel URL จาก Step 5
7. `[ ]` **Vercel Credentials** — `npx vercel link` ใน `frontend/` → เปิด `.vercel/project.json` → copy `orgId` + `projectId` + สร้าง token จาก Vercel Settings
8. `[ ]` **GitHub Secrets** — ตั้ง 4 secrets: `RENDER_DEPLOY_HOOK`, `VERCEL_TOKEN`, `VERCEL_ORG_ID`, `VERCEL_PROJECT_ID`
9. `[ ]` **ทดสอบ CI/CD** — push commit ไป `main` → ดู Actions tab → ตรวจว่า 4 jobs ผ่าน → เข้า production URL ทดสอบ register/login

**เสร็จ Phase 6.6 เมื่อ:** เข้า production URL ได้ → push code แล้ว deploy อัตโนมัติทุกครั้ง

---

## Phase 7 — Optional Enhancements (เพิ่มความสมบูรณ์)
> **เป้าหมาย:** เพิ่ม feature ที่แสดงความเข้าใจระบบ distributed และ event-driven architecture

**ลำดับงาน (ทำลำดับไหนก็ได้):**
- `[ ]` **Monitoring** — Serilog structured logs, metrics, request tracking dashboard
- `[ ]` **Queue System** — RabbitMQ + Outbox Pattern + Background Jobs
- `[ ]` **Advanced Features** — Email notifications, Webhooks, Audit tracking

---

## สรุป Phase ทั้งหมด

| Phase | โฟกัส | ผลลัพธ์ที่ได้ |
|---|---|---|
| **1 — Foundation** ✅ | Project setup + Docker + DB schema + React setup | Run ได้บน local ด้วย `docker compose up` |
| **2 — Authentication** ✅ | JWT auth backend + login/register frontend | Login ได้จริง ทั้ง backend และ frontend |
| **3 — Core Logic** ✅ | Wallet + Transaction + Security + UI หลัก | ใช้งาน core feature ได้ครบ end-to-end |
| **4 — Quality** ✅ | Testing + UI polish | มี test coverage และ UI production-ready |
| **5 — Docs & Admin** ✅ | Admin panel + Documentation | พร้อมให้คนอื่น review และทดสอบ |
| **6 — Deployment** | Cloud deploy + CI/CD + Demo video | มี live URL และ auto-deploy ทุก push |
| **7 — Optional** | Monitoring + Queue + Advanced features | แสดง capability เพิ่มเติม |

---

# Backend Tasks

## [x] Project Setup ✅ 2026-05-19

> **จุดประสงค์:** วางโครงสร้างโปรเจกต์ให้ถูกต้องตั้งแต่ต้น เพราะโครงสร้างที่ดีจะทำให้โค้ดอ่านง่าย แก้ไขง่าย และ scale ได้ในอนาคต

- Create ASP.NET Core Web API
- Setup clean folder structure
  - แบ่ง layer ชัดเจน เช่น `Controllers/`, `Services/`, `Repositories/`, `Models/`, `DTOs/`
- Configure dependency injection
  - ลงทะเบียน service, repository ทุกตัวผ่าน DI container ของ ASP.NET Core แทนการ new object เอง
- Configure appsettings
  - แยก config ตาม environment เช่น `appsettings.Development.json` vs `appsettings.Production.json`
  - ใช้ environment variables สำหรับ secret ไม่ hardcode ใน code
- Setup Swagger
  - เพื่อให้ทีม frontend หรือผู้ทดสอบเปิด UI ทดสอบ API ได้ทันทีโดยไม่ต้องใช้ Postman

---

## [x] Authentication System ✅ 2026-05-19

> **จุดประสงค์:** ระบบ authentication เป็นหัวใจของความปลอดภัย ต้องออกแบบให้ถูกต้องตั้งแต่ต้น เพราะแก้ทีหลังยาก และข้อผิดพลาดด้านนี้มีผลโดยตรงต่อความปลอดภัยของผู้ใช้

- Register API
  - รับ email + password, validate input, hash password แล้วบันทึก user ลง DB
- Login API
  - ตรวจสอบ credential, ออก JWT access token + refresh token
- JWT Authentication
  - ใช้ JWT (JSON Web Token) เพื่อยืนยันตัวตนใน request ทุกครั้งโดยไม่ต้องเก็บ session บน server
  - กำหนด expiry time ที่สั้น (เช่น 15 นาที) เพื่อลด risk เมื่อ token หลุด
- Refresh Tokens
  - เมื่อ access token หมดอายุ ใช้ refresh token (อายุยาวกว่า) ขอ token ใหม่ได้โดยไม่ต้อง login ซ้ำ
  - เก็บ refresh token ใน DB เพื่อให้สามารถ revoke ได้
- Password Hashing
  - ใช้ BCrypt หรือ Argon2 ในการ hash password ห้ามเก็บ plain text หรือใช้ MD5/SHA1 เด็ดขาด
- Role-based Authorization
  - แบ่ง role เช่น `User`, `Admin` และกำหนดว่า endpoint ไหนเข้าได้แค่ role อะไร

---

## [x] Database Design ✅ 2026-05-19

> **จุดประสงค์:** schema ที่ดีคือรากฐานของระบบทั้งหมด โดยเฉพาะระบบการเงินที่ต้องการความถูกต้องและ traceability สูง การออกแบบผิดตอนต้นแก้ภายหลังแทบเป็นไปไม่ได้โดยไม่ downtime

- Users Table
  - เก็บข้อมูล user เช่น email, hashed password, role, created_at
- Wallets Table
  - แต่ละ user มี wallet 1 ใบ เก็บ balance และ currency
- Transactions Table (Double-Entry Ledger — debit/credit pairs)
  - ใช้หลัก double-entry accounting: ทุก transaction บันทึกเป็น 2 rows (debit ฝั่งหนึ่ง, credit อีกฝั่ง)
  - ทำให้ยอด balance reconcile ได้เสมอ และหาต้นตอของ balance ผิดพลาดได้ทันที
- Idempotency Keys Table
  - เก็บ key ที่ client ส่งมาพร้อม request เพื่อให้รู้ว่า request นี้เคย process แล้วหรือยัง
  - ป้องกัน transaction ซ้ำเมื่อ client retry request
- Outbox Table (for reliable event publishing)
  - เก็บ event ที่ต้องการส่งออก (เช่น RabbitMQ) ใน DB transaction เดียวกับ business logic
  - background worker ค่อยอ่านและส่ง event ออก ทำให้ DB กับ message queue sync กันเสมอ
- Audit Logs Table
  - บันทึกทุก action สำคัญ เช่น ใครทำอะไร เมื่อไหร่ ก่อนหลังเป็นอะไร ใช้สำหรับ compliance และ debug
- Entity Relationships
  - กำหนด FK, index, constraint ให้ครบ เพื่อ integrity และ query performance
- EF Core Migrations
  - ใช้ EF Core migrations จัดการ schema versioning ทำให้ deploy ไป environment ใหม่ได้โดย schema ตาม code เสมอ

---

## [x] Wallet System ✅ 2026-05-19

> **จุดประสงค์:** core business logic ของโปรเจกต์ ต้องทำงานถูกต้องภายใต้ทุกสถานการณ์ รวมถึงเมื่อมี concurrent request พร้อมกัน

- Deposit — `WalletService.DepositAsync`: เพิ่ม balance, สร้าง Transaction + LedgerEntry (Credit)
- Withdraw — `WalletService.WithdrawAsync`: ตรวจ balance เพียงพอก่อนหัก, สร้าง Transaction + LedgerEntry (Debit)
- Transfer — `WalletService.TransferAsync`: atomic ใน DB transaction เดียว, 2 LedgerEntries (Debit + Credit)
- Balance Calculation — `decimal(19,4)` ใน DB + `decimal` ใน C# ทุก field
- Transaction Validation — FluentValidation: amount > 0, amount ≤ 1,000,000, precision ≤ 4 decimal
- Concurrency Control — Optimistic locking ผ่าน `RowVersion` (Guid), `DbUpdateConcurrencyException` → 409
- Idempotency Keys — `X-Idempotency-Key` header, cache response ใน `IdempotencyKeys` table

---

## [x] Transaction System ✅ 2026-05-19

> **จุดประสงค์:** ผู้ใช้และ admin ต้องสามารถดูประวัติ transaction ได้อย่างมีประสิทธิภาพ แม้มีข้อมูลหลักล้านรายการ

- Transaction History — `GET /api/transactions` เรียงตาม `createdAt DESC`
- Transaction Status — `TransactionStatus.Pending/Completed/Failed` enum
- Pagination — offset pagination ผ่าน `page` + `pageSize`, คืน `PaginatedResult<T>` พร้อม `totalCount`, `hasNext`, `hasPrev`
- Search & Filter — กรองตาม `type`, `status`, `from`, `to` ด้วย query string

---

## [x] Security ✅ 2026-05-19

> **จุดประสงค์:** ระบบการเงินตกเป็นเป้าหมายของการโจมตีเสมอ ต้องมีมาตรการป้องกันในหลายชั้น (defense in depth)

- [x] Input Validation — FluentValidation validators สำหรับทุก request DTO (Deposit, Withdraw, Transfer)
- [x] Global Exception Handling — `ExceptionHandlingMiddleware` ครอบทุก exception, คืน error แบบมาตรฐาน
- [x] API Response Standardization — `ApiResponse<T>` wrapper: `{ success, data, error, correlationId }`
- [x] Rate Limiting — Fixed window 60 req/min ผ่าน ASP.NET Core Rate Limiter
- [x] HTTPS Enforcement — `UseHttpsRedirection()` เปิดแล้ว
- [x] Correlation ID per Request — `CorrelationIdMiddleware` generate UUID ทุก request, แนบใน response header

---

## [x] Redis Integration ✅ 2026-05-19

> **จุดประสงค์:** ลด latency และลด load บน DB สำหรับข้อมูลที่อ่านบ่อยแต่เปลี่ยนช้า หรือข้อมูล session ที่ต้องการ access เร็ว

- Cache Layer
  - cache ผลลัพธ์ที่คำนวณหรือ query บ่อย เช่น exchange rate, user profile เพื่อลด round-trip ไป DB
- Session Storage
  - เก็บข้อมูล session ใน Redis แทน in-memory เพื่อให้ horizontal scale ได้ (หลาย server อ่าน session เดียวกันได้)
- Token Storage
  - เก็บ refresh token หรือ blacklisted token ใน Redis เพื่อ lookup เร็วกว่า query DB ทุกครั้ง

---

## [x] Logging ✅ 2026-05-19

> **จุดประสงค์:** log ที่ดีคือ "กล้องวงจรปิด" ของระบบ ช่วย debug ปัญหาและ audit ว่าใครทำอะไรเมื่อไหร่ได้แม้หลังจากเกิดเหตุแล้ว

- [x] Request Logging — `UseSerilogRequestLogging()` เปิดแล้ว, log method/path/status/duration ทุก request
- [x] Error Logging — `ExceptionHandlingMiddleware` log exception + CorrelationId ทุกตัว
- [x] Transaction Logs — `WalletService` log ทุก Deposit/Withdraw/Transfer สำเร็จ ด้วย WalletId, Amount, TxId ผ่าน Serilog

---

## [x] API Documentation ✅ 2026-05-20

> **จุดประสงค์:** documentation ที่ดีทำให้ผู้อื่นใช้ API ได้โดยไม่ต้องถามเจ้าของโปรเจกต์ และแสดงให้เห็นว่าเขียน code แบบ professional

- [x] Swagger Configuration — ตั้งค่าแล้วพร้อม Bearer JWT auth header, เปิดเฉพาะ Development
- [x] Request/Response Examples — XML docs `<summary>`, `<remarks>` พร้อม HTTP examples + `<response>` codes ครบทุก endpoint (Auth, Wallet, Transaction, Admin)
- [x] GenerateDocumentationFile + IncludeXmlComments — Swagger อ่าน XML doc จาก build output อัตโนมัติ

---

## [x] Testing ✅ 2026-05-20

> **จุดประสงค์:** test ที่ครอบคลุมทำให้ refactor code ได้อย่างมั่นใจ และป้องกัน regression โดยเฉพาะใน financial logic ที่ bug หนึ่งตัวอาจทำให้เงินหาย

- Unit Tests — `Unit/ValidatorTests.cs` — 19 tests ครอบคลุม DepositRequestValidator, WithdrawRequestValidator, TransferRequestValidator
- Integration Tests (with real DB via Testcontainers) — `Integration/WalletServiceTests.cs` — GetWallet, Deposit, Withdraw, Transfer, Idempotency, Transaction history + filter
- Concurrency Tests — `Concurrency/ConcurrencyTests.cs` — Concurrent deposits, withdrawals (balance never negative), idempotency under concurrency

---

# Frontend Tasks

## [x] Setup React Project ✅ 2026-05-19

> **จุดประสงค์:** วางโครงสร้าง frontend ให้พร้อมสำหรับทีมและการ scale ตั้งแต่ต้น ป้องกันการแก้ structure ทีหลังซึ่งเสียเวลา

- React + TypeScript
  - ใช้ TypeScript เพื่อ type safety ลด runtime error และทำให้ refactor ปลอดภัยขึ้น
- Routing
  - ใช้ React Router v6 จัดการ navigation แบ่งหน้าชัดเจน เช่น `/login`, `/dashboard`, `/transactions`
- API Client Setup
  - สร้าง axios instance กลาง กำหนด base URL, interceptor สำหรับแนบ token และ handle 401 auto-refresh
- Environment Config
  - ใช้ `.env` file แยก API URL ตาม environment ไม่ hardcode ใน code

---

## [x] Authentication Pages ✅ 2026-05-19

> **จุดประสงค์:** ประตูทางเข้าของระบบ ต้อง UX ดี ปลอดภัย และจัดการ token lifecycle ถูกต้อง

- Login Page
  - form รับ email + password, แสดง error message ที่เข้าใจง่าย, disable button ขณะ loading
- Register Page
  - form รับข้อมูลผู้ใช้ใหม่, validate แบบ real-time เช่น password strength, email format
- Protected Routes
  - ถ้ายังไม่ login แล้วพยายามเข้า page ที่ต้องล็อกอิน ให้ redirect ไป `/login` อัตโนมัติ
- Token Handling
  - เก็บ access token ใน memory (ไม่ใช่ localStorage เพื่อป้องกัน XSS), refresh token ใน httpOnly cookie
  - handle token refresh อัตโนมัติผ่าน axios interceptor

---

## [x] Dashboard ✅ 2026-05-19

> **จุดประสงค์:** หน้าแรกหลัง login ที่แสดงภาพรวมของ wallet ให้ผู้ใช้เห็นสถานการณ์การเงินในทันที

- Wallet Summary — balance card (gradient), currency, wallet ID
- Transaction Summary — 5 รายการล่าสุด พร้อม StatusBadge และ AmountDisplay (สีเขียว/แดง)
- User Overview — ชื่อ + navbar ด้านบน, Quick Actions (Deposit/Withdraw/Transfer links)

---

## [x] Wallet Features ✅ 2026-05-19

> **จุดประสงค์:** core feature ของ frontend ที่ผู้ใช้จะโต้ตอบบ่อยที่สุด ต้อง UX ดี ป้องกัน submit ซ้ำ และ handle error อย่างเหมาะสม

- Deposit Form — react-hook-form + Zod, idempotency key ทุก submit, success/error feedback
- Withdraw Form — client-side balance validation (amount ≤ balance), error message จาก server
- Transfer Form — UUID field สำหรับ destinationWalletId, เดียวกับ withdraw
- Client-side Validation — Zod schemas สำหรับ amount (positive, max 1M), description, UUID format
- Error Handling — server error message แสดงใน UI ผ่าน `ErrorMessage` / `SuccessMessage` components

---

## [x] Transactions UI ✅ 2026-05-19

> **จุดประสงค์:** ให้ผู้ใช้ดูและค้นหาประวัติ transaction ได้สะดวก รองรับข้อมูลจำนวนมากโดยไม่ช้า

- Transaction Table — desktop table + mobile card view (responsive)
- Pagination — server-side, offset pagination พร้อม Previous/Next และ page counter
- Status Display — `StatusBadge` (สีเขียว/เหลือง/แดง), `TypeBadge` (Deposit/Withdrawal/Transfer)
- Search & Filter — กรองตาม type, status, from date, to date ผ่าน query string ส่งไป backend

---

## [x] Admin Panel ✅ 2026-05-20

> **จุดประสงค์:** ให้ admin ดูแลระบบได้โดยไม่ต้องเข้า DB โดยตรง เหมาะสำหรับ monitor และจัดการ user

- User Management — ดูรายชื่อ user ทั้งหมด, search by name/email, ดู wallet balance, enable/disable account ผ่าน `PATCH /api/admin/users/{id}/toggle-status`
- Transaction Monitoring — ดู transaction ทุกรายการในระบบ กรองตาม type/status/date, แสดง source user email
- Backend: `AdminService` + `AdminController` (3 endpoints), `[Authorize(Roles = "Admin")]`
- Frontend: `AdminPage.tsx` — 2 tabs (Users / Transactions), responsive table + card view, pagination, search

---

## [x] UI Improvements ✅ 2026-05-20

> **จุดประสงค์:** ทำให้ app ใช้งานได้จริงในทุกอุปกรณ์ และ UX ดีพอที่จะแสดงใน demo ได้อย่างมั่นใจ

- Responsive Layout — Layout มี hamburger menu บน mobile, Transaction table เปลี่ยนเป็น card view บน mobile
- Reusable Components — `Badge.tsx` (StatusBadge, TypeBadge), `Spinner.tsx` (SkeletonBlock), `Alert.tsx` (ErrorMessage, SuccessMessage)
- Loading States — skeleton placeholders ทุก page ขณะรอ API
- Error Handling — `isError` handling ครบทุก query, error message แสดงในทุก mutation

---

# Infrastructure Tasks

## [x] Docker ✅ 2026-05-19

> **จุดประสงค์:** ทำให้ run โปรเจกต์บน environment ใดก็ได้ด้วย command เดียว ป้องกันปัญหา "works on my machine" และทำให้ deploy ง่ายขึ้น

- [x] Backend Dockerfile — multi-stage build (sdk → aspnet runtime), `backend/Dockerfile`
- [x] Frontend Dockerfile — multi-stage build (node → nginx), `frontend/Dockerfile` + `nginx.conf`
- [x] docker-compose.yml — PostgreSQL 16 + Redis 7 + Backend + Frontend พร้อม healthcheck ทุก service

---

## [ ] Database Hosting

> **จุดประสงค์:** PostgreSQL ต้องพร้อมใช้งานบน production โดยไม่สูญเสียข้อมูลและเข้าถึงได้อย่างปลอดภัย

- PostgreSQL Hosting
  - ใช้ Supabase, Railway หรือ Azure Database for PostgreSQL สำหรับ managed hosting ที่มี backup อัตโนมัติ
- Environment Variables
  - connection string ต้องไม่อยู่ใน code หรือ git เด็ดขาด ใช้ environment variable หรือ secret manager

---

## [ ] Backend Deployment

> **จุดประสงค์:** deploy จริงบน internet เพื่อให้ recruiter หรือ interviewer ทดลองใช้งานได้จริง ไม่ใช่แค่ run บน localhost

- Azure / Render Deployment
  - deploy ASP.NET Core บน Azure App Service หรือ Render พร้อม config HTTPS และ environment variables
- Production Config
  - ปิด Swagger ใน production (หรือ protect ด้วย auth), ตั้งค่า CORS ให้ถูกต้อง, ปิด detailed error

---

## [ ] Frontend Deployment

> **จุดประสงค์:** deploy React app ให้เข้าถึงได้จาก internet สะดวก รวดเร็ว และฟรีสำหรับ portfolio

- Vercel Deployment
  - push to main แล้ว Vercel auto-deploy, ได้ HTTPS domain ฟรี, preview URL ทุก PR

---

## [ ] CI/CD

> **จุดประสงค์:** automation pipeline ที่รัน test และ deploy อัตโนมัติทุกครั้งที่ push code แสดงให้เห็นว่าเข้าใจ DevOps workflow จริง

- GitHub Actions
  - ใช้ GitHub Actions เป็น CI/CD platform เพราะ integrate กับ GitHub ได้โดยตรงและฟรีสำหรับ public repo
- Build Pipeline
  - ทุก PR ต้อง build สำเร็จก่อน merge ได้ ป้องกัน broken code เข้า main
- Test Pipeline
  - รัน unit test และ integration test อัตโนมัติ ถ้า test fail ให้ block merge
- Auto Deploy
  - merge เข้า main แล้ว deploy ไป production อัตโนมัติ ลด manual step และ human error

---

# Documentation Tasks

## [x] README ✅ 2026-05-20

> **จุดประสงค์:** README คือหน้าตาแรกของโปรเจกต์ ต้องทำให้คนที่เพิ่งเห็นครั้งแรกเข้าใจและ run ได้ภายใน 5 นาที

- [x] Project Overview + Features + Tech Stack
- [x] Installation — Quick Start 3 commands (`cp .env.example .env` → `docker compose up --build`)
- [x] Environment Variables table อธิบายทุก env var
- [x] API Examples — HTTP examples ครบทุก endpoint พร้อม headers
- [ ] Postman Collection / HTTP file — ยังไม่ได้ทำ (optional)

---

## [x] Architecture Diagram ✅ 2026-05-20

> **จุดประสงค์:** diagram ช่วยให้เข้าใจระบบโดยรวมได้ในครั้งเดียว แสดงว่าคิดถึง system design ไม่ใช่แค่เขียน code

- [x] API Flow — Mermaid sequence diagram: Browser → nginx → Middleware Pipeline → Controller → Service → DB/Redis
- [x] Database Design (Ledger model) — Mermaid ER diagram ทุก table + relationship + double-entry explanation
- [x] Deployment Architecture — Mermaid graph: cloud (Vercel + Azure + managed PostgreSQL + Redis) + local Docker Compose
- อยู่ที่ `docs/architecture.md`

---

## [x] ADR (Architecture Decision Records) ✅ 2026-05-20

> **จุดประสงค์:** บันทึกเหตุผลเบื้องหลังการตัดสินใจสำคัญ แสดงให้เห็นว่า "คิดก่อนทำ" ต่างจาก portfolio ทั่วไปที่แค่เขียน code ตาม tutorial นี่คือสิ่งที่ Tech Lead และ Senior Engineer ให้ความสำคัญมากในการสัมภาษณ์

- [x] ADR-001: Why JWT + Refresh Token — stateless, latency, rotation strategy, Redis blacklist
- [x] ADR-002: Why Double-Entry Ledger — invariant ที่ verify ได้, time-travel query, compliance
- [x] ADR-003: Why Idempotency Keys — double charge scenario, UUID lifecycle, thread safety
- [x] ADR-004: Why Optimistic Locking — throughput vs pessimistic lock, EF Core native support, 409 + retry
- อยู่ที่ `docs/adr.md`

---

## [ ] Demo Video

> **จุดประสงค์:** video สั้นๆ ช่วยให้ recruiter เข้าใจโปรเจกต์ได้รวดเร็วโดยไม่ต้อง clone และ run เอง

- 1–3 Minute Project Demo
  - แสดง flow หลักๆ เช่น register → login → deposit → transfer → ดู transaction history
  - พูดอธิบาย technical decision สำคัญ 1-2 อย่างระหว่าง demo เช่น "ตรงนี้ใช้ idempotency key เพื่อ..."

---

# Optional Features

## [ ] Monitoring

> **จุดประสงค์:** ระบบ production จริงต้องมี observability เพื่อรู้ว่าระบบสุขภาพดีหรือไม่ และ alert ก่อนที่ user จะรายงาน

- Serilog
  - structured logging library สำหรับ .NET เขียน log เป็น JSON ทำให้ search และ filter log ได้ง่าย
- Metrics
  - ติดตาม request count, latency, error rate เพื่อดู health ของ API
- Request Tracking
  - track ทุก request ด้วย correlation ID ทำให้ trace path ของ request ที่ช้าหรือ error ได้ครบ

---

## [ ] Queue System

> **จุดประสงค์:** สำหรับ operation ที่ใช้เวลานานหรือต้องการ reliability สูง เช่น ส่ง email, webhook, หรือ batch processing ควรทำผ่าน queue แทนการรอ synchronous

- RabbitMQ
  - message broker สำหรับส่ง event ระหว่าง service เช่น หลัง transaction สำเร็จ ส่ง event ไปให้ notification service
- Background Jobs
  - Hangfire หรือ hosted service สำหรับงานที่ทำใน background เช่น cleanup expired token, generate report
- Outbox Pattern (atomic DB transaction + event publish)
  - บันทึก event ลง outbox table ใน DB transaction เดียวกับ business logic
  - background worker อ่าน outbox และส่งไป RabbitMQ ทำให้ไม่มี event หาย แม้ process crash กลางทาง

---

## [ ] Advanced Features

> **จุดประสงค์:** feature เพิ่มเติมที่ทำให้ระบบสมบูรณ์ยิ่งขึ้นและแสดง capability เพิ่มเติมใน portfolio

- Email Notifications
  - ส่ง email เมื่อมี transaction สำเร็จ, login จาก device ใหม่ หรือ password เปลี่ยน ใช้ SendGrid หรือ SMTP
- Webhooks
  - ให้ third-party subscribe event เช่น `transaction.completed` โดย server จะ POST ไปยัง URL ที่ลงทะเบียนไว้
- Audit Tracking
  - บันทึกทุกการเปลี่ยนแปลงข้อมูลสำคัญ เช่น ใครแก้ไข user profile, ใคร approve transaction ไว้ใช้สำหรับ compliance
