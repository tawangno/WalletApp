using System.Text.Json.Serialization;

namespace WalletApp.API.Models.Entities;

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum TransactionType { Deposit, Withdrawal, Transfer }

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum TransactionStatus { Pending, Completed, Failed }

public class Transaction
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid SourceWalletId { get; set; }
    public Guid? DestinationWalletId { get; set; }
    public TransactionType Type { get; set; }
    public TransactionStatus Status { get; set; } = TransactionStatus.Pending;
    public decimal Amount { get; set; }
    public string Currency { get; set; } = "THB";
    public string? Description { get; set; }
    public string? IdempotencyKey { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    public Wallet SourceWallet { get; set; } = null!;
    public Wallet? DestinationWallet { get; set; }
    public ICollection<LedgerEntry> LedgerEntries { get; set; } = [];
}
