using Microsoft.EntityFrameworkCore;
using WalletApp.API.Common;
using WalletApp.API.Data;
using WalletApp.API.Models.DTOs.Admin;
using WalletApp.API.Models.Entities;
using WalletApp.API.Services.Interfaces;

namespace WalletApp.API.Services;

public class AdminService(AppDbContext db) : IAdminService
{
    public async Task<PaginatedResult<AdminUserResponse>> GetUsersAsync(AdminUserListQuery query)
    {
        var q = db.Users
            .Include(u => u.Wallet)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var search = query.Search.Trim().ToLower();
            q = q.Where(u =>
                u.Email.ToLower().Contains(search) ||
                u.FirstName.ToLower().Contains(search) ||
                u.LastName.ToLower().Contains(search));
        }

        var totalCount = await q.CountAsync();
        var pageSize = Math.Clamp(query.PageSize, 1, 100);
        var page = Math.Max(query.Page, 1);

        var items = await q
            .OrderByDescending(u => u.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(u => new AdminUserResponse
            {
                Id = u.Id,
                Email = u.Email,
                FirstName = u.FirstName,
                LastName = u.LastName,
                Role = u.Role,
                IsActive = u.IsActive,
                WalletId = u.Wallet != null ? u.Wallet.Id : null,
                WalletBalance = u.Wallet != null ? u.Wallet.Balance : null,
                WalletCurrency = u.Wallet != null ? u.Wallet.Currency : null,
                CreatedAt = u.CreatedAt,
            })
            .ToListAsync();

        return new PaginatedResult<AdminUserResponse>(items, page, pageSize, totalCount);
    }

    public async Task<AdminUserResponse> ToggleUserStatusAsync(Guid userId, Guid actingAdminId)
    {
        if (userId == actingAdminId)
            throw new DomainException("Admins cannot disable their own account.");

        var user = await db.Users
            .Include(u => u.Wallet)
            .FirstOrDefaultAsync(u => u.Id == userId)
            ?? throw new KeyNotFoundException("User not found.");

        user.IsActive = !user.IsActive;
        user.UpdatedAt = DateTime.UtcNow;

        if (!user.IsActive)
        {
            // End the user's sessions: no new access tokens can be minted from existing refresh tokens
            await db.RefreshTokens
                .Where(t => t.UserId == userId && !t.IsRevoked)
                .ExecuteUpdateAsync(s => s.SetProperty(t => t.IsRevoked, true));
        }

        await db.SaveChangesAsync();

        return new AdminUserResponse
        {
            Id = user.Id,
            Email = user.Email,
            FirstName = user.FirstName,
            LastName = user.LastName,
            Role = user.Role,
            IsActive = user.IsActive,
            WalletId = user.Wallet?.Id,
            WalletBalance = user.Wallet?.Balance,
            WalletCurrency = user.Wallet?.Currency,
            CreatedAt = user.CreatedAt,
        };
    }

    public async Task<PaginatedResult<AdminTransactionResponse>> GetAllTransactionsAsync(AdminTransactionQuery query)
    {
        var q = db.Transactions
            .Include(t => t.SourceWallet)
                .ThenInclude(w => w.User)
            .AsQueryable();

        if (Enum.TryParse<TransactionType>(query.Type, ignoreCase: true, out var type))
            q = q.Where(t => t.Type == type);

        if (Enum.TryParse<TransactionStatus>(query.Status, ignoreCase: true, out var status))
            q = q.Where(t => t.Status == status);

        if (query.From.HasValue)
            q = q.Where(t => t.CreatedAt >= query.From.Value);

        if (query.To.HasValue)
            q = q.Where(t => t.CreatedAt < query.To.Value.AddDays(1));

        if (query.WalletId.HasValue)
            q = q.Where(t => t.SourceWalletId == query.WalletId.Value || t.DestinationWalletId == query.WalletId.Value);

        var totalCount = await q.CountAsync();
        var pageSize = Math.Clamp(query.PageSize, 1, 100);
        var page = Math.Max(query.Page, 1);

        var items = await q
            .OrderByDescending(t => t.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(t => new AdminTransactionResponse
            {
                Id = t.Id,
                SourceUserEmail = t.SourceWallet != null ? t.SourceWallet.User.Email : "",
                SourceWalletId = t.SourceWalletId,
                DestinationWalletId = t.DestinationWalletId,
                Type = t.Type.ToString(),
                Status = t.Status.ToString(),
                Amount = t.Amount,
                Currency = t.Currency,
                Description = t.Description,
                CreatedAt = t.CreatedAt,
            })
            .ToListAsync();

        return new PaginatedResult<AdminTransactionResponse>(items, page, pageSize, totalCount);
    }
}
