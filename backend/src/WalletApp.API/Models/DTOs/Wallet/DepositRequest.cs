namespace WalletApp.API.Models.DTOs.Wallet;

public record DepositRequest(decimal Amount, string? Description);
