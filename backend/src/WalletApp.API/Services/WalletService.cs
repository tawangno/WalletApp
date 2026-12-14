using System.Security.Cryptography;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using WalletApp.API.Common;
using WalletApp.API.Data;
using WalletApp.API.Models.DTOs.Transaction;
using WalletApp.API.Models.DTOs.Wallet;
using WalletApp.API.Models.Entities;
using WalletApp.API.Services.Interfaces;

namespace WalletApp.API.Services;

public class WalletService(AppDbContext db, ILogger<WalletService> logger, IAuditService audit) : IWalletService
{
    public async Task<WalletResponse> GetWalletAsync(Guid userId)
    {
        var wallet = await db.Wallets.FirstOrDefaultAsync(w => w.UserId == userId)
            ?? throw new KeyNotFoundException("Wallet not found");

        return MapToResponse(wallet);
    }

    public async Task<TransactionResponse> DepositAsync(Guid userId, DepositRequest request, string? idempotencyKey)
    {
        var strategy = db.Database.CreateExecutionStrategy();
        var requestHash = HashRequest(request);
        return await strategy.ExecuteAsync(async () =>
        {
            if (idempotencyKey is not null)
            {
                var cached = await GetCachedIdempotencyAsync(userId, idempotencyKey, "deposit", requestHash);
                if (cached is not null) return cached;
            }

            await using var tx = await db.Database.BeginTransactionAsync();
            try
            {
                var wallet = await GetWalletForUpdateAsync(userId);
                var newBalance = wallet.Balance + request.Amount;

                var transaction = CreateTransaction(wallet.Id, null, TransactionType.Deposit, request.Amount, wallet.Currency, request.Description, idempotencyKey);
                var ledgerEntry = CreateLedgerEntry(wallet.Id, transaction.Id, EntryType.Credit, request.Amount, newBalance);

                wallet.Balance = newBalance;
                wallet.RowVersion = Guid.NewGuid();
                wallet.UpdatedAt = DateTime.UtcNow;
                transaction.Status = TransactionStatus.Completed;

                db.Transactions.Add(transaction);
                db.LedgerEntries.Add(ledgerEntry);
                audit.Enqueue(userId, "Deposit", "Transaction", transaction.Id.ToString());

                await db.SaveChangesAsync();

                var response = MapTransactionToResponse(transaction);
                await SaveIdempotencyKeyAsync(userId, idempotencyKey, "deposit", requestHash, response);

                await tx.CommitAsync();

                logger.LogInformation("Deposit completed: WalletId={WalletId} Amount={Amount} TxId={TxId}",
                    wallet.Id, request.Amount, transaction.Id);

                return response;
            }
            catch (DbUpdateConcurrencyException)
            {
                await tx.RollbackAsync();
                throw new ConcurrencyConflictException();
            }
            catch (DbUpdateException) when (idempotencyKey is not null)
            {
                // Unique constraint on IdempotencyKey — a concurrent request already committed this key
                await tx.RollbackAsync();
                return await GetCachedIdempotencyAsync(userId, idempotencyKey, "deposit", requestHash)
                    ?? throw new ConcurrencyConflictException();
            }
            catch
            {
                await tx.RollbackAsync();
                throw;
            }
        });
    }

    public async Task<TransactionResponse> WithdrawAsync(Guid userId, WithdrawRequest request, string? idempotencyKey)
    {
        var strategy = db.Database.CreateExecutionStrategy();
        var requestHash = HashRequest(request);
        return await strategy.ExecuteAsync(async () =>
        {
            if (idempotencyKey is not null)
            {
                var cached = await GetCachedIdempotencyAsync(userId, idempotencyKey, "withdraw", requestHash);
                if (cached is not null) return cached;
            }

            await using var tx = await db.Database.BeginTransactionAsync();
            try
            {
                var wallet = await GetWalletForUpdateAsync(userId);

                if (wallet.Balance < request.Amount)
                    throw new InsufficientBalanceException(wallet.Balance, wallet.Currency);

                var newBalance = wallet.Balance - request.Amount;

                var transaction = CreateTransaction(wallet.Id, null, TransactionType.Withdrawal, request.Amount, wallet.Currency, request.Description, idempotencyKey);
                var ledgerEntry = CreateLedgerEntry(wallet.Id, transaction.Id, EntryType.Debit, request.Amount, newBalance);

                wallet.Balance = newBalance;
                wallet.RowVersion = Guid.NewGuid();
                wallet.UpdatedAt = DateTime.UtcNow;
                transaction.Status = TransactionStatus.Completed;

                db.Transactions.Add(transaction);
                db.LedgerEntries.Add(ledgerEntry);
                audit.Enqueue(userId, "Withdrawal", "Transaction", transaction.Id.ToString());

                await db.SaveChangesAsync();

                var response = MapTransactionToResponse(transaction);
                await SaveIdempotencyKeyAsync(userId, idempotencyKey, "withdraw", requestHash, response);

                await tx.CommitAsync();

                logger.LogInformation("Withdrawal completed: WalletId={WalletId} Amount={Amount} TxId={TxId}",
                    wallet.Id, request.Amount, transaction.Id);

                return response;
            }
            catch (DbUpdateConcurrencyException)
            {
                await tx.RollbackAsync();
                throw new ConcurrencyConflictException();
            }
            catch (DbUpdateException) when (idempotencyKey is not null)
            {
                await tx.RollbackAsync();
                return await GetCachedIdempotencyAsync(userId, idempotencyKey, "withdraw", requestHash)
                    ?? throw new ConcurrencyConflictException();
            }
            catch
            {
                await tx.RollbackAsync();
                throw;
            }
        });
    }

    public async Task<TransactionResponse> TransferAsync(Guid userId, TransferRequest request, string? idempotencyKey)
    {
        var strategy = db.Database.CreateExecutionStrategy();
        var requestHash = HashRequest(request);
        return await strategy.ExecuteAsync(async () =>
        {
            if (idempotencyKey is not null)
            {
                var cached = await GetCachedIdempotencyAsync(userId, idempotencyKey, "transfer", requestHash);
                if (cached is not null) return cached;
            }

            await using var tx = await db.Database.BeginTransactionAsync();
            try
            {
                var sourceWallet = await GetWalletForUpdateAsync(userId);

                if (sourceWallet.Id == request.DestinationWalletId)
                    throw new SameWalletTransferException();

                if (sourceWallet.Balance < request.Amount)
                    throw new InsufficientBalanceException(sourceWallet.Balance, sourceWallet.Currency);

                var destWallet = await db.Wallets.FirstOrDefaultAsync(w => w.Id == request.DestinationWalletId)
                    ?? throw new KeyNotFoundException("Destination wallet not found.");

                if (!destWallet.IsActive)
                    throw new WalletInactiveException("Destination wallet is inactive.");

                if (sourceWallet.Currency != destWallet.Currency)
                    throw new CrossCurrencyTransferException(sourceWallet.Currency, destWallet.Currency);

                var sourceNewBalance = sourceWallet.Balance - request.Amount;
                var destNewBalance = destWallet.Balance + request.Amount;

                var transaction = CreateTransaction(sourceWallet.Id, destWallet.Id, TransactionType.Transfer, request.Amount, sourceWallet.Currency, request.Description, idempotencyKey);
                var debitEntry = CreateLedgerEntry(sourceWallet.Id, transaction.Id, EntryType.Debit, request.Amount, sourceNewBalance);
                var creditEntry = CreateLedgerEntry(destWallet.Id, transaction.Id, EntryType.Credit, request.Amount, destNewBalance);

                sourceWallet.Balance = sourceNewBalance;
                sourceWallet.RowVersion = Guid.NewGuid();
                sourceWallet.UpdatedAt = DateTime.UtcNow;

                destWallet.Balance = destNewBalance;
                destWallet.RowVersion = Guid.NewGuid();
                destWallet.UpdatedAt = DateTime.UtcNow;

                transaction.Status = TransactionStatus.Completed;

                db.Transactions.Add(transaction);
                db.LedgerEntries.AddRange(debitEntry, creditEntry);
                audit.Enqueue(userId, "Transfer", "Transaction", transaction.Id.ToString());

                await db.SaveChangesAsync();

                var response = MapTransactionToResponse(transaction);
                await SaveIdempotencyKeyAsync(userId, idempotencyKey, "transfer", requestHash, response);

                await tx.CommitAsync();

                logger.LogInformation("Transfer completed: SourceWalletId={SourceId} DestWalletId={DestId} Amount={Amount} TxId={TxId}",
                    sourceWallet.Id, destWallet.Id, request.Amount, transaction.Id);

                return response;
            }
            catch (DbUpdateConcurrencyException)
            {
                await tx.RollbackAsync();
                throw new ConcurrencyConflictException();
            }
            catch (DbUpdateException) when (idempotencyKey is not null)
            {
                await tx.RollbackAsync();
                return await GetCachedIdempotencyAsync(userId, idempotencyKey, "transfer", requestHash)
                    ?? throw new ConcurrencyConflictException();
            }
            catch
            {
                await tx.RollbackAsync();
                throw;
            }
        });
    }

    // ─── Private helpers ──────────────────────────────────────────────────────

    private async Task<Wallet> GetWalletForUpdateAsync(Guid userId)
    {
        // Load with tracking so EF's optimistic concurrency applies on SaveChanges
        var wallet = await db.Wallets.FirstOrDefaultAsync(w => w.UserId == userId)
            ?? throw new KeyNotFoundException("Wallet not found.");

        if (!wallet.IsActive)
            throw new WalletInactiveException();

        return wallet;
    }

    private static Transaction CreateTransaction(
        Guid sourceWalletId, Guid? destWalletId, TransactionType type,
        decimal amount, string currency, string? description, string? idempotencyKey) => new()
    {
        SourceWalletId = sourceWalletId,
        DestinationWalletId = destWalletId,
        Type = type,
        Amount = amount,
        Currency = currency,
        Description = description,
        IdempotencyKey = idempotencyKey,
        Status = TransactionStatus.Pending
    };

    private static LedgerEntry CreateLedgerEntry(Guid walletId, Guid transactionId, EntryType entryType, decimal amount, decimal balanceAfter) => new()
    {
        WalletId = walletId,
        TransactionId = transactionId,
        EntryType = entryType,
        Amount = amount,
        BalanceAfter = balanceAfter
    };

    private static string HashRequest<T>(T request) =>
        Convert.ToHexString(SHA256.HashData(JsonSerializer.SerializeToUtf8Bytes(request)));

    private async Task<TransactionResponse?> GetCachedIdempotencyAsync(
        Guid userId, string key, string endpoint, string requestHash)
    {
        var existing = await db.IdempotencyKeys.AsNoTracking().FirstOrDefaultAsync(k =>
            k.UserId == userId && k.Key == key && k.Endpoint == endpoint && k.ExpiresAt > DateTime.UtcNow);

        if (existing is null) return null;
        if (existing.RequestHash != requestHash) throw new IdempotencyKeyMismatchException();

        logger.LogInformation("Idempotency cache hit: Key={Key} Endpoint={Endpoint}", key, endpoint);
        return JsonSerializer.Deserialize<TransactionResponse>(existing.ResponseBody);
    }

    private async Task SaveIdempotencyKeyAsync(
        Guid userId, string? key, string endpoint, string requestHash, TransactionResponse response)
    {
        if (key is null) return;

        // An expired key still holds its unique slot; free it inside the same transaction
        await db.IdempotencyKeys
            .Where(k => k.UserId == userId && k.Key == key && k.Endpoint == endpoint && k.ExpiresAt <= DateTime.UtcNow)
            .ExecuteDeleteAsync();

        db.IdempotencyKeys.Add(new IdempotencyKey
        {
            UserId = userId,
            Key = key,
            Endpoint = endpoint,
            RequestHash = requestHash,
            ResponseBody = JsonSerializer.Serialize(response),
            StatusCode = 200
        });
        await db.SaveChangesAsync();
    }

    private static WalletResponse MapToResponse(Wallet w) =>
        new(w.Id, w.Balance, w.Currency, w.IsActive, w.CreatedAt);

    private static TransactionResponse MapTransactionToResponse(Transaction t) =>
        new(t.Id, t.Type, t.Status, t.Amount, t.Currency, t.Description, t.SourceWalletId, t.DestinationWalletId, t.CreatedAt);
}
