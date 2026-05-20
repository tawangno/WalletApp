namespace WalletApp.API.Models.DTOs.Admin;

public class AdminTransactionQuery
{
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 20;
    public string? Type { get; set; }
    public string? Status { get; set; }
    public DateTime? From { get; set; }
    public DateTime? To { get; set; }
    public Guid? WalletId { get; set; }
}
