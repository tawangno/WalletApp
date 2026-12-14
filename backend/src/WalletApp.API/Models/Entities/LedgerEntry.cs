namespace WalletApp.API.Models.Entities;

public enum EntryType { Debit, Credit }

/// <summary>
/// Append-only ledger entry: never updated or deleted. A transfer writes a debit and a credit;
/// a deposit or withdrawal writes one entry. BalanceAfter lets the balance be audited at any point in time.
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
