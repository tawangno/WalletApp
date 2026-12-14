# Architecture Diagrams

---

## 1. API Request Flow

Sequence ของ request จาก browser ไปถึง database และกลับมา

```mermaid
sequenceDiagram
    participant C as Browser / Client
    participant N as nginx (Frontend)
    participant M as Middleware Pipeline
    participant CT as Controller
    participant S as Service
    participant DB as PostgreSQL
    participant R as Redis

    C->>N: HTTP Request
    N->>M: Proxy /api/* → Backend :8080

    rect rgb(240, 248, 255)
        note over M: Middleware Pipeline
        M->>M: CorrelationIdMiddleware<br/>(generate X-Correlation-ID)
        M->>M: SerilogRequestLogging<br/>(log method + path)
        M->>M: RateLimiter<br/>(60 req/min per IP)
        M->>M: JwtBearerAuth<br/>(validate token + Redis blacklist check)
        M->>M: ExceptionHandlingMiddleware<br/>(catch + map errors)
    end

    M->>CT: Route to Controller
    CT->>CT: FluentValidation<br/>(auto-validate request body)
    CT->>S: Call Service method

    rect rgb(240, 255, 240)
        note over S: Service Layer
        S->>DB: BEGIN TRANSACTION
        S->>DB: SELECT wallet (with RowVersion)
        S->>DB: UPDATE wallet balance
        S->>DB: INSERT transaction + ledger entries
        S->>DB: INSERT idempotency key (if provided)
        S->>DB: COMMIT
        S->>R: Cache / blacklist operations (if needed)
    end

    S-->>CT: Result DTO
    CT-->>M: ApiResponse<T> { success, data, correlationId }
    M-->>C: HTTP Response + X-Correlation-ID header
```

---

## 2. Database Schema (Append-only Ledger Model)

ER diagram แสดง relationship ของทุก table และหลักการ append-only ledger

```mermaid
erDiagram
    USERS {
        uuid id PK
        string email UK
        string password_hash
        string first_name
        string last_name
        string role
        bool is_active
        timestamp created_at
        timestamp updated_at
    }

    WALLETS {
        uuid id PK
        uuid user_id FK
        decimal balance "decimal(19,4)"
        string currency
        bool is_active
        uuid row_version "optimistic lock"
        timestamp created_at
        timestamp updated_at
    }

    TRANSACTIONS {
        uuid id PK
        uuid source_wallet_id FK
        uuid destination_wallet_id FK "nullable"
        enum type "Deposit|Withdrawal|Transfer"
        enum status "Pending|Completed|Failed"
        decimal amount "decimal(19,4)"
        string currency
        string description "nullable"
        string idempotency_key UK "nullable"
        timestamp created_at
        timestamp updated_at
    }

    LEDGER_ENTRIES {
        uuid id PK
        uuid wallet_id FK
        uuid transaction_id FK
        enum entry_type "Debit|Credit"
        decimal amount "decimal(19,4)"
        decimal balance_after "decimal(19,4)"
        timestamp created_at
    }

    REFRESH_TOKENS {
        uuid id PK
        uuid user_id FK
        string token UK
        timestamp expires_at
        bool is_revoked
        timestamp created_at
    }

    IDEMPOTENCY_KEYS {
        uuid id PK
        string key UK
        string endpoint
        text response_body
        int status_code
        timestamp expires_at
        timestamp created_at
    }

    AUDIT_LOGS {
        uuid id PK
        uuid user_id FK "nullable"
        string action
        string entity_type
        text old_values "nullable"
        text new_values "nullable"
        string ip_address "nullable"
        string correlation_id "nullable"
        timestamp created_at
    }

    USERS ||--o| WALLETS : "has one"
    USERS ||--o{ REFRESH_TOKENS : "has many"
    USERS ||--o{ AUDIT_LOGS : "has many"
    WALLETS ||--o{ TRANSACTIONS : "source of"
    WALLETS ||--o{ LEDGER_ENTRIES : "has many"
    TRANSACTIONS ||--o{ LEDGER_ENTRIES : "creates"
```

### ทำไมถึงใช้ Append-only Ledger?

แทนที่จะเก็บแค่ `balance` column ตรงๆ ระบบนี้เพิ่ม `LedgerEntry` ทุกครั้งที่เงินขยับ (transfer สร้างเป็นคู่):

| Operation | LedgerEntry ที่สร้าง |
|-----------|---------------------|
| Deposit 1000 บาท | Credit wallet ผู้รับ 1000 |
| Withdraw 500 บาท | Debit wallet ผู้จ่าย 500 |
| Transfer 200 บาท | Debit source 200 + Credit destination 200 |

ข้อดี:
- **Auditability**: สามารถ reconstruct balance ณ วันใดก็ได้จาก ledger entries
- **Consistency check**: Sum(Credits) - Sum(Debits) ต้องเท่ากับ balance เสมอ
- **Traceability**: รู้ว่าเงินมาจากไหน ไปไหน โดยไม่ต้องเดา

---

## 3. Deployment Architecture

แสดง infrastructure เมื่อ deploy บน cloud (Phase 6)

```mermaid
graph TB
    subgraph Internet
        User[👤 User Browser]
        Dev[👨‍💻 Developer]
    end

    subgraph Vercel ["Vercel (Frontend CDN)"]
        FE[React + Vite<br/>Static Site]
    end

    subgraph Azure ["Azure (Backend)"]
        BE[ASP.NET Core<br/>App Service]
        subgraph AzureDB ["Azure Database"]
            PG[(PostgreSQL 16<br/>Managed)]
        end
        subgraph AzureCache ["Azure Cache"]
            RD[(Redis<br/>Managed)]
        end
    end

    subgraph GitHub ["GitHub"]
        Repo[Repository]
        CI[GitHub Actions<br/>CI/CD Pipeline]
    end

    User -->|HTTPS| FE
    FE -->|API calls /api/*| BE
    BE -->|SQL queries| PG
    BE -->|Cache / blacklist| RD

    Dev -->|git push| Repo
    Repo -->|trigger| CI
    CI -->|dotnet test ✅| CI
    CI -->|deploy| BE
    CI -->|deploy| FE
```

### Local Development (Docker Compose)

```mermaid
graph LR
    subgraph Docker Compose
        FE2[Frontend<br/>nginx:3000]
        BE2[Backend<br/>:8080]
        PG2[(PostgreSQL<br/>:5432)]
        RD2[(Redis<br/>:6379)]
    end

    Browser --> FE2
    FE2 -->|proxy /api/*| BE2
    BE2 --> PG2
    BE2 --> RD2
```

`docker compose up` เดียว ได้ทั้งระบบทำงานบน local ทันที
