namespace WalletApp.API.Models.Entities;

public enum EntryType { Debit, Credit }

/// <summary>
/// Double-entry ledger: every transaction creates two entries (debit + credit)
/// ensuring balance can always be derived and audited from entries alone
/// </summary>
public class LedgerEntry
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid WalletId { get; set; }
    public Guid TransactionId { get; set; }
    public EntryType EntryType { get; set; }
    public decimal Amount { get; set; }
    public decimal BalanceAfter { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public Wallet Wallet { get; set; } = null!;
    public Transaction Transaction { get; set; } = null!;
}
