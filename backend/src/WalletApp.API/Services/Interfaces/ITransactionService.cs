using WalletApp.API.Common;
using WalletApp.API.Models.DTOs.Transaction;

namespace WalletApp.API.Services.Interfaces;

public interface ITransactionService
{
    Task<PaginatedResult<TransactionResponse>> GetHistoryAsync(Guid userId, TransactionListQuery query);
    Task<TransactionResponse> GetByIdAsync(Guid userId, Guid transactionId);
}
