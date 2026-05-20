namespace WalletApp.API.Models.DTOs.Transaction;

public record TransactionListQuery(
    int Page = 1,
    int PageSize = 20,
    string? Type = null,
    string? Status = null,
    DateTime? From = null,
    DateTime? To = null
);
