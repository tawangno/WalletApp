# Architecture Decision Records (ADR)

> บันทึกเหตุผลเบื้องหลังการตัดสินใจสำคัญ 4 เรื่องในโปรเจกต์นี้

---

## ADR-001: JWT + Refresh Token แทน Session-based Auth

**สถานะ:** Accepted  
**วันที่:** 2026-05-19

### Context

ระบบ Wallet ต้องการ authentication ที่ stateless และ scale ได้ รองรับหลาย server โดยไม่ต้องแชร์ session store

### Decision

ใช้ **JWT (JSON Web Token)** เป็น access token อายุสั้น (15 นาที) คู่กับ **Refresh Token** อายุยาว (7 วัน) ที่เก็บใน database

### Rationale

| เกณฑ์ | Session-based | JWT + Refresh Token |
|-------|--------------|---------------------|
| Scalability | ต้องแชร์ session store ระหว่าง server | Stateless — server ใดก็ validate ได้ |
| Revocation | ลบ session ได้ทันที | ต้องใช้ blacklist (Redis) |
| DB Roundtrip | ทุก request ต้อง query session | แค่ verify signature (ไม่ hit DB) |
| Latency | สูงกว่า (DB query ทุก request) | ต่ำกว่า (verify signature local) |

**ทำไม access token ต้องอายุสั้น (15 นาที)?**  
เพราะ JWT ไม่สามารถ revoke ได้โดยตรง ถ้า token หลุดออกไป damage จำกัดอยู่แค่ 15 นาที

**ทำไม refresh token ต้องเก็บใน DB?**  
เพื่อให้ revoke ได้เมื่อ user logout หรือ token ถูก compromise ใช้ rotation strategy (refresh ทุกครั้งจะ revoke token เก่า ออก token ใหม่)

**Redis Blacklist สำหรับ Logout:**  
เมื่อ logout ระบบ blacklist `jti` (JWT ID) ใน Redis พร้อม TTL เท่ากับอายุที่เหลือของ token ทุก request ตรวจ Redis blacklist ผ่าน `OnTokenValidated` event

### Consequences

- ✅ Stateless — ready สำหรับ horizontal scaling
- ✅ ต่ำ latency ไม่ต้อง query DB ทุก request
- ⚠️ ต้องมี Redis สำหรับ blacklist (complexity เพิ่มขึ้น)
- ⚠️ Client ต้องจัดการ token refresh เอง (axios interceptor)

---

## ADR-002: Append-only Ledger แทน Single Balance Column

**สถานะ:** Accepted  
**วันที่:** 2026-05-19

### Context

ระบบการเงินต้องการ auditability สูง — ต้องสามารถตรวจสอบยอดเงิน ณ วันใดก็ได้ และหาต้นตอของ discrepancy ได้ทันที

### Decision

ใช้ **Append-only Ledger** — ทุก operation เพิ่มแถว LedgerEntry ที่ไม่มีการแก้หรือลบ แทนที่จะแค่ update `balance` column เดียว: transfer สร้างคู่ Debit (ต้นทาง) + Credit (ปลายทาง), deposit สร้าง Credit หนึ่งแถว, withdraw สร้าง Debit หนึ่งแถว

ยังไม่ใช่ double-entry เต็มรูปแบบ เพราะ deposit และ withdraw ไม่มีอีกฝั่งของบัญชี ขั้นต่อไปคือเพิ่ม system settlement wallet ให้เป็นอีกฝั่ง เพื่อให้ Debit เท่ากับ Credit ในทุก transaction

### Rationale

**ปัญหาของ Single Balance Column:**

```sql
-- ถ้าแค่ UPDATE balance
UPDATE wallets SET balance = balance + 1000 WHERE id = ?

-- คำถามที่ตอบไม่ได้:
-- - balance เมื่อ 3 เดือนที่แล้วคือเท่าไหร่?
-- - ทำไม balance ถึงไม่ตรงกับที่ควรเป็น?
-- - รายการไหนทำให้ balance เป็นลบ?
```

**ด้วย Append-only Ledger (ตัวอย่าง transfer):**

```sql
-- ทุก transaction สร้าง LedgerEntry
INSERT INTO ledger_entries (wallet_id, transaction_id, entry_type, amount, balance_after)
VALUES
  (source_wallet_id, tx_id, 'Debit', 200.00, 800.00),   -- ส่งออก
  (dest_wallet_id,   tx_id, 'Credit', 200.00, 1200.00);  -- รับเข้า

-- Invariant ที่ verify ได้เสมอ:
-- SUM(Credit entries) - SUM(Debit entries) = current balance
```

**ข้อดีที่ได้:**
1. **Time-travel queries**: `SELECT balance_after FROM ledger_entries WHERE created_at <= ? ORDER BY created_at DESC LIMIT 1`
2. **Reconciliation**: ตรวจสอบว่า `wallet.balance` ตรงกับ sum ของ ledger entries ได้เสมอ
3. **Compliance**: มี audit trail ครบทุก operation ตอบ regulator ได้

### Consequences

- ✅ Full audit trail — ย้อนดูยอดเงิน ณ เวลาใดก็ได้
- ✅ Consistency verifiable — sum of ledger = current balance
- ⚠️ เขียน data มากขึ้น (2 rows แทน 1 UPDATE)
- ⚠️ Query ซับซ้อนขึ้นเล็กน้อย

---

## ADR-003: Idempotency Keys สำหรับ Financial Operations

**สถานะ:** Accepted  
**วันที่:** 2026-05-19

### Context

ระบบการเงินเจอปัญหา "double charge" เมื่อ client retry request ที่ timeout — เซิร์ฟเวอร์อาจ process แล้วแต่ response ไม่ถึง client

### Decision

รองรับ **`X-Idempotency-Key` header** (UUID) บน deposit/withdraw/transfer — ถ้า key เดิมส่งมาอีกครั้ง ให้ return cached response โดยไม่ทำซ้ำ

### Rationale

**Scenario ที่เกิดปัญหาโดยไม่มี idempotency:**

```
1. Client ส่ง POST /api/wallets/withdraw (amount: 500)
2. Server process สำเร็จ (balance ลด)
3. Network timeout — client ไม่ได้รับ response
4. Client retry → Server withdraw อีกครั้ง → ผู้ใช้เสียเงินสองเท่า
```

**การแก้ปัญหาด้วย Idempotency Key:**

```
1. Client สร้าง UUID: "550e8400-e29b-41d4-a716-446655440000"
2. Client ส่ง POST /api/wallets/withdraw + X-Idempotency-Key: {uuid}
3. Server process + บันทึก key + response ใน IdempotencyKeys table
4. Network timeout — client retry ด้วย key เดิม
5. Server พบ key ใน DB → return cached response ทันที ไม่ทำซ้ำ
```

**Partial idempotency window:** Key มี TTL 24 ชั่วโมง เพียงพอสำหรับ retry window ของ client

**Thread safety:** ใช้ `ON CONFLICT` / unique constraint บน key column ใน DB transaction เดียวกับ operation จึงปลอดภัยต่อ concurrent retry

### Consequences

- ✅ ป้องกัน duplicate transaction จาก network retry
- ✅ Client safe to retry — ได้ response เดิมเสมอ
- ⚠️ Client ต้องสร้างและเก็บ UUID ก่อน request
- ⚠️ ต้องมี cleanup job สำหรับ expired keys (Phase 7)

---

## ADR-004: Optimistic Locking แทน Pessimistic Locking

**สถานะ:** Accepted  
**วันที่:** 2026-05-19

### Context

ระบบ Wallet เจอ race condition เมื่อมี concurrent withdrawal หลายอัน เช่น user กด Withdraw สองครั้งพร้อมกัน ทั้งสอง request อ่าน balance เดิม แล้วทั้งคู่ก็หัก — ทำให้ balance ติดลบได้

### Decision

ใช้ **Optimistic Locking** ผ่าน `RowVersion` (Guid) column บน Wallets table แทนที่จะใช้ `SELECT FOR UPDATE` (Pessimistic Locking)

### Rationale

**Pessimistic Locking (`SELECT FOR UPDATE`):**
```sql
BEGIN;
SELECT * FROM wallets WHERE id = ? FOR UPDATE;  -- ล็อก row
UPDATE wallets SET balance = balance - 500;
COMMIT;
```
- ✅ ง่าย ไม่ต้อง retry
- ❌ Request อื่นต้องรอ lock → throughput ต่ำ
- ❌ Deadlock risk เมื่อ transfer (lock 2 wallets พร้อมกัน)

**Optimistic Locking (ที่เลือก):**
```sql
-- อ่าน row_version ตอน SELECT
SELECT *, row_version FROM wallets WHERE id = ?;  -- row_version = 'abc'

-- UPDATE ต่อเมื่อ row_version ยังเป็น 'abc'
UPDATE wallets
SET balance = balance - 500, row_version = 'def'
WHERE id = ? AND row_version = 'abc';

-- ถ้า affected rows = 0 → version เปลี่ยนไป → 409 Conflict
```

**เหตุผลที่เลือก Optimistic:**
1. **Low contention scenario**: ผู้ใช้ทั่วไปไม่ได้ withdraw พร้อมกันบ่อย → conflict เกิดน้อย → ไม่ต้อง lock
2. **Better throughput**: ไม่มี lock ทำให้ concurrent reads เร็วกว่า
3. **EF Core native support**: `IsConcurrencyToken()` + `DbUpdateConcurrencyException` พร้อมใช้ทันที

**เมื่อ conflict เกิด (409):** Client รับ 409 → retry request ด้วย idempotency key เดิม → server อ่าน balance ใหม่ที่ถูกต้อง

### Consequences

- ✅ High read throughput — ไม่มี lock overhead
- ✅ ไม่มี deadlock risk
- ✅ EF Core จัดการให้ผ่าน `DbUpdateConcurrencyException`
- ⚠️ Client ต้องรับ 409 และ retry (แต่ idempotency key ป้องกัน double-charge)
- ⚠️ High contention (เช่น flash sale) อาจ retry บ่อย — แต่ไม่ใช่ use case ของระบบนี้
