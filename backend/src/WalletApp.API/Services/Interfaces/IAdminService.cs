using WalletApp.API.Common;
using WalletApp.API.Models.DTOs.Admin;

namespace WalletApp.API.Services.Interfaces;

public interface IAdminService
{
    Task<PaginatedResult<AdminUserResponse>> GetUsersAsync(AdminUserListQuery query);
    Task<AdminUserResponse> ToggleUserStatusAsync(Guid userId, Guid actingAdminId);
    Task<PaginatedResult<AdminTransactionResponse>> GetAllTransactionsAsync(AdminTransactionQuery query);
}
