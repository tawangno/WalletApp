namespace WalletApp.API.Models.DTOs.Wallet;

public record TransferRequest(Guid DestinationWalletId, decimal Amount, string? Description);
