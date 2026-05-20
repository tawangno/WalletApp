namespace WalletApp.API.Models.Entities;

public class Wallet
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid UserId { get; set; }
    public decimal Balance { get; set; } = 0m;
    public string Currency { get; set; } = "THB";
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    // Used for optimistic concurrency — updated on every write in service layer
    public Guid RowVersion { get; set; } = Guid.NewGuid();

    public User User { get; set; } = null!;
    public ICollection<LedgerEntry> LedgerEntries { get; set; } = [];
}
