using WalletApp.API.Models.DTOs.Transaction;
using WalletApp.API.Models.DTOs.Wallet;

namespace WalletApp.API.Services.Interfaces;

public interface IWalletService
{
    Task<WalletResponse> GetWalletAsync(Guid userId);
    Task<TransactionResponse> DepositAsync(Guid userId, DepositRequest request, string? idempotencyKey);
    Task<TransactionResponse> WithdrawAsync(Guid userId, WithdrawRequest request, string? idempotencyKey);
    Task<TransactionResponse> TransferAsync(Guid userId, TransferRequest request, string? idempotencyKey);
}
