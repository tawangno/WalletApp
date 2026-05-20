using Microsoft.EntityFrameworkCore;
using WalletApp.API.Common;
using WalletApp.API.Data;
using WalletApp.API.Models.DTOs.Transaction;
using WalletApp.API.Models.Entities;
using WalletApp.API.Services.Interfaces;

namespace WalletApp.API.Services;

public class TransactionService(AppDbContext db) : ITransactionService
{
    public async Task<PaginatedResult<TransactionResponse>> GetHistoryAsync(Guid userId, TransactionListQuery query)
    {
        var wallet = await db.Wallets.FirstOrDefaultAsync(w => w.UserId == userId)
            ?? throw new KeyNotFoundException("Wallet not found.");

        var q = db.Transactions
            .Where(t => t.SourceWalletId == wallet.Id || t.DestinationWalletId == wallet.Id)
            .AsQueryable();

        if (Enum.TryParse<TransactionType>(query.Type, ignoreCase: true, out var type))
            q = q.Where(t => t.Type == type);

        if (Enum.TryParse<TransactionStatus>(query.Status, ignoreCase: true, out var status))
            q = q.Where(t => t.Status == status);

        if (query.From.HasValue)
            q = q.Where(t => t.CreatedAt >= query.From.Value);

        if (query.To.HasValue)
            q = q.Where(t => t.CreatedAt <= query.To.Value);

        var totalCount = await q.CountAsync();

        var pageSize = Math.Clamp(query.PageSize, 1, 100);
        var page = Math.Max(query.Page, 1);

        var items = await q
            .OrderByDescending(t => t.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(t => new TransactionResponse(
                t.Id, t.Type, t.Status, t.Amount, t.Currency,
                t.Description, t.SourceWalletId, t.DestinationWalletId, t.CreatedAt))
            .ToListAsync();

        return new PaginatedResult<TransactionResponse>(items, page, pageSize, totalCount);
    }

    public async Task<TransactionResponse> GetByIdAsync(Guid userId, Guid transactionId)
    {
        var wallet = await db.Wallets.FirstOrDefaultAsync(w => w.UserId == userId)
            ?? throw new KeyNotFoundException("Wallet not found.");

        var transaction = await db.Transactions.FirstOrDefaultAsync(
            t => t.Id == transactionId &&
                 (t.SourceWalletId == wallet.Id || t.DestinationWalletId == wallet.Id))
            ?? throw new KeyNotFoundException("Transaction not found.");

        return new TransactionResponse(
            transaction.Id, transaction.Type, transaction.Status,
            transaction.Amount, transaction.Currency, transaction.Description,
            transaction.SourceWalletId, transaction.DestinationWalletId, transaction.CreatedAt);
    }
}
