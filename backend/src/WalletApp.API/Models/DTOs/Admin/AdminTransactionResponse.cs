namespace WalletApp.API.Models.DTOs.Admin;

public class AdminTransactionResponse
{
    public Guid Id { get; set; }
    public string SourceUserEmail { get; set; } = string.Empty;
    public Guid SourceWalletId { get; set; }
    public Guid? DestinationWalletId { get; set; }
    public string Type { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public string Currency { get; set; } = string.Empty;
    public string? Description { get; set; }
    public DateTime CreatedAt { get; set; }
}
