using WalletApp.API.Models.Entities;

namespace WalletApp.API.Models.DTOs.Transaction;

public record TransactionResponse(
    Guid Id,
    TransactionType Type,
    TransactionStatus Status,
    decimal Amount,
    string Currency,
    string? Description,
    Guid SourceWalletId,
    Guid? DestinationWalletId,
    DateTime CreatedAt
);
