namespace WalletApp.API.Models.DTOs.Admin;

public class AdminUserResponse
{
    public Guid Id { get; set; }
    public string Email { get; set; } = string.Empty;
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public string Role { get; set; } = string.Empty;
    public bool IsActive { get; set; }
    public decimal? WalletBalance { get; set; }
    public string? WalletCurrency { get; set; }
    public Guid? WalletId { get; set; }
    public DateTime CreatedAt { get; set; }
}
