using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using WalletApp.API.Models.Entities;

namespace WalletApp.API.Data.Configurations;

public class LedgerEntryConfiguration : IEntityTypeConfiguration<LedgerEntry>
{
    public void Configure(EntityTypeBuilder<LedgerEntry> builder)
    {
        builder.HasKey(e => e.Id);
        builder.Property(e => e.Amount).HasColumnType("decimal(19,4)").IsRequired();
        builder.Property(e => e.BalanceAfter).HasColumnType("decimal(19,4)").IsRequired();
        builder.HasIndex(e => e.WalletId);
        builder.HasIndex(e => e.TransactionId);

        builder.HasOne(e => e.Transaction)
            .WithMany(t => t.LedgerEntries)
            .HasForeignKey(e => e.TransactionId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
