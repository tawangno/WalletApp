namespace WalletApp.API.Models.DTOs.Admin;

public class AdminUserListQuery
{
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 20;
    public string? Search { get; set; }
}
