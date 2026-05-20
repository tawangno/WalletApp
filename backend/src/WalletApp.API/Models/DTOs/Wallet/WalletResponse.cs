namespace WalletApp.API.Models.DTOs.Wallet;

public record WalletResponse(
    Guid Id,
    decimal Balance,
    string Currency,
    bool IsActive,
    DateTime CreatedAt
);
