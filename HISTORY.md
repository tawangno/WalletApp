# Project History — Work Log

> บันทึกการทำงานทั้งหมดของโปรเจกต์ เรียงตามวันที่และ phase

---

## 2026-05-19 — Phase 1: Foundation

### Session 1 — วางโครงสร้างทั้งหมด

**สิ่งที่ทำ:**

#### Infrastructure
- สร้าง `docker-compose.yml` รวม 4 service: PostgreSQL 16, Redis 7, Backend, Frontend
  - แต่ละ service มี healthcheck
  - PostgreSQL และ Redis ใช้ named volume เพื่อ persist data
  - Backend รอ PostgreSQL + Redis healthy ก่อน start
- สร้าง `.env.example` สำหรับ environment variables ทั้งหมด
- สร้าง `.gitignore` ครอบคลุม .env, bin/obj, node_modules

#### Backend (`backend/`)
- สร้าง ASP.NET Core Web API project บน **net10.0**
- สร้าง xUnit test project (`backend/tests/WalletApp.Tests`)
- สร้าง Solution file (`WalletApp.sln`) รวมทั้ง 2 project
- ติดตั้ง NuGet packages:
  - `Npgsql.EntityFrameworkCore.PostgreSQL` — PostgreSQL provider
  - `Microsoft.AspNetCore.Authentication.JwtBearer` — JWT auth
  - `BCrypt.Net-Next` — password hashing
  - `StackExchange.Redis` — Redis client
  - `Swashbuckle.AspNetCore 6.9.0` — Swagger UI
  - `FluentValidation.AspNetCore` — input validation
  - `Serilog.AspNetCore` + `Serilog.Sinks.Console` — structured logging
  - `Microsoft.EntityFrameworkCore.Design` — EF migrations

**Folder structure:**
```
backend/src/WalletApp.API/
├── Controllers/
├── Services/
│   └── Interfaces/
├── Repositories/
│   └── Interfaces/
├── Models/
│   ├── Entities/
│   └── DTOs/
│       ├── Auth/
│       ├── Wallet/
│       └── Transaction/
├── Data/
│   ├── Configurations/
│   └── Migrations/
├── Middleware/
├── Extensions/
└── Common/
```

**Entity Models สร้าง:**
- `User` — id, email, passwordHash, firstName, lastName, role, isActive
- `Wallet` — id, userId, currency, isActive, rowVersion (concurrency token)
- `Transaction` — id, sourceWalletId, destinationWalletId, type, status, amount (decimal), idempotencyKey
- `LedgerEntry` — double-entry ledger: walletId, transactionId, entryType (Debit/Credit), amount, balanceAfter
- `RefreshToken` — userId, token, expiresAt, isRevoked
- `IdempotencyKey` — key, endpoint, responseBody, statusCode, expiresAt
- `AuditLog` — userId, action, entityType, oldValues, newValues, ipAddress, correlationId

**EF Core Configurations:**
- `UserConfiguration` — unique index บน email, FK ไป Wallet
- `WalletConfiguration` — `IsConcurrencyToken()` บน RowVersion, FK ไป LedgerEntries
- `TransactionConfiguration` — `decimal(19,4)` บน Amount, partial unique index บน IdempotencyKey
- `LedgerEntryConfiguration` — `decimal(19,4)` บน Amount และ BalanceAfter, index บน WalletId + TransactionId

**Infrastructure code:**
- `AppDbContext` — DbSets ทุก entity, `ApplyConfigurationsFromAssembly`
- `AppDbContextFactory` — IDesignTimeDbContextFactory สำหรับ migration รันโดยไม่ต้อง start app
- `ApiResponse<T>` — standard response wrapper: `{ success, data, error, correlationId }`
- `CorrelationIdMiddleware` — generate/read `X-Correlation-ID` header ทุก request
- `ExceptionHandlingMiddleware` — catch exception ทุกตัว, map ไป HTTP status code, log ด้วย CorrelationId
- `ServiceExtensions` — extension methods: `AddDatabase`, `AddRedis`, `AddJwtAuthentication`, `AddSwaggerWithAuth`
- `Program.cs` — bootstrap Serilog, register services ผ่าน extensions, Rate Limiter, CORS, middleware pipeline, auto-migrate DB on startup

**EF Core Migration:**
- `InitialCreate` — สร้างทุก table พร้อม FK, index, constraint

**Backend Dockerfile:** multi-stage (sdk build → aspnet runtime)

**ปัญหาที่เจอและแก้:**
1. Swashbuckle 10.x เปลี่ยน API → downgrade เป็น 6.9.0
2. `UseXminAsConcurrencyToken()` หา namespace ไม่เจอ → เปลี่ยนเป็น `IsConcurrencyToken()` กับ Guid RowVersion
3. `db.Database.Migrate()` หา extension ไม่เจอ → เพิ่ม `using Microsoft.EntityFrameworkCore`
4. Migration fail เพราะ Redis connect ไม่ได้ตอน design-time → สร้าง `AppDbContextFactory`

---

#### Frontend (`frontend/`)
- สร้าง React + TypeScript project ด้วย **Vite** template
- ติดตั้ง dependencies:
  - `react-router-dom` — routing
  - `axios` — HTTP client
  - `@tanstack/react-query` — server state management
  - `react-hook-form` + `zod` + `@hookform/resolvers` — form validation
  - `zustand` — client state (auth)
  - `tailwindcss` + `@tailwindcss/vite` — CSS framework

**Folder structure:**
```
frontend/src/
├── api/
│   └── client.ts        — axios instance + interceptors
├── components/
│   └── ui/
│       └── ProtectedRoute.tsx
├── hooks/
├── lib/
│   ├── queryClient.ts   — React Query config
│   └── router.tsx       — route definitions
├── pages/
│   ├── auth/            — LoginPage, RegisterPage (placeholder)
│   ├── dashboard/       — DashboardPage (placeholder)
│   ├── wallet/          — WalletPage (placeholder)
│   ├── transactions/    — TransactionsPage (placeholder)
│   └── admin/           — AdminPage (placeholder)
├── store/
│   └── authStore.ts     — zustand store
├── types/
│   └── api.ts           — TypeScript interfaces
└── utils/
```

**สิ่งที่สร้าง:**
- `api/client.ts` — axios instance, in-memory token store (XSS protection), auto-refresh interceptor บน 401
- `types/api.ts` — interfaces: ApiResponse, User, Wallet, Transaction, PaginatedResult, AuthTokens
- `lib/queryClient.ts` — QueryClient config พร้อม retry logic (ไม่ retry บน 401/403/404)
- `lib/router.tsx` — routes: public (/login, /register), protected (/,/wallet,/transactions), admin (/admin)
- `store/authStore.ts` — zustand store จัดการ user + isAuthenticated + setUser + logout
- `components/ui/ProtectedRoute.tsx` — HOC ตรวจ auth + role ก่อน render, redirect ถ้าไม่ผ่าน
- `App.tsx` — QueryClientProvider + RouterProvider
- `vite.config.ts` — path alias `@/`, Tailwind plugin, proxy `/api` → backend
- `tsconfig.app.json` — เพิ่ม `paths: { "@/*": ["src/*"] }`

**Frontend Dockerfile:** multi-stage (node build → nginx runtime) + `nginx.conf` (SPA fallback, static cache)

**ปัญหาที่เจอและแก้:**
1. TypeScript path alias `@/` ไม่ทำงาน → เพิ่ม `baseUrl` + `paths` + `ignoreDeprecations: "6.0"` ใน tsconfig
2. Vite build template มี boilerplate ที่ไม่ต้องการ → clean App.tsx และ index.css

---

### สถานะสิ้นสุด Phase 1

| รายการ | สถานะ |
|--------|-------|
| docker-compose.yml (PostgreSQL + Redis + Backend + Frontend) | ✅ |
| Backend: ASP.NET Core Web API + folder structure | ✅ |
| Backend: Entity models + EF configurations | ✅ |
| Backend: InitialCreate migration | ✅ |
| Backend: Middleware (CorrelationId + ExceptionHandling) | ✅ |
| Backend: JWT auth config | ✅ |
| Backend: Swagger + Rate Limiter + Serilog | ✅ |
| Backend: Dockerfile (multi-stage) | ✅ |
| Frontend: React + TypeScript + Vite | ✅ |
| Frontend: Router + Protected Routes | ✅ |
| Frontend: axios client + auto-refresh interceptor | ✅ |
| Frontend: zustand auth store | ✅ |
| Frontend: TypeScript types | ✅ |
| Frontend: Dockerfile + nginx.conf | ✅ |
| .env.example + .gitignore | ✅ |

**Phase 2 ถัดไป:** Authentication System (Register/Login API + JWT service + Refresh Token + Frontend login/register pages)

---

## 2026-05-19 — Phase 2: Authentication

### Session 2 — Authentication System + Redis Integration + Frontend Auth Pages

**สิ่งที่ทำ:**

#### Backend

**Auth DTOs (`Models/DTOs/Auth/`):**
- `RegisterRequest` — email, password, firstName, lastName
- `LoginRequest` — email, password
- `RefreshTokenRequest` — refreshToken
- `AuthResponse` — accessToken, refreshToken, accessTokenExpiry, user (UserDto)
- `UserDto` — id, email, firstName, lastName, role

**IAuthService + AuthService (`Services/`):**
- `RegisterAsync` — validate unique email, BCrypt hash password, create User + Wallet ใน transaction เดียว, issue tokens
- `LoginAsync` — verify email/password with BCrypt.Verify, check isActive, issue tokens
- `RefreshTokenAsync` — find token in DB, check not revoked + not expired, revoke old token, issue new pair
- `LogoutAsync` — revoke refresh token in DB
- `IssueTokensAsync` (private) — generate JWT (15 min) + cryptographically random refresh token (64 bytes), save refresh token to DB
- `GenerateJwt` — claims: sub (userId), email, role, jti (UUID); signed HS256

**ITokenCacheService + TokenCacheService (`Services/`):**
- Redis-based token blacklist ใช้ prefix `blacklist:{jti}`
- `BlacklistTokenAsync(jti, ttl)` — เพิ่ม key ใน Redis พร้อม TTL = อายุ access token ที่เหลือ
- `IsBlacklistedAsync(jti)` — ตรวจ key ใน Redis
- Register เป็น Singleton ใน DI

**AuthController (`Controllers/AuthController.cs`):**
- `POST /api/auth/register` — สมัครสมาชิก
- `POST /api/auth/login` — เข้าสู่ระบบ
- `POST /api/auth/refresh` — ต่ออายุ token
- `POST /api/auth/logout` — [Authorize] logout + blacklist access token jti ใน Redis + revoke refresh token ใน DB

**ServiceExtensions อัปเดต:**
- เพิ่ม `AddApplicationServices()` — register IAuthService, ITokenCacheService
- `AddJwtAuthentication` เพิ่ม `OnTokenValidated` event — ตรวจ Redis blacklist ทุก request

**Program.cs:** เพิ่ม `builder.Services.AddApplicationServices()`

#### Frontend

**`types/api.ts`:** เพิ่ม `AuthResponse` interface ที่ตรงกับ backend

**`api/auth.ts`:** auth API module — register, login, refresh, logout

**`api/client.ts`:** อัปเดต auto-refresh interceptor ให้อ่าน refresh token จาก `localStorage` และส่งไปยัง `/api/auth/refresh` ที่ถูกต้อง

**`store/authStore.ts`:** อัปเดต — `setAuth(user, accessToken, refreshToken)` เก็บ access token ใน memory + refresh token ใน `localStorage` key `wallet_rt`; `logout()` clear ทั้งคู่

**`pages/auth/LoginPage.tsx`:** Login form พร้อม:
- react-hook-form + Zod validation (email format, password required)
- แสดง server error message จาก API
- Loading state บน submit button
- Link ไปหน้า Register

**`pages/auth/RegisterPage.tsx`:** Register form พร้อม:
- Zod schema: firstName, lastName, email, password (min 8 chars + uppercase + number), confirmPassword (must match)
- แสดง server error message จาก API
- Loading state บน submit button
- Link ไปหน้า Login

---

### สถานะสิ้นสุด Phase 2

| รายการ | สถานะ |
|--------|-------|
| Backend: Register API + Login API | ✅ |
| Backend: JWT (15 min) + Refresh Token (7 days, stored in DB) | ✅ |
| Backend: BCrypt password hashing | ✅ |
| Backend: Role-based auth (User/Admin) | ✅ |
| Backend: Redis token blacklist (logout invalidates access token immediately) | ✅ |
| Frontend: Login Page + Register Page (react-hook-form + Zod) | ✅ |
| Frontend: Token handling (access token in memory, refresh in localStorage) | ✅ |
| Frontend: Auto-refresh interceptor (retry on 401) | ✅ |
| Frontend: Protected Routes (redirect to /login) | ✅ (Phase 1) |

**Phase 3 ถัดไป:** Core Business Logic — Wallet System (Deposit/Withdraw/Transfer + Concurrency Control + Idempotency)

---

## 2026-05-19 — Phase 3: Core Business Logic

### Session 3 — Wallet System + Transaction System + FluentValidation + Frontend Core Features

**สิ่งที่ทำ:**

#### Backend

**Wallet Entity:**
- เพิ่ม `Balance decimal` บน `Wallet` entity
- อัปเดต `WalletConfiguration` ให้ใช้ `decimal(19,4)` สำหรับ Balance
- สร้าง EF Core migration `AddWalletBalance`

**Wallet DTOs (`Models/DTOs/Wallet/`):**
- `DepositRequest` — amount, description
- `WithdrawRequest` — amount, description
- `TransferRequest` — destinationWalletId, amount, description
- `WalletResponse` — id, balance, currency, isActive, createdAt

**Transaction DTOs (`Models/DTOs/Transaction/`):**
- `TransactionResponse` — id, type, status, amount, currency, description, sourceWalletId, destinationWalletId, createdAt
- `TransactionListQuery` — page, pageSize, type, status, from, to

**Common:**
- `PaginatedResult<T>` — items, page, pageSize, totalCount, totalPages, hasNext, hasPrev

**IWalletService + WalletService (`Services/`):**
- `GetWalletAsync` — ดึง wallet ของ user
- `DepositAsync` — เพิ่มยอด, สร้าง Transaction + LedgerEntry (Credit), optimistic concurrency ผ่าน RowVersion, idempotency check/save
- `WithdrawAsync` — ตรวจ balance เพียงพอ, หักยอด, สร้าง Transaction + LedgerEntry (Debit), optimistic concurrency, idempotency
- `TransferAsync` — โอนระหว่าง wallet สองใบ, สร้าง Transaction + 2 LedgerEntries (Debit source + Credit dest), optimistic concurrency บน wallet ทั้งสอง, idempotency
- ทุก operation ใช้ DB transaction เดียว (`BeginTransactionAsync`)
- `DbUpdateConcurrencyException` → rollback + throw 409 message

**ITransactionService + TransactionService (`Services/`):**
- `GetHistoryAsync` — ดึง transaction ของ wallet user, filter ตาม type/status/from/to, offset pagination
- `GetByIdAsync` — ดึง transaction เดี่ยว พร้อม ownership check

**FluentValidation Validators (`Validators/`):**
- `DepositRequestValidator` — amount > 0, amount ≤ 1,000,000, precision ≤ 4 decimal, description ≤ 500 chars
- `WithdrawRequestValidator` — เหมือน deposit
- `TransferRequestValidator` — destinationWalletId required, rules เหมือน deposit

**Controllers:**
- `WalletController` — `GET /api/wallets/me`, `POST /api/wallets/deposit`, `POST /api/wallets/withdraw`, `POST /api/wallets/transfer` (รับ `X-Idempotency-Key` header)
- `TransactionController` — `GET /api/transactions`, `GET /api/transactions/{id}`

**ServiceExtensions:**
- register `IWalletService`, `ITransactionService`
- `AddFluentValidationAutoValidation()` + `AddValidatorsFromAssemblyContaining<>()`

**Logging:**
- `WalletService` log ทุก Deposit/Withdraw/Transfer สำเร็จ ด้วย WalletId, Amount, TxId

---

#### Frontend

**API modules:**
- `api/wallet.ts` — getMyWallet, deposit, withdraw, transfer (รับ idempotencyKey)
- `api/transactions.ts` — getHistory (pagination + filter params), getById

**Types อัปเดต:**
- `Wallet` — เอา `userId` ออก, เพิ่ม `createdAt` ให้ตรง WalletResponse
- `PaginatedResult<T>` — เพิ่ม `hasNext`, `hasPrev`

**Layout + Router:**
- `components/ui/Layout.tsx` — nav bar (Dashboard / Wallet / Transactions), user display, logout button
- `lib/router.tsx` — ห่อ protected routes ด้วย `<Layout />`

**DashboardPage (`pages/dashboard/DashboardPage.tsx`):**
- Wallet balance card (gradient)
- Quick actions: Deposit / Withdraw / Transfer (link ไป WalletPage)
- Recent transactions (5 รายการล่าสุด) พร้อม StatusBadge, AmountDisplay (green/red ตามทิศทางเงิน)
- Loading skeleton ระหว่างรอ API

**WalletPage (`pages/wallet/WalletPage.tsx`):**
- Wallet balance card
- Tab panel: Deposit / Withdraw / Transfer
- DepositForm — react-hook-form + Zod, idempotency key ทุก submit, invalidate query cache
- WithdrawForm — เหมือน deposit + client-side balance validation
- TransferForm — เหมือน withdraw + UUID field
- Success/Error messages หลัง submit, reset form หลัง success

**TransactionsPage (`pages/transactions/TransactionsPage.tsx`):**
- Filter bar: type, status, from date, to date, clear button
- Table: วันที่, TypeBadge, amount, StatusBadge, description
- Offset pagination: Previous / Next / "x / n pages" + count
- `placeholderData` เพื่อไม่ flash ขณะเปลี่ยนหน้า

---

### สถานะสิ้นสุด Phase 3

| รายการ | สถานะ |
|--------|-------|
| Backend: Wallet Balance column + migration | ✅ |
| Backend: Deposit / Withdraw / Transfer API | ✅ |
| Backend: Optimistic concurrency (RowVersion) | ✅ |
| Backend: Idempotency key (X-Idempotency-Key header) | ✅ |
| Backend: Double-entry ledger (LedgerEntry Debit/Credit) | ✅ |
| Backend: Transaction history API (pagination + filter) | ✅ |
| Backend: FluentValidation (amount, precision, description) | ✅ |
| Backend: Transaction logs via Serilog | ✅ |
| Frontend: Wallet API + Transaction API modules | ✅ |
| Frontend: Layout + Navigation | ✅ |
| Frontend: Dashboard (balance, recent tx, quick actions) | ✅ |
| Frontend: Wallet page (Deposit/Withdraw/Transfer forms) | ✅ |
| Frontend: Transactions page (table, pagination, filter) | ✅ |

**Phase 4 ถัดไป:** Quality & Testing — Unit tests, Integration tests (Testcontainers), Concurrency tests + UI polish

---

## 2026-05-20 — Phase 4: Quality & Testing

### Session 4 — Backend Tests + Frontend UI Improvements

**สิ่งที่ทำ:**

#### Backend Tests (`backend/tests/WalletApp.Tests/`)

**อัปเดต `WalletApp.Tests.csproj`:**
- เพิ่ม `ProjectReference` ไปยัง `WalletApp.API`
- เพิ่ม `Testcontainers.PostgreSql 4.3.0` — PostgreSQL container สำหรับ integration tests
- เพิ่ม explicit `Microsoft.EntityFrameworkCore 10.0.8` + `Npgsql.EntityFrameworkCore.PostgreSQL 10.0.1` เพื่อแก้ version conflict กับ Testcontainers

**Unit Tests (`Unit/ValidatorTests.cs`) — 19 tests:**
- `DepositRequestValidator`: amount > 0, amount ≤ 1,000,000, precision ≤ 4 decimal, description ≤ 500 chars
- `WithdrawRequestValidator`: กฎเดียวกับ deposit
- `TransferRequestValidator`: destinationWalletId ต้องไม่ empty, amount rules เดียวกัน

**Integration Fixture (`Integration/PostgresFixture.cs`):**
- `IAsyncLifetime` — start container, run migrations ใน `InitializeAsync`, stop ใน `DisposeAsync`
- `[CollectionDefinition("Integration")]` — share single container ทุก integration + concurrency tests
- Helper: `SeedUserWithWalletAsync(initialBalance)`, `GetBalanceAsync(userId)`

**Integration Tests (`Integration/WalletServiceTests.cs`):**
- GetWallet: return wallet, throw KeyNotFoundException ถ้า user ไม่มี
- Deposit: เพิ่ม balance, return Completed transaction, accumulate หลาย deposits, idempotency key ป้องกัน duplicate
- Withdraw: ลด balance, throw ถ้า insufficient, exact balance → 0
- Transfer: โยนเงินระหว่าง wallet atomically, throw ถ้า insufficient / same wallet / wallet ไม่มี
- Transaction history: filter by type ทำงานถูกต้อง

**Concurrency Tests (`Concurrency/ConcurrencyTests.cs`):**
- `ConcurrentDeposits_FinalBalanceEqualsSuccessfulDepositsSum` — ยิง 10 deposits พร้อมกัน ตรวจ balance ถูกต้อง
- `ConcurrentWithdrawals_BalanceNeverGoesNegative` — ยิง 10 withdrawals บน balance $500 ตรวจว่า balance ≥ 0
- `SequentialDeposits_BalanceIsExact` — 5 sequential deposits ตรวจ balance = 500
- `ConcurrentCallsWithSameIdempotencyKey_OnlyChargesOnce` — 5 concurrent calls ด้วย same key → balance = 100 เท่านั้น

**ปัญหาที่เจอและแก้:**
1. `FluentValidation.TestHelper` ไม่มีเป็น package แยก ใน v11+ รวมอยู่ใน main package แล้ว
2. Testcontainers 4.3.0 pulls `Microsoft.EntityFrameworkCore 10.0.4` conflict กับ WalletApp.API ที่ใช้ 10.0.8 → แก้โดย pin explicit packages ใน test csproj
3. `PaginatedResult.Items` เป็น `IEnumerable<T>` ไม่ใช่ `List<T>` → ใช้ `.ToList()[0]` แทน `[0]` โดยตรง

---

#### Frontend UI Improvements

**Reusable Components ใหม่ (`components/ui/`):**
- `Badge.tsx` — `StatusBadge` + `TypeBadge` extracted จาก Dashboard + Transactions (ลด duplication)
- `Spinner.tsx` — `Spinner`, `PageSpinner`, `SkeletonBlock` สำหรับ loading states
- `Alert.tsx` — `Alert`, `ErrorMessage`, `SuccessMessage` สำหรับ feedback messages

**Layout (`components/ui/Layout.tsx`) — Responsive:**
- เพิ่ม hamburger menu บน mobile (`sm:hidden`) พร้อม open/close state
- Mobile menu แสดง nav links + logout ใน drawer เมื่อกด hamburger
- `isActive()` helper ใช้ `pathname.startsWith()` แทน `===` เพื่อ match nested routes ได้ถูกต้อง
- `py-6 sm:py-8` ปรับ padding ให้ดีขึ้นบน mobile

**DashboardPage:**
- ใช้ `StatusBadge` จาก shared component
- ใช้ `SkeletonBlock` แทน inline `animate-pulse`
- เพิ่ม `isError` state สำหรับ wallet + transaction queries

**TransactionsPage:**
- ใช้ `StatusBadge` + `TypeBadge` จาก shared components
- Filter bar เปลี่ยนเป็น `grid grid-cols-2 sm:flex` ให้ responsive
- เพิ่ม mobile card view (`sm:hidden`) แสดง transaction เป็น card แทน table
- เพิ่ม `isError` state

**WalletPage:**
- ใช้ `ErrorMessage` + `SuccessMessage` จาก shared components
- Loading state เปลี่ยนจาก "Loading wallet…" text เป็น skeleton blocks
- เพิ่ม `isError` state ทั้ง wallet card และ form area

**Auth Pages (Login + Register):**
- ใช้ `ErrorMessage` จาก shared components แทน inline div

---

### สถานะสิ้นสุด Phase 4

| รายการ | สถานะ |
|--------|-------|
| Backend: Unit Tests — 19 tests (Validators) | ✅ |
| Backend: Integration Tests — WalletService, TransactionService (Testcontainers PostgreSQL) | ✅ (requires Docker) |
| Backend: Concurrency Tests — balance correctness, idempotency under concurrency | ✅ (requires Docker) |
| Frontend: Reusable Components (Badge, Spinner, Alert) | ✅ |
| Frontend: Error handling ครบทุก page (isError states) | ✅ |
| Frontend: Responsive Layout (hamburger menu, mobile card view) | ✅ |
| TypeScript type check — 0 errors | ✅ |

**Phase 5 ถัดไป:** Admin Panel + Documentation (Architecture Diagram, ADR, README)

---

## 2026-05-20 — Phase 5: Admin & Documentation

### Session 5 — Admin Panel + Swagger Docs + Architecture Diagrams + ADR + README

**สิ่งที่ทำ:**

#### Backend

**Admin DTOs (`Models/DTOs/Admin/`):**
- `AdminUserResponse` — id, email, firstName, lastName, role, isActive, walletId, walletBalance, walletCurrency, createdAt
- `AdminTransactionResponse` — id, sourceUserEmail, sourceWalletId, destinationWalletId, type, status, amount, currency, description, createdAt
- `AdminUserListQuery` — page, pageSize, search
- `AdminTransactionQuery` — page, pageSize, type, status, from, to, walletId

**IAdminService + AdminService (`Services/`):**
- `GetUsersAsync` — list users พร้อม wallet balance, search by name/email, offset pagination
- `ToggleUserStatusAsync` — toggle isActive, return updated user
- `GetAllTransactionsAsync` — all transactions ในระบบ, filter ตาม type/status/from/to/walletId

**AdminController (`Controllers/AdminController.cs`):**
- `GET /api/admin/users` — `[Authorize(Roles = "Admin")]`
- `PATCH /api/admin/users/{id}/toggle-status`
- `GET /api/admin/transactions`

**Swagger Documentation:**
- เปิด `<GenerateDocumentationFile>true</GenerateDocumentationFile>` ใน csproj
- เพิ่ม `IncludeXmlComments(xmlPath)` ใน SwaggerGen
- เพิ่ม XML `<summary>`, `<remarks>` พร้อม HTTP example, `<response>` ครบทุก controller (Auth, Wallet, Transaction, Admin)
- อัปเดต Swagger description แสดงวิธีใช้ auth และ key features

#### Frontend

**Types อัปเดต (`types/api.ts`):**
- เพิ่ม `AdminUser` interface
- เพิ่ม `AdminTransaction` interface

**Admin API Module (`api/admin.ts`):**
- `getUsers(query)` — GET /api/admin/users
- `toggleUserStatus(id)` — PATCH /api/admin/users/{id}/toggle-status
- `getAllTransactions(query)` — GET /api/admin/transactions

**Layout อัปเดต:**
- Admin role เห็น "Admin" link ใน navbar (desktop + mobile)
- User role ไม่เห็น admin link

**AdminPage (`pages/admin/AdminPage.tsx`):**
- 2 tabs: Users / Transactions
- **UsersTab**: search form, desktop table + mobile card view, enable/disable button ด้วย `useMutation`, pagination
- **TransactionsTab**: filter bar (type, status, from, to), desktop table + mobile card view, pagination

#### Documentation

**`docs/architecture.md`:**
- Mermaid sequence diagram: API request flow ผ่าน middleware pipeline
- Mermaid ER diagram: ทุก table + relationship + double-entry ledger explanation
- Mermaid deployment diagram: cloud (Vercel + Azure + PostgreSQL + Redis) + local Docker Compose

**`docs/adr.md`:**
- ADR-001: JWT + Refresh Token — เหตุผล stateless, latency, rotation strategy
- ADR-002: Double-Entry Ledger — ปัญหา single balance column, invariants, compliance
- ADR-003: Idempotency Keys — scenario double charge, UUID lifecycle, thread safety
- ADR-004: Optimistic Locking — เปรียบเทียบ pessimistic vs optimistic, throughput vs contention

**`README.md`:**
- Quick Start ด้วย docker compose up (3 commands)
- Environment variables table
- API Reference: curl/HTTP examples ครบทุก endpoint
- Test runner instructions
- Project structure tree
- Links ไป architecture.md + adr.md

---

### สถานะสิ้นสุด Phase 5

| รายการ | สถานะ |
|--------|-------|
| Backend: Admin API (users + toggle-status + all transactions) | ✅ |
| Backend: Swagger XML docs (summary, remarks, examples, response codes) | ✅ |
| Frontend: Admin Panel (Users tab + Transactions tab, responsive) | ✅ |
| Frontend: Admin link in navbar for Admin role | ✅ |
| TypeScript type check — 0 errors | ✅ |
| docs/architecture.md (3 Mermaid diagrams) | ✅ |
| docs/adr.md (4 ADRs) | ✅ |
| README.md (quick start in 3 commands, full API reference) | ✅ |

**Phase 6 ถัดไป:** Deployment (PostgreSQL hosting + Backend on Azure/Render + Frontend on Vercel + GitHub Actions CI/CD)

---

## 2026-05-21 — Phase 6: Deployment & CI/CD

### Session 6 — Infrastructure as Code + CI/CD Pipeline

**สิ่งที่ทำ:**

#### Backend Production Config

**`appsettings.Production.json`:**
- Log level `Warning` ทุก category เพื่อลด noise ใน production
- Connection strings, JWT secret, CORS origins มาจาก environment variables ทั้งหมด (ไม่ hardcode ใน file)

**`Program.cs` อัปเดต:**
- เพิ่ม `UseForwardedHeaders` (XForwardedFor + XForwardedProto) — จำเป็นสำหรับ Render/Azure ที่ terminate TLS ที่ load balancer
- Guard `UseHttpsRedirection()` ไว้เฉพาะ Development — ป้องกัน redirect loop เมื่อ app รับ HTTP จาก internal proxy
- เพิ่ม `GET /health` endpoint — ใช้ Render health check และ monitoring

#### Infrastructure Files

**`render.yaml`** (Render IaC):
- `type: web`, `runtime: docker` — deploy จาก `./backend/Dockerfile`
- `healthCheckPath: /health` — Render probe ก่อน route traffic
- Environment variables ที่กำหนด:
  - `ASPNETCORE_ENVIRONMENT=Production`, `ASPNETCORE_URLS=http://+:8080`
  - `Jwt__Secret` → `generateValue: true` (Render สร้างให้อัตโนมัติ)
  - `ConnectionStrings__DefaultConnection`, `ConnectionStrings__Redis`, `AllowedOrigins__0` → `sync: false` (ตั้งค่าใน dashboard)

**`frontend/vercel.json`** (Vercel SPA routing):
- `{ "handle": "filesystem" }` → serve static files ก่อน
- Fallback `src: "/.*"` → `dest: "/index.html"` — ป้องกัน 404 เมื่อ direct URL access ไปยัง React route เช่น `/dashboard`

#### CI/CD Pipeline

**`.github/workflows/ci-cd.yml`:**

**Jobs:**
1. `backend` — Build & Test:
   - `actions/setup-dotnet@v4` → dotnet 10.0.x
   - `dotnet restore` → `dotnet build -c Release` → `dotnet test` (ครอบคลุม Unit + Integration via Testcontainers + Concurrency tests)
2. `frontend` — Type Check & Build:
   - `actions/setup-node@v4` → Node 22, cache npm
   - `npm ci` → `npx tsc --noEmit` → `npm run build`
3. `deploy-backend` (main branch + push only, needs backend + frontend pass):
   - `curl -X POST ${{ secrets.RENDER_DEPLOY_HOOK_URL }}` — trigger Render redeploy
4. `deploy-frontend` (main branch + push only, needs backend + frontend pass):
   - `npx vercel --token ... --prod --yes` — deploy ไป Vercel production

**Flow:**
- PR ไป main → รัน build + test เท่านั้น (ไม่ deploy)
- Push ไป main → รัน build + test → ถ้าผ่านทั้งคู่ → deploy backend + frontend อัตโนมัติ

#### Updated Files

**`.env.example`:** เพิ่ม production environment variables (commented out) สำหรับ:
- `ConnectionStrings__DefaultConnection` (Supabase/Railway)
- `ConnectionStrings__Redis` (Upstash)
- `Jwt__Secret`
- `AllowedOrigins__0`
- `VITE_API_URL` (Vercel build var)

---

### สิ่งที่ user ต้องทำด้วยตัวเอง (Manual Setup)

| ขั้นตอน | รายละเอียด |
|---------|-----------|
| 1. สร้าง GitHub repo | `git init` → `git remote add origin <url>` → `git push` |
| 2. Supabase / Railway | สร้าง PostgreSQL database → copy connection string |
| 3. Upstash | สร้าง Redis database → copy `redis://default:...` connection string |
| 4. Render | สร้าง Web Service จาก GitHub repo → ตั้ง env vars ตาม render.yaml → copy deploy hook URL |
| 5. Vercel | Import GitHub repo (เลือก `frontend/` เป็น root) → ตั้ง `VITE_API_URL` = Render URL |
| 6. GitHub Secrets | ตั้ง `RENDER_DEPLOY_HOOK_URL`, `VERCEL_TOKEN`, `VERCEL_ORG_ID`, `VERCEL_PROJECT_ID` |
| 7. Render env vars | ตั้ง `ConnectionStrings__DefaultConnection`, `ConnectionStrings__Redis`, `AllowedOrigins__0` |

---

### สถานะสิ้นสุด Phase 6 (Infrastructure as Code)

| รายการ | สถานะ |
|--------|-------|
| `appsettings.Production.json` — production logging config | ✅ |
| `Program.cs` — ForwardedHeaders + health endpoint + guard HTTPS redirect | ✅ |
| `render.yaml` — Render IaC (Docker deploy + env var declarations) | ✅ |
| `frontend/vercel.json` — SPA fallback routing | ✅ |
| `.github/workflows/ci-cd.yml` — build + test + deploy pipeline | ✅ |
| `.env.example` — production env var documentation | ✅ |
| Actual cloud deployment | ⏳ รอ user ทำ manual setup steps |

**Phase 6.5 ถัดไป:** Prod / Staging Separation

---

## 2026-05-21 — Phase 6.5: Prod / Staging Separation

### Session 7 — แยก Environment Staging และ Production

**Branch strategy:** `develop` → staging | `main` → production

**สิ่งที่ทำ:**

#### `render.yaml` — 2 services

- **`walletapp-stg`** (`branch: develop`, `ASPNETCORE_ENVIRONMENT=Staging`):
  - DB / Redis / JWT / CORS มี env vars ของตัวเองแยกจาก prod
- **`walletapp-prod`** (`branch: main`, `ASPNETCORE_ENVIRONMENT=Production`):
  - เหมือนกัน แต่ชี้ไปที่ production DB/Redis

#### `appsettings.Staging.json`

- Log level `Information` (verbose กว่า prod เพื่อ debug ได้)
- Swagger เปิดใน Staging environment

#### `Program.cs`

- Swagger เปิดทั้ง `IsDevelopment()` และ `IsStaging()`
- HTTPS redirect เปิดเฉพาะ `IsDevelopment()` เท่านั้น (staging + prod รับ HTTP จาก Render proxy)

#### `.github/workflows/ci-cd.yml` — 4 deploy jobs แยกชัดเจน

| Job | Trigger | Action |
|-----|---------|--------|
| `deploy-stg-backend` | push to `develop` | `curl RENDER_DEPLOY_HOOK_STG` |
| `deploy-stg-frontend` | push to `develop` | `npx vercel --yes` (preview, ไม่มี `--prod`) |
| `deploy-prod-backend` | push to `main` | `curl RENDER_DEPLOY_HOOK_PROD` |
| `deploy-prod-frontend` | push to `main` | `npx vercel --prod --yes` |

ทุก deploy job มี `needs: [backend, frontend]` — deploy เกิดหลัง build + test ผ่านเสมอ

#### `.env.example`

- แยก section Staging และ Production อย่างชัดเจน
- บอก Render service name และ Vercel URL ที่ควรตั้ง

---

### GitHub Secrets ที่ต้องตั้ง (อัปเดตจาก Phase 6)

| Secret | ใช้โดย |
|--------|--------|
| `RENDER_DEPLOY_HOOK_STG` | deploy-stg-backend |
| `RENDER_DEPLOY_HOOK_PROD` | deploy-prod-backend |
| `VERCEL_TOKEN` | deploy-stg-frontend + deploy-prod-frontend |
| `VERCEL_ORG_ID` | Vercel jobs |
| `VERCEL_PROJECT_ID` | Vercel jobs (1 project ใช้ร่วมกัน) |

---

### สถานะสิ้นสุด Phase 6.5

| รายการ | สถานะ |
|--------|-------|
| `render.yaml` — 2 services (stg + prod) แยก branch + env vars | ✅ |
| `appsettings.Staging.json` — Swagger เปิด, log Information | ✅ |
| `Program.cs` — Swagger ใน Dev+Staging, HTTPS redirect เฉพาะ Dev | ✅ |
| `ci-cd.yml` — 4 deploy jobs แยก stg/prod ตาม branch | ✅ |
| `.env.example` — แยก section stg / prod | ✅ |

**Phase 7 ถัดไป (Optional):** Monitoring, Queue System (RabbitMQ + Outbox), Advanced Features

---
