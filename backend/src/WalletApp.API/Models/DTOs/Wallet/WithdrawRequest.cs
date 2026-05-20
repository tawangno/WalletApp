namespace WalletApp.API.Models.DTOs.Wallet;

public record WithdrawRequest(decimal Amount, string? Description);
